"use client";

/**
 * Sincronización del lienzo sobre Firebase Realtime Database (ADR-026).
 *
 * Lo que este hook resuelve y no es obvio:
 *
 * 1. **Un evento lleva un tramo de puntos, no un punto.** A 60 puntos/s, un nodo
 *    por punto son 2 700 escrituras por minuto de dibujo. Cada evento agrupa los
 *    puntos capturados en ~100 ms.
 *
 * 2. **`at` es obligatorio.** Las reglas del transporte exigen `type`, `authorUid`
 *    y `at` (número) en cada evento; sin `at` la escritura se rechaza con un
 *    `PERMISSION_DENIED` que no explica nada. `at` es el reloj del cliente y solo
 *    sirve para ordenar en el nodo; no viaja al API.
 *
 * 3. **`seq` ordena y desambigua.** `{epochMillis:D13}-{contador:D4}` es ordenable
 *    lexicográficamente y único por cliente, así que dos personas dibujando en el
 *    mismo milisegundo no colisionan.
 *
 * 4. **Al cerrar se lee la sala, no el log local.** Si solo se enviaran los trazos
 *    propios, se perderían los del otro participante.
 */

import { useCallback, useEffect, useRef, useState } from "react";
import { get, onChildAdded, ref, set } from "firebase/database";
import type { Database } from "firebase/database";
import type { WhiteboardEvent, WhiteboardRoom } from "@/lib/api";
import type { Chunk, ObjectKind } from "@/lib/whiteboard-scene";

export type { Chunk } from "@/lib/whiteboard-scene";

/** Intervalo de volcado: 10 eventos/s por cliente, dentro del techo de la skill. */
export const FLUSH_MS = 100;

/**
 * Traduce un rechazo de RTDB a un mensaje que diga la verdad.
 *
 * **Por qué no basta un `catch` único:** al guardar, el API marca la sala como
 * `closed` y las reglas empiezan a rechazar escrituras con `PERMISSION_DENIED`. El
 * cliente, que sigue con el lienzo activo, recibía ese rechazo y lo contaba como «se
 * perdió la conexión» — un mensaje falso (la sesión ya estaba guardada) y que hacía
 * pensar en un problema de red que no existe.
 */
function describeSendError(error: unknown): string {
  const code =
    typeof error === "object" && error !== null && "code" in error
      ? String((error as { code: unknown }).code)
      : "";

  if (code.includes("permission-denied") || code.includes("PERMISSION_DENIED")) {
    return "La sesión ya se guardó y la pizarra quedó cerrada. Usa «Reabrir pizarra» para seguir dibujando.";
  }

  return "Se perdió la conexión con la pizarra. Al guardar se intentará recuperar la sala.";
}

/**
 * Campos que viajan en un evento.
 *
 * `targetIds` es lo que usan `hide` y `show` (goma y deshacer); `kind`, `text` y
 * `fontSize` describen las formas y el texto. `strokeId` identifica el objeto al que
 * pertenece un tramo (el lápiz reparte un trazo en varios eventos).
 */
export type WhiteboardSendPayload = {
  type: Chunk["type"];
  strokeId?: string;
  kind?: ObjectKind;
  color?: string;
  width?: number;
  opacity?: number;
  points?: [number, number][];
  text?: string;
  fontSize?: number;
  targetIds?: string[];
};

/**
 * Cuerpo del evento: todo lo del `chunk` menos los metadatos que RTDB ya tiene como
 * claves o que el servidor reconstruye.
 *
 * Se construye por **exclusión**, no enumerando campos. Con una whitelist, cada campo
 * nuevo (`opacity`, `targetIds`, `kind`, `text`…) se descarta en silencio en un punto
 * del código que nadie toca al añadir la funcionalidad, y el otro participante recibe
 * un evento incompleto sin ningún error. Es GOTCHA-082 y volvió a pasar con las
 * formas.
 */
function eventData(chunk: Chunk): Record<string, unknown> {
  const data = { ...chunk } as Record<string, unknown>;
  delete data.seq;
  delete data.type;
  delete data.authorUid;
  delete data.at;
  return data;
}

