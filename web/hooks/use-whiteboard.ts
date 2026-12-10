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
import type { Chunk } from "@/lib/whiteboard-scene";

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
 * Campos que viajan en un evento. `targetIds` es lo que usan `hide` y `show`
 * (goma y deshacer); `strokeId` identifica el trazo al que pertenece un tramo.
 */
export type WhiteboardSendPayload = {
  type: Chunk["type"];
  strokeId?: string;
  color?: string;
  width?: number;
  opacity?: number;
  points?: [number, number][];
  targetIds?: string[];
};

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
        // Se serializa el payload **completo** en lugar de enumerar campos: con una
        // whitelist, cualquier campo nuevo (`opacity`, `targetIds`) se descartaba en
        // silencio y el otro participante recibía un evento incompleto.
        await set(ref(db, `${room.rtdbPath}/events/${chunk.seq}`), {
          type: chunk.type,
          authorUid: chunk.authorUid,
          at: chunk.at,
          ...(chunk.strokeId ? { strokeId: chunk.strokeId } : {}),
          ...(chunk.color ? { color: chunk.color } : {}),
          ...(chunk.width ? { width: chunk.width } : {}),
          ...(chunk.opacity !== undefined ? { opacity: chunk.opacity } : {}),
          ...(chunk.points ? { points: chunk.points } : {}),
          ...(chunk.targetIds && chunk.targetIds.length > 0
            ? { targetIds: chunk.targetIds }
            : {}),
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
      data: {
        ...(chunk.strokeId ? { strokeId: chunk.strokeId } : {}),
        ...(chunk.color ? { color: chunk.color } : {}),
        ...(chunk.width ? { width: chunk.width } : {}),
        ...(chunk.opacity !== undefined ? { opacity: chunk.opacity } : {}),
        ...(chunk.points ? { points: chunk.points } : {}),
        ...(chunk.targetIds && chunk.targetIds.length > 0
          ? { targetIds: chunk.targetIds }
          : {}),
      },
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
