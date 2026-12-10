"use client";

/**
 * Bloque del canal de sesión de una reserva confirmada: enlace de Google Meet.
 *
 * Se usa en las tres superficies donde el usuario necesita entrar a la sala:
 * panel del estudiante, panel del tutor (con «Generar enlace» si la creación
 * automática falló) y checkout recién confirmado.
 *
 * Sin enlace y sin permiso de reintento → explica que se sincroniza al confirmar
 * el pago (mismo copy del checkout). Con enlace fuera de ventana → muestra
 * cuándo se habilita, sin permitir entrar a una sala vacía.
 *
 * Incluye la pista de la pizarra: el add-on **no** se abre por URL, se instala por
 * cuenta y vive en el menú de actividades de Meet, así que sin esta nota nadie
 * descubre que la sesión tiene pizarra.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { joinWindow, joinWindowHint, whiteboardWindow } from "@/lib/sessions";
import type { Reservation } from "@/lib/api";

export function JoinSession({
  reservation,
  onRetry,
  canRetry = false,
}: {
  reservation: Reservation;
  /** Reintenta crear el enlace (Admin/tutor). Devuelve true si quedó creado. */
  onRetry?: () => Promise<boolean>;
  /** Solo Admin o el tutor dueño pueden forzar la generación. */
  canRetry?: boolean;
}) {
  const [retrying, setRetrying] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const state = joinWindow(
    reservation.status,
    reservation.meetLink,
    reservation.startAt,
    reservation.endAt,
  );

  // La pizarra usa su propia ventana (no exige `meetLink`) pero se abre **dentro**
  // de la reunión, así que la pista solo tiene sentido si la sala ya es accesible.
  const canShowWhiteboard = whiteboardWindow(
    reservation.status,
    reservation.startAt,
    reservation.endAt,
  ) === "open";

  const handleRetry = async () => {
    if (!onRetry) return;
    setRetrying(true);
    setError(null);
    const created = await onRetry();
    setRetrying(false);
    if (!created) setError("No se pudo generar el enlace. Inténtalo de nuevo en unos minutos.");
  };

  if (reservation.status !== "Confirmed" && reservation.status !== "Completed") return null;

  return (
    <div className="rounded-lg bg-surface-container-low p-3.5">
      <div className="flex flex-wrap items-center gap-3">
        <div className="grid h-9 w-9 shrink-0 place-items-center rounded-lg bg-primary-container text-on-primary-container">
          <MaterialIcon name="video_camera_front" className="text-[20px]" />
        </div>

        <div className="min-w-0 flex-1">
          <p className="text-label-md font-bold text-on-surface">Sala de la sesión</p>
          <p className="text-label-sm text-on-surface-variant">{joinWindowHint(state)}</p>
        </div>

        {reservation.meetLink ? (
          state === "open" ? (
            <a
              href={reservation.meetLink}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant"
            >
              <MaterialIcon name="videocam" className="text-[16px]" />
              Unirse a la sesión
            </a>
          ) : (
            <span className="rounded-full bg-surface-container-high px-3 py-1 text-label-sm text-on-surface-variant">
              {state === "too-early" ? "Aún no abre" : "Finalizada"}
            </span>
          )
        ) : canRetry ? (
          <button
            type="button"
            disabled={retrying}
            onClick={handleRetry}
            className="rounded-lg border border-primary px-4 py-2 text-label-md font-bold text-primary hover:bg-primary hover:text-on-primary disabled:opacity-50"
          >
            {retrying ? "Generando…" : "Generar enlace"}
          </button>
        ) : (
          <span className="rounded-full bg-tertiary-container px-3 py-1 text-label-sm text-on-tertiary-container">
            Pendiente de sincronizar
          </span>
        )}
      </div>

      {error && <p role="alert" className="mt-2 text-label-md text-error">{error}</p>}
      {canRetry && reservation.meetSyncError && !reservation.meetLink && (
        <p className="mt-2 text-label-sm text-on-surface-variant">{reservation.meetSyncError}</p>
      )}

      {canShowWhiteboard && reservation.meetLink && (
        <p className="mt-3 flex items-start gap-1.5 border-t border-outline-variant pt-3 text-label-sm text-on-surface-variant">
          <MaterialIcon name="draw" className="mt-0.5 shrink-0 text-[16px]" />
          <span>
            Dentro de la reunión puedes abrir la pizarra colaborativa en
            <span className="font-bold text-on-surface"> Actividades → Tus complementos → TutHoras</span>.
            Instálala una vez en tu cuenta y aparecerá en todas las sesiones.
          </span>
        </p>
      )}
    </div>
  );
}
