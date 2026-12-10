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

import { useCallback, useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { WhiteboardCanvas } from "@/components/meet/whiteboard-canvas";
import { useWhiteboard } from "@/hooks/use-whiteboard";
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

  const { chunks, send, clear, collectLog, error } = useWhiteboard(db, room, uid);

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

    setNotice(
      result.ok
        ? `Pizarra guardada: ${result.data.strokeCount} trazo(s) de ${result.data.eventCount} evento(s).`
        : result.error,
    );
  }, [collectLog, room]);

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
    <div className="flex flex-1 flex-col gap-3 p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="flex items-center gap-2 text-label-md text-on-surface-variant">
          <MaterialIcon name="draw" className="text-primary" />
          {chunks.length} evento(s) en el lienzo
          <span className="text-outline">·</span>
          <a
            href={getSiteUrl()}
            target="_blank"
            rel="noopener noreferrer"
            className="underline hover:text-on-surface"
          >
            TutHoras
          </a>
        </p>

        <div className="flex gap-2">
          <button
            type="button"
            onClick={clear}
            className="rounded-lg border border-outline-variant px-3 py-2 text-label-md font-bold text-on-surface-variant hover:bg-surface-container-high"
          >
            Limpiar
          </button>
          <button
            type="button"
            onClick={handleSave}
            disabled={saving}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant disabled:opacity-60"
          >
            <MaterialIcon name="save" className="text-[16px]" />
            {saving ? "Guardando…" : "Guardar pizarra"}
          </button>
        </div>
      </div>

      <div className="min-h-0 flex-1">
        <WhiteboardCanvas chunks={chunks} onChunk={send} />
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
