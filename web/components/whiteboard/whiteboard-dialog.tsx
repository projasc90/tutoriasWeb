"use client";

/**
 * Modal para ver y descargar la pizarra de una sesión pasada.
 *
 * Carga el log **al abrirse**, no al montar la tarjeta: el log puede pesar varios
 * MB y la mayoría de las veces el usuario solo quiere ver la lista de sesiones.
 */

import { useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { WhiteboardPreview } from "@/components/whiteboard/whiteboard-preview";
import { getStoredWhiteboard, type WhiteboardStoredSession } from "@/lib/api";

type State =
  | { kind: "loading" }
  | { kind: "error"; message: string }
  | { kind: "ready"; session: WhiteboardStoredSession };

export function WhiteboardDialog({
  token,
  reservationId,
  title,
  onClose,
}: {
  token: string;
  reservationId: string;
  /** Texto del encabezado (tutor y fecha de la sesión). */
  title: string;
  onClose: () => void;
}) {
  const [state, setState] = useState<State>({ kind: "loading" });

  useEffect(() => {
    let cancelled = false;

    (async () => {
      const result = await getStoredWhiteboard(token, reservationId);
      if (cancelled) return;

      setState(
        result.ok
          ? { kind: "ready", session: result.data }
          : { kind: "error", message: result.error },
      );
    })();

    return () => {
      cancelled = true;
    };
  }, [token, reservationId]);

  // Cerrar con Escape: es un modal, y en un panel estrecho el botón queda lejos.
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") onClose();
    };

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  return (
    <div
      className="fixed inset-0 z-50 grid place-items-center bg-black/50 p-4"
      role="dialog"
      aria-modal="true"
      aria-label="Pizarra de la sesión"
    >
      <div className="flex max-h-full w-full max-w-3xl flex-col gap-3 overflow-y-auto rounded-xl bg-surface-container-lowest p-5 shadow-xl">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <h2 className="text-title-md font-bold text-on-surface">Pizarra de la sesión</h2>
            <p className="mt-0.5 truncate text-label-md text-on-surface-variant">{title}</p>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Cerrar"
            className="grid h-8 w-8 shrink-0 place-items-center rounded-md text-on-surface-variant hover:bg-surface-container-high"
          >
            <MaterialIcon name="close" className="text-[20px]" />
          </button>
        </div>

        {state.kind === "loading" && (
          <p className="flex items-center gap-2 py-8 text-body-md text-on-surface-variant">
            <MaterialIcon name="progress_activity" className="animate-spin" />
            Cargando la pizarra…
          </p>
        )}

        {state.kind === "error" && (
          <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
            <p className="text-body-md">No se pudo cargar la pizarra.</p>
            <p className="mt-1 break-words text-label-md">{state.message}</p>
          </div>
        )}

        {state.kind === "ready" && <WhiteboardPreview session={state.session} />}
      </div>
    </div>
  );
}
