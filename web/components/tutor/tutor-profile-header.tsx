"use client";

/**
 * Header del perfil del tutor (Stitch 02): avatar, chips de verificación,
 * KPI de reputación real y strip de features.
 *
 * No hay badge de presencia: no existe tracking de conexión, así que «En Línea»
 * era decorativo. Tampoco hay «tasa de asistencia» ni «tiempo de respuesta»:
 * esos números estaban escritos a mano en el JSX.
 */

import { MaterialIcon } from "@/components/material-icon";
import { TutorRating } from "@/components/tutor/tutor-rating";
import { tutorPhotoUrl, type Tutor } from "@/lib/api";
import { formatInstitutions } from "@/lib/institutions";
export function TutorProfileHeader({ tutor, initials }: { tutor: Tutor; initials: string }) {
  return (
    <div className="rounded-xl bg-surface-container-lowest p-6 shadow-sm">
      <div className="flex flex-col gap-6 sm:flex-row sm:items-start">
        {/* Avatar */}
        <div className="relative shrink-0">
          {tutor.photoUrl ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={tutorPhotoUrl(tutor.id)}
              alt={`Foto de ${tutor.name}`}
              className="h-28 w-28 rounded-xl object-cover shadow-md sm:h-36 sm:w-36"
            />
          ) : (
            <div className="grid h-28 w-28 place-items-center rounded-xl bg-gradient-to-br from-primary to-primary-container text-headline-lg font-bold text-on-primary shadow-md sm:h-36 sm:w-36">
              {initials}
            </div>
          )}
        </div>

        {/* Metadata */}
        <div className="min-w-0 flex-1">
          <div className="mb-1.5 flex flex-wrap items-center gap-1.5">
            <span className="inline-flex items-center gap-1 rounded-full bg-primary-fixed px-2.5 py-0.5 text-label-sm font-bold uppercase tracking-wide text-on-primary-fixed">
              <MaterialIcon name="verified" filled className="text-[14px]" />
              Identidad y Títulos Verificados
            </span>
            <span className="inline-flex items-center gap-1 rounded-full bg-surface-container-high px-2.5 py-0.5 text-label-sm text-secondary">
              <MaterialIcon name="school" className="text-[14px]" />
              {formatInstitutions(tutor) || tutor.institution} Docente
            </span>
          </div>
          <h1 className="mb-1 text-headline-lg tracking-tight text-on-surface">{tutor.name}</h1>
          <p className="mb-4 text-title-md text-on-surface-variant">
            {tutor.credentials}
            {tutor.specialization ? ` — ${tutor.specialization}` : ""} • Docente en {formatInstitutions(tutor) || tutor.institution}
          </p>

          {/* KPI strip — solo métricas reales (rating/reseñas derivados de reviews) */}
          <div className="grid grid-cols-1 gap-2 pt-1 sm:grid-cols-2">
            <div className="rounded-lg bg-surface-container-low p-2.5 text-center sm:text-left">
              {tutor.reviews > 0 ? (
                <>
                  <div className="flex items-center justify-center gap-1 text-headline-sm text-tertiary sm:justify-start">
                    <MaterialIcon name="star" filled className="text-[20px] text-tertiary-container" />
                    <span>{tutor.rating.toFixed(2)}</span>
                  </div>
                  <p className="text-label-sm text-on-surface-variant">
                    {tutor.reviews} {tutor.reviews === 1 ? "reseña real" : "reseñas reales"}
                  </p>
                </>
              ) : (
                <div className="flex h-full flex-col items-center justify-center gap-1 sm:items-start">
                  <TutorRating rating={tutor.rating} reviews={tutor.reviews} />
                  <p className="text-label-sm text-on-surface-variant">Sin reseñas aún</p>
                </div>
              )}
            </div>
            <div className="rounded-lg bg-surface-container-low p-2.5 text-center sm:text-left">
              <span className="text-headline-sm font-bold text-on-surface">
                {tutor.reviews > 0 ? `${tutor.reviews}+` : "—"}
              </span>
              <p className="text-label-sm text-on-surface-variant">Sesiones calificadas</p>
            </div>
          </div>
        </div>
      </div>

      {/* Feature pills — solo lo que la plataforma hace hoy: las sesiones son
          por Google Meet y el enlace queda guardado en la reserva. Los iconos
          antiguos anunciaban pizarra vectorial, bitácora PDF y grabación: nada
          de eso existe todavía y prometerlo en el perfil es publicidad falsa. */}
      <div className="mt-4 flex flex-wrap items-center justify-between gap-2 rounded-lg bg-surface-container-low/60 p-3 text-on-surface">
        <div className="flex items-center gap-2 text-label-md">
          <MaterialIcon name="videocam" className="text-[20px] text-primary" />
          <span>Videollamada por Google Meet</span>
        </div>
        <div className="flex items-center gap-2 text-label-md">
          <MaterialIcon name="event_available" className="text-[20px] text-primary" />
          <span>Reserva en minutos</span>
        </div>
        <div className="flex items-center gap-2 text-label-md">
          <MaterialIcon name="payments" className="text-[20px] text-primary" />
          <span>Pago con SINPE Móvil</span>
        </div>
      </div>
    </div>
  );
}