export function useWhiteboard(
  db: Database | null,
  room: WhiteboardRoom | null,
  uid: string | null,
) {
  const [chunks, setChunks] = useState<Chunk[]>([]);
  const [error, setError] = useState<string | null>(null);

  const logRef = useRef<Chunk[]>([]);
  const counter = useRef(0);
  const seen = useRef(new Set<string>());

  /**
   * Recepción. `onChildAdded` entrega también lo ya escrito al suscribirse, así
   * que quien llega tarde reconstruye el lienzo sin una consulta aparte.
   */
  useEffect(() => {
    if (!db || !room) return;

    const node = ref(db, `${room.rtdbPath}/events`);
    const unsubscribe = onChildAdded(
      node,
      (snapshot) => {
        const value = snapshot.val() as Omit<Chunk, "seq"> | null;
        const seq = snapshot.key;
        if (!value || !seq || seen.current.has(seq)) return;

        seen.current.add(seq);
        const chunk: Chunk = { ...value, seq };
        setChunks((previous) => [...previous, chunk]);
      },
      (err) => setError(err.message),
    );

    return () => unsubscribe();
  }, [db, room]);

  /**
   * Escribe un evento. Devuelve `false` si la pizarra aún no está conectada, para
   * que quien dibuja pueda avisar en vez de quedarse sin trazo y sin explicación.
   *
   * El aviso importa: antes esta función hacía `if (!db || !room || !uid) return;`
   * y el lienzo se quedaba inerte sin ningún error —era imposible distinguir «no
   * dibujé» de «no se está sincronizando»— (GOTCHA-080).
   *
   * Un fallo de red se anota pero no interrumpe el dibujo: perder 100 ms de trazo
   * no debe romper la sesión; el cierre intenta recuperar la sala.
   */
  const send = useCallback(
    async (payload: WhiteboardSendPayload): Promise<boolean> => {
      if (!db || !room || !uid) {
        setError(
          "La pizarra todavía no está conectada: el trazo no se está guardando. Espera un momento e inténtalo de nuevo.",
        );
        return false;
      }

      counter.current += 1;
      const chunk: Chunk = {
        seq: `${String(Date.now()).padStart(13, "0")}-${String(counter.current).padStart(4, "0")}`,
        authorUid: uid,
        at: Date.now(),
        ...payload,
      };

      logRef.current.push(chunk);

      try {
        // El cuerpo va por exclusión (`eventData`): enumerar campos a mano descarta en
        // silencio cualquier campo nuevo. Ver el comentario de `eventData`.
        await set(ref(db, `${room.rtdbPath}/events/${chunk.seq}`), {
          type: chunk.type,
          authorUid: chunk.authorUid,
          at: chunk.at,
          ...eventData(chunk),
        });
      } catch (thrown) {
        setError(describeSendError(thrown));
        return false;
      }

      return true;
    },
    [db, room, uid],
  );

  /**
   * Log completo para `finalize`: lee la sala entera para incluir los trazos del
   * otro participante. Si la lectura falla (sin red al cerrar), devuelve lo que
   * este cliente alcanzó a registrar.
   */
  const collectLog = useCallback(async (): Promise<WhiteboardEvent[]> => {
    const toDto = (chunk: Chunk): WhiteboardEvent => ({
      seq: chunk.seq,
      type: chunk.type,
      authorUid: chunk.authorUid,
      data: eventData(chunk),
    });

    const bySeq = (a: { seq: string }, b: { seq: string }) =>
      a.seq < b.seq ? -1 : a.seq > b.seq ? 1 : 0;

    if (db && room) {
      try {
        const snapshot = await get(ref(db, `${room.rtdbPath}/events`));
        const value = snapshot.val() as Record<string, Omit<Chunk, "seq">> | null;

        if (value) {
          return Object.entries(value)
            .map(([seq, chunk]) => toDto({ ...chunk, seq }))
            .sort(bySeq);
        }
      } catch {
        // Cierre sin red: se guarda lo local en vez de perderlo todo.
      }
    }

    // Sin duplicados: un chunk propio puede estar en el nodo y en el log local.
    const unique = new Map<string, WhiteboardEvent>();
    for (const chunk of logRef.current) unique.set(chunk.seq, toDto(chunk));
    return [...unique.values()].sort(bySeq);
  }, [db, room]);

  /**
   * Limpia el lienzo **solo si el evento se escribió**. Antes vaciaba el estado local
   * sin mirar el resultado: con la sala ya cerrada, el lienzo se vaciaba para uno y
   * no para el otro, y encima sin ningún aviso.
   */
  const clear = useCallback(async () => {
    const written = await send({ type: "clear" });
    if (!written) return;

    setChunks([]);
    seen.current.clear();
  }, [send]);

  return { chunks, send, clear, collectLog, error };
}
