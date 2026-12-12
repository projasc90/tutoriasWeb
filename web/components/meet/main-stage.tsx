"use client";

/**
 * Escenario principal del add-on: aquí se dibuja.
 *
 * Lo que **no** hace, a propósito: volver a pedir login. El panel lateral y el
 * main stage comparten origen (`https://tuthoras.study`) y *top-level site*
 * (`meet.google.com`), así que comparten partición de storage: el usuario ya se
 * autenticó en el panel. Solo si no hay sesión (main stage abierto sin pasar por
 * el panel) se hace el login aquí, como red de seguridad.
 */

import { useCallback, useEffect, useMemo, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { WhiteboardCanvas } from "@/components/meet/whiteboard-canvas";
import {
  WhiteboardToolbar,
  type WhiteboardToolSettings,
} from "@/components/meet/whiteboard-toolbar";
import { WhiteboardMathPalette } from "@/components/meet/whiteboard-math-palette";
import { useWhiteboard } from "@/hooks/use-whiteboard";
import { buildScene, visibleObjects, DEFAULT_FONT_SIZE } from "@/lib/whiteboard-scene";
import { readSession, saveSession, toSession } from "@/lib/auth";
import { getMeetAddonProjectNumber, getSiteUrl } from "@/lib/env";
import {
  createWhiteboardRoom,
  finalizeWhiteboardRoom,
  googleLoginUser,
  type WhiteboardRoom,
} from "@/lib/api";
import { getFirebaseDatabase, signInWithGoogleIdToken, waitForFirebaseUid } from "@/lib/firebase";
import { getMainStageClient, isOutsideMeetError } from "@/lib/meet-addon";
import type { Database } from "firebase/database";

type Phase =
  | { kind: "connecting" }
  | { kind: "outside" }
  | { kind: "error"; message: string }
  | { kind: "ready" };

export function MainStageView() {
  const projectNumber = getMeetAddonProjectNumber();

  // La falta de configuración se resuelve en el estado inicial, no en el effect:
  // `setState` síncrono dentro de un `useEffect` es error de lint (GOTCHA-008).
  const [phase, setPhase] = useState<Phase>(() =>
    projectNumber
      ? { kind: "connecting" }
      : {
          kind: "error",
          message: "Falta NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER en este despliegue.",
        },
  );

  const [room, setRoom] = useState<WhiteboardRoom | null>(null);
  const [db, setDb] = useState<Database | null>(null);
  const [uid, setUid] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  /** Momento del último guardado correcto. Null mientras la sala siga abierta. */
  const [savedAt, setSavedAt] = useState<Date | null>(null);
  const [reopening, setReopening] = useState(false);

  const [settings, setSettings] = useState<WhiteboardToolSettings>({
    tool: "freehand",
    color: "#3c59d5",
    width: 3,
    opacity: 1,
  });

  /** Símbolo de la paleta listo para colocarse. `null` = dibujo normal. */
  const [armedSymbol, setArmedSymbol] = useState<string | null>(null);

  /**
   * Tamaño del texto y de los símbolos que se colocan, como fracción de la altura del
   * lienzo. Es un estado global (no por sección): en una fórmula se mezclan símbolos de
   * varias secciones y lo natural es que todos salgan al mismo cuerpo.
   */
  const [stampSize, setStampSize] = useState(DEFAULT_FONT_SIZE);

  const { chunks, send, clear, collectLog, error } = useWhiteboard(db, room, uid);

  const scene = useMemo(() => buildScene(chunks), [chunks]);
  const visibleCount = useMemo(() => visibleObjects(scene).length, [scene]);

  const hiddenIds = useMemo(
    () => new Set(scene.filter((stroke) => stroke.hidden).map((stroke) => stroke.id)),
    [scene],
  );

  /**
   * Ids de los trazos **propios**, en orden de creación.
   *
   * Deshacer actúa sobre lo que uno mismo dibujó: si incluyera los trazos del otro
   * participante, un «deshacer» podría borrarle el trabajo sin que lo esperara.
   */
  const ownStrokeIds = useMemo(() => {
    if (!uid) return [];

    const ids: string[] = [];
    const seen = new Set<string>();

    for (const chunk of chunks) {
      if (chunk.type !== "stroke" || chunk.authorUid !== uid || !chunk.strokeId) continue;
      if (seen.has(chunk.strokeId)) continue;
      seen.add(chunk.strokeId);
      ids.push(chunk.strokeId);
    }

    return ids;
  }, [chunks, uid]);

  /** Pila de trazos propios que se rehicieron. Se vacía al dibujar algo nuevo. */
  // Es estado, no `useRef`: `canRedo` se pinta y un ref no dispara re-render.
  const [redoStack, setRedoStack] = useState<string[]>([]);

  const handleChange = useCallback((next: Partial<WhiteboardToolSettings>) => {
    // Elegir pincel o forma suelta la estampa: son dos modos de interacción y mezclar
    // ambos deja al usuario sin saber qué hará el siguiente clic.
    if (next.tool) setArmedSymbol(null);
    setSettings((previous) => ({ ...previous, ...next }));
  }, []);

  /** Escape suelta el símbolo armado, igual que en la paleta. */
  useEffect(() => {
    if (!armedSymbol) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") setArmedSymbol(null);
    };

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [armedSymbol]);

  const handleUndo = useCallback(() => {
    // El último trazo propio que sigue visible.
    const target = [...ownStrokeIds].reverse().find((id) => !hiddenIds.has(id));
    if (!target) return;

    setRedoStack((previous) => [...previous, target]);
    void send({ type: "hide", targetIds: [target] });
  }, [hiddenIds, ownStrokeIds, send]);

  const handleRedo = useCallback(() => {
    const target = redoStack[redoStack.length - 1];
    if (!target) return;

    setRedoStack((previous) => previous.slice(0, -1));
    void send({ type: "show", targetIds: [target] });
  }, [redoStack, send]);

  /** Trazo nuevo → lo rehecho ya no tiene sentido (historial lineal). */
  const handleChunk = useCallback(
    (payload: Parameters<typeof send>[0]) => {
      if (payload.type === "stroke") setRedoStack([]);
      void send(payload);
    },
    [send],
  );

  const canUndo = ownStrokeIds.some((id) => !hiddenIds.has(id));
  const canRedo = redoStack.length > 0;

  useEffect(() => {
    // Sin número de proyecto el estado inicial ya explica el problema.
    if (!projectNumber) return;

    let cancelled = false;

    (async () => {
      try {
        // Memoizado: el SDK solo permite una sesión por frame y los efectos se
        // ejecutan dos veces en modo estricto.
        const client = await getMainStageClient(projectNumber);

        // El `roomId` viaja en el estado inicial de la actividad (≤ 4096 chars).
        // Nunca es un secreto: las reglas del transporte son la autorización.
        const starting = await client.getActivityStartingState();
        const additional = JSON.parse(starting.additionalData ?? "{}") as { roomId?: string };

        if (!additional.roomId) {
          throw new Error("La actividad no trae el identificador de la sala.");
        }

        // Red de seguridad: si el panel no inició sesión, se hace aquí.
        let token = readSession()?.token;
        if (!token) {
          const idToken = await signInWithGoogleIdToken();
          const result = await googleLoginUser(idToken);
          if (!result.ok) throw new Error(result.error);
          const stored = toSession(result.data);
          saveSession(stored);
          token = stored.token;
        }

        const created = await createWhiteboardRoom(token, additional.roomId);
        if (!created.ok) throw new Error(created.error);
        if (cancelled) return;

        // `auth.currentUser` es null hasta que el SDK termina de restaurar la
        // sesión persistida, y eso es asíncrono. Leerlo de forma síncrona aquí
        // dejaba `uid` en null para siempre: el trazo no se escribía y el lienzo
        // quedaba inerte sin error visible (GOTCHA-080).
        const firebaseUid = await waitForFirebaseUid();
        if (cancelled) return;
        if (!firebaseUid) {
          throw new Error(
            "No se encontró tu sesión de Google en este marco. Abre la pizarra desde Actividades → TutHoras (panel lateral) y vuelve a intentarlo.",
          );
        }

        setUid(firebaseUid);
        setDb(getFirebaseDatabase(created.data.databaseUrl));
        setRoom(created.data);
        setPhase({ kind: "ready" });
      } catch (thrown) {
        if (cancelled) return;

        const text = thrown instanceof Error ? thrown.message : String(thrown);

        // El SDK lanza esto al abrirse fuera de una reunión: no es un fallo.
        if (isOutsideMeetError(text)) {
          setPhase({ kind: "outside" });
          return;
        }
        setPhase({ kind: "error", message: text });
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [projectNumber]);

  /**
   * Guarda el trabajo. `beforeunload` no es fiable en un iframe, así que el cierre
   * es explícito; el servidor es idempotente por si se pulsa dos veces.
   *
   * Tras un guardado correcto el servidor marca la sala como `closed`, así que el
   * lienzo pasa a **solo lectura**: dejarlo editable convertiría cada trazo en un
   * `PERMISSION_DENIED` que parece una desconexión (GOTCHA-084).
   */
  const handleSave = useCallback(async () => {
    const token = readSession()?.token;
    if (!token || !room) return;

    setSaving(true);
    setNotice(null);

    const events = await collectLog();
    if (events.length === 0) {
      setSaving(false);
      setNotice("Todavía no hay trazos que guardar.");
      return;
    }

    const result = await finalizeWhiteboardRoom(token, room.roomId, events);
    setSaving(false);

    if (!result.ok) {
      setNotice(result.error);
      return;
    }

    setSavedAt(new Date());
    setNotice(
      `Pizarra guardada: ${result.data.strokeCount} trazo(s) de ${result.data.eventCount} evento(s).`,
    );
  }, [collectLog, room]);

  /**
   * Vuelve a abrir la sala después de guardar.
   *
   * No hay endpoint nuevo: `EnsureRoomAsync` es idempotente y reescribe el *grant*
   * como `open`, que es exactamente lo que necesitan las reglas para aceptar
   * escrituras otra vez.
   */
  const handleReopen = useCallback(async () => {
    const token = readSession()?.token;
    if (!token || !room) return;

    setReopening(true);
    setNotice(null);

    const result = await createWhiteboardRoom(token, room.roomId);
    setReopening(false);

    if (!result.ok) {
      setNotice(result.error);
      return;
    }

    setSavedAt(null);
    setRoom(result.data);
  }, [room]);

  if (phase.kind === "outside") {
    return (
      <Centered>
        <MaterialIcon name="open_in_new" className="mb-2 text-2xl text-on-surface-variant" />
        <p className="text-body-md text-on-surface">Esta pizarra solo funciona dentro de Google Meet.</p>
        <p className="mt-2 text-label-md text-on-surface-variant">
          Entra a una sesión confirmada de TutHoras y elige <strong>Actividades → TutHoras</strong>.
        </p>
      </Centered>
    );
  }

  if (phase.kind !== "ready") {
    return (
      <Centered>
        {phase.kind === "connecting" ? (
          <p className="flex items-center gap-2 text-body-md text-on-surface-variant">
            <MaterialIcon name="progress_activity" className="animate-spin" />
            Preparando la pizarra…
          </p>
        ) : (
          <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
            <p className="text-body-md">No se pudo abrir la pizarra.</p>
            <p className="mt-1 break-words text-label-md">{phase.message}</p>
          </div>
        )}
      </Centered>
    );
  }

  return (
    // `min-h-0` es lo que permite que la zona del lienzo encoja: sin él, el tamaño
    // mínimo de un hijo flex es su contenido y el lienzo empuja la página hacia
    // abajo (aparece scroll en el marco de Meet).
    <div className="flex min-h-0 flex-1 flex-col gap-2 p-2 sm:gap-3 sm:p-4">
      {/*
        Una sola fila: título, estado del guardado y el botón que alterna entre
        guardar y reabrir. Antes el aviso ocupaba una fila propia (~44 px) que le
        robaba altura al lienzo dentro de un iframe ya ajustado, y el botón de guardar
        quedaba deshabilitado justo cuando había que reabrir.
      */}
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="flex min-w-0 items-center gap-2 text-label-md text-on-surface-variant">
          <MaterialIcon name="draw" className="shrink-0 text-primary" />
          <span className="shrink-0">{visibleCount} elemento(s)</span>
          <span className="hidden shrink-0 text-outline sm:inline">·</span>
          <a
            href={getSiteUrl()}
            target="_blank"
            rel="noopener noreferrer"
            className="hidden shrink-0 underline hover:text-on-surface sm:inline"
          >
            TutHoras
          </a>

          {savedAt && (
            <span className="flex min-w-0 items-center gap-1 text-primary">
              <span className="hidden shrink-0 text-outline sm:inline">·</span>
              <MaterialIcon name="task_alt" className="shrink-0 text-[16px]" />
              <span className="truncate">
                Guardada{" "}
                <span className="font-numeric">
                  {savedAt.toLocaleTimeString("es-CR", { hour: "2-digit", minute: "2-digit" })}
                </span>
              </span>
            </span>
          )}
        </p>

        <button
          type="button"
          onClick={savedAt ? handleReopen : handleSave}
          disabled={saving || reopening}
          className={`inline-flex shrink-0 items-center gap-1.5 rounded-lg px-3 py-1.5 text-label-md font-bold disabled:opacity-60 sm:px-4 sm:py-2 ${
            savedAt
              ? "border border-primary text-primary hover:bg-primary hover:text-on-primary"
              : "bg-primary text-on-primary hover:bg-on-primary-fixed-variant"
          }`}
        >
          <MaterialIcon
            name={saving || reopening ? "progress_activity" : savedAt ? "lock_open" : "save"}
            className={`text-[16px] ${saving || reopening ? "animate-spin" : ""}`}
          />
          {savedAt
            ? reopening
              ? "Reabriendo…"
              : "Reabrir pizarra"
            : saving
              ? "Guardando…"
              : "Guardar"}
        </button>
      </div>

      <WhiteboardToolbar
        settings={settings}
        onChange={handleChange}
        onUndo={handleUndo}
        onRedo={handleRedo}
        onClear={clear}
        canUndo={canUndo}
        canRedo={canRedo}
        disabled={!room || savedAt !== null}
      />

      <div className="relative min-h-0 flex-1 overflow-hidden">
        <WhiteboardCanvas
          chunks={chunks}
          tool={settings.tool}
          color={settings.color}
          width={settings.width}
          opacity={settings.opacity}
          readOnly={savedAt !== null}
          armedSymbol={armedSymbol}
          stampSize={stampSize}
          onChunk={handleChunk}
        />

        <WhiteboardMathPalette
          armed={armedSymbol}
          onArm={setArmedSymbol}
          disabled={!room || savedAt !== null}
          size={stampSize}
          onSize={setStampSize}
        />
      </div>

      {(error || notice) && (
        <p role="alert" className={`text-label-md ${error ? "text-error" : "text-on-surface-variant"}`}>
          {error ?? notice}
        </p>
      )}
    </div>
  );
}

function Centered({ children }: { children: React.ReactNode }) {
  return (
    <div className="grid flex-1 place-items-center p-6">
      <div className="max-w-sm text-center">{children}</div>
    </div>
  );
}
