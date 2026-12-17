"use client";

/**
 * Columna derecha del checkout (Stitch 03): snapshot del tutor, resumen de orden
 * con breakdown, total, botón de confirmación y políticas de cancelación (12 h
 * del repo — el mock de Stitch decía 6 h, se corrige a la regla real del glosario).
 */

import Link from "next/link";

import { MaterialIcon } from "@/components/material-icon";
import { TutorRating } from "@/components/tutor/tutor-rating";
import { useBookingRules } from "@/hooks/use-booking-rules";
import { BOOKING_RULES_DEFAULTS } from "@/lib/api";
import { formatCrc } from "@/lib/time";

export function OrderSummary(props: {
  tutorName: string;
  tutorCredentials: string;
  /** URL pública de la foto del tutor (null = avatar con icono). */
  tutorPhotoUrl: string | null;
  tutorRating: number;
  tutorReviews: number;
  /** Subtotal de las sesiones, sin el cargo de servicio. */
  priceCrc: number;
  /** Nº de sesiones del bloque (1 = reserva suelta). */
  sessionCount: number;
  /** Cargo fijo de servicio definido por el Admin (0 = sin cargo). */
  platformFeeCrc: number;
  /** Segundos restantes de la ventana de pago (0 = vencida). */
  secondsLeft: number;
  submitState: SubmitStateLite;
  submitLabel: string;
  onSubmit: () => void;
}) {
  const {
    tutorName, tutorCredentials, tutorPhotoUrl, tutorRating, tutorReviews,
    priceCrc, sessionCount, platformFeeCrc, secondsLeft, submitState, submitLabel, onSubmit,
  } = props;

  // Anticipación mínima de cancelación definida por el Admin (default 12 h)
  const { state: reglasState } = useBookingRules();
  const noticeHoras =
    reglasState.status === "success"
      ? (reglasState.data.cancellationNoticeHours ?? BOOKING_RULES_DEFAULTS.cancellationNoticeHours)
      : BOOKING_RULES_DEFAULTS.cancellationNoticeHours;

  // Texto del cargo: el Admin lo define con el monto; si falta, un genérico.
  const feeLabel =
    reglasState.status === "success" && reglasState.data.platformFeeDescription
      ? reglasState.data.platformFeeDescription
      : "Comisión de servicio";
  const totalCrc = priceCrc + platformFeeCrc;

  return (
    <div className="space-y-4 lg:sticky lg:top-28">
      <div className="rounded-xl bg-surface-container-lowest p-4 shadow-sm">
        <div className="flex items-center gap-3">
          <div className="relative shrink-0">
            {tutorPhotoUrl ? (
              // eslint-disable-next-line @next/next/no-img-element
              <img
                src={tutorPhotoUrl}
                alt={`Foto de ${tutorName}`}
                className="h-16 w-16 rounded-xl object-cover shadow-sm"
              />
            ) : (
              <div className="grid h-16 w-16 place-items-center rounded-xl bg-primary-container text-on-primary-container">
                <MaterialIcon name="person" className="text-[28px]" />
              </div>
            )}
            <span
              className="absolute -bottom-1 -right-1 h-4 w-4 rounded-full border-2 border-surface-container-lowest bg-[#10b981]"
              aria-label="Docente verificado activo"
            />
          </div>
          <div className="min-w-0 flex-1">
            <div className="flex items-center gap-1.5">
              <h3 className="truncate text-title-md font-bold text-on-surface">{tutorName}</h3>
              <MaterialIcon name="verified" className="text-[18px] text-primary" aria-label="Verificado" />
            </div>
            <p className="truncate text-label-sm text-secondary">{tutorCredentials}</p>
            <div className="mt-1 flex items-center gap-2">
              <TutorRating rating={tutorRating} reviews={tutorReviews} showCount={false} />
              {tutorReviews > 0 && (
                <>
                  <span className="text-label-sm text-outline">•</span>
                  <span className="text-label-sm text-on-surface-variant">
                    {tutorReviews} {tutorReviews === 1 ? "reseña" : "reseñas"}
                  </span>
                </>
              )}
            </div>
          </div>
        </div>
      </div>

      <div className="space-y-4 rounded-xl bg-surface-container-lowest p-6 shadow-sm">
        <h3 className="text-headline-sm text-on-surface">Resumen de Orden</h3>
        <div className="space-y-2 text-body-md text-on-surface-variant">
          <div className="flex items-center justify-between">
            <span>{sessionCount > 1 ? `Sesiones magistrales (${sessionCount} h)` : "Sesión Magistral (1 hora)"}</span>
            <span className="font-bold text-on-surface">{formatCrc(priceCrc)}</span>
          </div>
          {platformFeeCrc > 0 && (
            // Mismo tratamiento que en el motor de reserva: datos secundarios
            // en `text-label-sm`, no compiten con el subtotal ni con el total.
            <div className="flex items-center justify-between text-label-sm">
              <span className="flex items-center gap-1">
                {feeLabel}
                {/* Mismo tamaño que `text-label-sm` (11 px): el glifo debe
                    concordar con el texto de la fila, no con un icono normal. */}
                <MaterialIcon name="percent" className="text-[11px] text-outline" aria-label="Cargo de servicio" />
              </span>
              <span className="font-semibold">{formatCrc(platformFeeCrc)}</span>
            </div>
          )}
          <div className="flex items-center justify-between">
            <span>Videollamada y enlace de la sesión</span>
            <span className="rounded bg-surface-container px-2 py-0.5 text-label-sm font-bold text-secondary">INCLUIDO</span>
          </div>
        </div>

        <div className="flex items-baseline justify-between rounded-xl bg-surface-container-low p-4">
          <div>
            <span className="block text-label-sm font-bold uppercase tracking-wider text-secondary">Total a Pagar</span>
          </div>
          <div className="text-right">
            <span className="font-numeric text-headline-lg font-extrabold tracking-tight text-primary">{formatCrc(totalCrc)}</span>
            <span className="ml-1 font-semibold text-on-surface">CRC</span>
          </div>
        </div>

        <button
          type="button"
          onClick={onSubmit}
          disabled={submitState.status === "loading"}
          className="flex w-full items-center justify-center gap-2 rounded-xl bg-primary px-4 py-3.5 text-title-md font-bold text-on-primary shadow-md transition-all hover:shadow-lg active:scale-[0.99] disabled:opacity-50"
        >
          <MaterialIcon name="lock" className="text-[20px]" />
          <span>{submitLabel}</span>
        </button>
        {secondsLeft <= 0 && (
          <p className="text-label-md text-error">La ventana de pago venció: la reserva expirará al recargar.</p>
        )}
        <div className="space-y-2 pt-2">
          <div className="flex items-start gap-2 text-on-surface-variant">
            <MaterialIcon name="event_available" className="mt-0.5 shrink-0 text-[18px] text-primary" />
            <p className="leading-tight">
              <strong>Cancelación con crédito:</strong> hasta {noticeHoras === 1 ? "1 hora" : `${noticeHoras} horas`} antes del inicio, el monto se abona a tu monedero para la próxima reserva.
            </p>
          </div>
          <div className="flex items-start gap-2 text-on-surface-variant">
            <MaterialIcon name="verified" className="mt-0.5 shrink-0 text-[18px] text-primary" />
            <p className="leading-tight">
              <strong>Docentes verificados:</strong> revisamos el título, las certificaciones y la identidad de cada tutor antes de publicar su perfil.
            </p>
          </div>
        </div>

        <div className="flex items-center justify-center gap-3 pt-2 text-label-sm text-outline">
          <span className="flex items-center gap-1">
            <MaterialIcon name="shield" className="text-[14px]" /> Protección al comprador
          </span>
          <span>•</span>
          <span>TutHoras Costa Rica</span>
        </div>
      </div>

      <div className="flex items-center gap-3 rounded-xl bg-surface-container-low p-4">
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-surface-container-highest text-primary">
          <MaterialIcon name="support_agent" className="text-[20px]" />
        </div>
        <div>
          <p className="text-title-md leading-tight text-on-surface">¿Dudas con SINPE o la reserva?</p>
          <Link href="/ayuda" className="text-label-sm text-primary font-semibold hover:underline">
            Ver preguntas frecuentes
          </Link>
        </div>
      </div>
    </div>
  );
}

export type SubmitStateLite =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success" };
