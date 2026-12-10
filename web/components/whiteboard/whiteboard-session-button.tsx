"use client";

/**
 * Botón «Ver pizarra» + su modal.
 *
 * Vive aparte del diálogo para que las dos superficies (reservas del estudiante y
 * sesiones del tutor) solo tengan que poner una línea y no repetir el estado de
 * apertura.
 *
 * Va **fuera** de `JoinSession` a propósito: esa tarjeta solo se pinta cuando la
 * reserva tiene `meetLink`, y con Google Calendar deshabilitado casi nunca lo hay.
 * Poner aquí el botón garantiza que aparezca siempre que haya sesión pasada.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { WhiteboardDialog } from "@/components/whiteboard/whiteboard-dialog";

export function WhiteboardSessionButton({
  token,
  reservationId,
  title,
  compact = false,
}: {
  token: string;
  reservationId: string;
  title: string;
  /** Variante discreta para listas densas. */
  compact?: boolean;
}) {
  const [open, setOpen] = useState(false);

  return (
    <>
      <button
        type="button"
        onClick={() => setOpen(true)}
        className={
          compact
            ? "inline-flex items-center gap-1.5 rounded-lg border border-outline-variant px-3 py-1.5 text-label-md font-bold text-on-surface-variant hover:bg-surface-container-high"
            : "inline-flex items-center gap-1.5 rounded-lg border border-primary px-4 py-2 text-label-md font-bold text-primary hover:bg-primary hover:text-on-primary"
        }
      >
        <MaterialIcon name="draw" className="text-[16px]" />
        Ver pizarra
      </button>

      {open && (
        <WhiteboardDialog
          token={token}
          reservationId={reservationId}
          title={title}
          onClose={() => setOpen(false)}
        />
      )}
    </>
  );
}
