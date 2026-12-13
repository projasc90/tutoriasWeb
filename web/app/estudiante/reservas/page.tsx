"use client";

/**
 * Panel del estudiante → Reservas: gestiona reservas, completa pagos
 * pendientes y cancela con la política de anticipación del Admin
 * (booking_rules). Contenido migrado de /mis-tutorias (hoy redirect).
 * Patrón espejo de /admin/tutores: guard de sesión + lista de cards.
 */

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { ReviewDialog } from "@/components/reviews/review-dialog";
import { JoinSession } from "@/components/sessions/join-session";
import { WhiteboardSessionButton } from "@/components/whiteboard/whiteboard-session-button";
import { StarRow } from "@/components/tutor/tutor-rating";
import { useAuth } from "@/hooks/use-auth";
import { useMyReservations } from "@/hooks/use-my-reservations";
import { useMyReviews } from "@/hooks/use-my-reviews";
import { useReservation } from "@/hooks/use-reservation";
import { useBookingRules } from "@/hooks/use-booking-rules";
import { BOOKING_RULES_DEFAULTS, createReview, updateReview } from "@/lib/api";
import { RESERVATION_STATUS_LABEL, RESERVATION_STATUS_TONE } from "@/lib/reservation-status";
import { canEditReview, canReview } from "@/lib/reviews";
import { groupSessions } from "@/lib/session-order";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { Reservation } from "@/lib/api";

function hoursUntil(isoUtc: string): number {
  return (new Date(isoUtc).getTime() - Date.now()) / 3_600_000;
}

export default function StudentReservasPage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { state, reload } = useMyReservations(token);
  const reservationApi = useReservation();
  const { state: reglasState } = useBookingRules();
  const { byReservation, reload: reloadReviews } = useMyReviews(token);

  // Anticipación mínima de cancelación definida por el Admin (default 12 h)
  const noticeHoras =
    reglasState.status === "success"
      ? (reglasState.data.cancellationNoticeHours ?? BOOKING_RULES_DEFAULTS.cancellationNoticeHours)
      : BOOKING_RULES_DEFAULTS.cancellationNoticeHours;

  const [confirmCancel, setConfirmCancel] = useState<Reservation | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  // Calificación de sesiones finalizadas
  const [reviewTarget, setReviewTarget] = useState<Reservation | null>(null);
  const [reviewError, setReviewError] = useState<string | null>(null);
  const [submittingReview, setSubmittingReview] = useState(false);

  const existingReview = useMemo(
    () => (reviewTarget ? byReservation.get(reviewTarget.id) ?? null : null),
    [reviewTarget, byReservation],
  );

  // Orden de presentación: pendientes de pago, próximas (la más cercana arriba),
  // anteriores y al final las canceladas/rechazadas/expiradas.
  const sessions = state.status === "success" ? state.data : null;
  const groups = useMemo(
    () => (sessions ? groupSessions(sessions, { role: "student" }) : []),
    [sessions],
  );

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  if (authState.status === "loading" || authState.status === "anonymous") {
    return (
      <main className="flex flex-1 flex-col bg-background min-h-screen">
        <div className="mx-auto max-w-7xl px-6 py-12">
          <p className="text-body-lg text-on-surface-variant">Cargando…</p>
        </div>
      </main>
    );
  }

  const onCancel = async (r: Reservation, reschedule = false) => {
    setActionError(null);
    const result = await reservationApi.cancel(token!, r.id);
    if (result.ok) {
      setConfirmCancel(null);
      reload();
      if (reschedule) {
        // Reprogramación = cancelar + crear: elige nuevo horario con el mismo tutor
        router.push(`/tutores/${r.tutorId}`);
      }
    } else {
      setActionError(result.error);
    }
  };

  const onSubmitReview = async (stars: number, comment: string | null) => {
    if (!reviewTarget || !token) return;

    setSubmittingReview(true);
    setReviewError(null);

    const result = existingReview
      ? await updateReview(token, existingReview.id, { stars, comment })
      : await createReview(token, { reservationId: reviewTarget.id, stars, comment });

    setSubmittingReview(false);

    if (!result.ok) {
      setReviewError(result.error);
      return;
    }

    setReviewTarget(null);
    reloadReviews();
  };

  return (
    <main className="flex flex-1 flex-col bg-background min-h-screen">
      <section className="bg-surface-container-low border-b border-outline-variant/40">
        <div className="mx-auto max-w-7xl px-6 py-10 lg:px-12">
          <h1 className="text-headline-lg font-bold text-on-surface">Mis reservas</h1>
          <p className="mt-1 text-body-md text-on-surface-variant">
            Gestiona tus reservas y completa pagos pendientes. Tu saldo vive en{" "}
            <Link href="/estudiante/monedero" className="text-primary font-semibold hover:underline">
              Monedero
            </Link>
            .
          </p>
        </div>
      </section>

      <section className="mx-auto w-full max-w-7xl px-6 py-10 lg:px-12">
        {state.status === "loading" ? (
          <p className="text-body-lg text-on-surface-variant">Cargando reservas…</p>
        ) : state.status === "error" ? (
          <p className="text-body-lg text-error">{state.error}</p>
        ) : state.status === "success" && state.data.length === 0 ? (
          <div className="rounded-xl border border-outline-variant bg-surface-container-lowest p-12 text-center">
            <MaterialIcon name="event_available" className="text-[40px] text-on-surface-variant" />
            <p className="mt-2 text-body-md text-on-surface-variant">Aún no tienes reservas.</p>
            <Link href="/tutores" className="mt-4 inline-flex items-center gap-2 rounded-lg bg-primary px-5 py-3 text-on-primary text-label-md font-bold">
              Explorar tutores
            </Link>
          </div>
        ) : state.status === "success" ? (
          <div className="space-y-10">
            {groups.map((group) => (
              <section key={group.key} aria-labelledby={`group-${group.key}`}>
                <div className="mb-3 flex items-center gap-2">
                  <h2 id={`group-${group.key}`} className="text-title-lg font-bold text-on-surface">
                    {group.title}
                  </h2>
                  <span className="rounded-full bg-surface-container-high px-2.5 py-0.5 text-label-sm font-semibold text-on-surface-variant">
                    {group.items.length}
                  </span>
                </div>
                <div className="grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3">
                  {group.items.map((r) => {
                    const hrs = hoursUntil(r.startAt);
                    const canCancel = (r.status === "PendingPayment" || r.status === "Confirmed") && hrs > 0;
                    const review = byReservation.get(r.id) ?? null;
                    const reviewable = !review && canReview(r.status, r.endAt);
                    const editable = review !== null && canEditReview(review.createdAt);
                    const cancelPolicy =
                      r.status === "PendingPayment"
                        ? hrs > 0
                          ? "Sin pago confirmado: cancelar no genera crédito."
                          : "La ventana de pago ya venció."
                        : hrs >= noticeHoras
                          ? `Cancelación con ≥${noticeHoras} h: el monto vuelve a tu monedero.`
                          : hrs > 0
                            ? `Cancelación con <${noticeHoras} h: el tutor ya reservó su tiempo, no hay reembolso.`
                            : "La sesión ya pasó.";
                    return (
                      <article key={r.id} className="flex h-full flex-col rounded-xl border border-outline-variant bg-surface-container-lowest p-5">
                        <div className="flex flex-wrap items-center gap-3">
                          <h3 className="text-title-md font-bold text-on-surface">{r.tutorName}</h3>
                          <span className={`rounded-full px-2.5 py-0.5 text-label-sm font-semibold ${RESERVATION_STATUS_TONE[r.status]}`}>
                            {RESERVATION_STATUS_LABEL[r.status]}
                          </span>
                        </div>
                        <p className="mt-1 text-body-md text-on-surface">
                          {formatSlotEsCr(r.startAt)}
                        </p>
                        <p className="font-numeric text-label-md text-on-surface-variant">
                          Reserva #{r.id.slice(0, 8)} · <span className="text-numeric-table">{formatCrc(r.priceCrc)}</span>
                        </p>
                        {/* Contacto del tutor solo en sesiones pagadas: el API no lo
                            envía en PendingPayment, así que aquí basta con el estado. */}
                        {(r.status === "Confirmed" || r.status === "Completed") && r.tutorPhone && (
                          <a
                            href={`tel:${r.tutorPhone}`}
                            className="mt-2 inline-flex w-fit items-center gap-1.5 rounded-lg bg-surface-container-low px-2.5 py-1 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container"
                          >
                            <MaterialIcon name="smartphone" className="text-[16px]" />
                            Contacto del tutor: {r.tutorPhone}
                          </a>
                        )}
                        {r.status === "Rejected" && r.decisionReason && (
                          <p className="mt-2 text-label-md text-error">Motivo: {r.decisionReason}</p>
                        )}
                        {r.status === "Cancelled" && r.cancellationReason && (
                          <p className="mt-2 text-label-md text-error">
                            Cancelada por el tutor: {r.cancellationReason}
                          </p>
                        )}
                        {(r.status === "Confirmed" || r.status === "Completed") && r.meetLink && (
                          <div className="mt-4">
                            <JoinSession reservation={r} />
                          </div>
                        )}
                        {r.status === "Completed" && token && (
                          <div className="mt-3">
                            <WhiteboardSessionButton
                              token={token}
                              reservationId={r.id}
                              title={`${r.tutorName} · ${formatSlotEsCr(r.startAt)}`}
                              compact
                            />
                          </div>
                        )}
                        <div className="mt-auto flex flex-wrap gap-2 pt-4">
                          {r.status === "PendingPayment" && (
                            <Link href={`/checkout/${r.id}`} className="rounded-lg bg-primary px-4 py-2 text-on-primary text-label-md font-bold hover:bg-on-primary-fixed-variant">
                              Completar pago
                            </Link>
                          )}
                          {canCancel && (
                            <button
                              type="button"
                              onClick={() => { setConfirmCancel(r); setActionError(null); }}
                              className="rounded-lg border border-error px-4 py-2 text-error text-label-md font-bold hover:bg-error hover:text-on-error"
                            >
                              Cancelar reserva
                            </button>
                          )}
                          {reviewable && (
                            <button
                              type="button"
                              onClick={() => { setReviewTarget(r); setReviewError(null); }}
                              className="inline-flex items-center gap-1.5 rounded-lg bg-tertiary px-4 py-2 text-label-md font-bold text-on-tertiary hover:bg-tertiary/90"
                            >
                              <MaterialIcon name="star" className="text-[16px]" />
                              Calificar sesión
                            </button>
                          )}
                          {editable && (
                            <button
                              type="button"
                              onClick={() => { setReviewTarget(r); setReviewError(null); }}
                              className="inline-flex items-center gap-1.5 rounded-lg border border-primary px-4 py-2 text-label-md font-bold text-primary hover:bg-primary hover:text-on-primary"
                            >
                              <MaterialIcon name="edit" className="text-[16px]" />
                              Editar reseña
                            </button>
                          )}
                        </div>
                        {review && (
                          <div className="mt-3 flex flex-wrap items-center gap-2 rounded-lg bg-surface-container-low px-3 py-2">
                            <StarRow stars={review.stars} />
                            <span className="text-label-sm text-on-surface-variant">
                              Tu reseña{review.comment ? `: «${review.comment}»` : ""}
                            </span>
                          </div>
                        )}
                        {canCancel && (
                          <p className="mt-2 text-label-sm text-on-surface-variant">{cancelPolicy}</p>
                        )}
                      </article>
                    );
                  })}
                </div>
              </section>
            ))}
          </div>
        ) : null}
      </section>

      {/* Modal de cancelación */}
      {confirmCancel && (
        <div className="fixed inset-0 z-50 grid place-items-center bg-black/50 p-4" role="dialog" aria-modal="true">
          <div className="w-full max-w-md rounded-xl bg-surface-container-lowest p-6 shadow-xl">
            <h2 className="text-title-md font-bold text-on-surface">Cancelar reserva</h2>
            <p className="mt-2 text-body-md text-on-surface-variant">
              Vas a cancelar la sesión con <strong>{confirmCancel.tutorName}</strong> programada para {formatSlotEsCr(confirmCancel.startAt)}.
            </p>
            <p className="mt-3 rounded-lg bg-tertiary-container p-3 text-label-md text-on-tertiary-container">
              {confirmCancel.status === "PendingPayment"
                ? "La reserva aún no tiene pago confirmado: no se generará crédito."
                : hoursUntil(confirmCancel.startAt) >= noticeHoras
                  ? `Faltan ≥${noticeHoras} h. El monto se acreditará a tu monedero.`
                  : `Faltan <${noticeHoras} h. No hay reembolso (el tutor ya reservó su tiempo).`}
            </p>
            {actionError && <p className="mt-3 text-label-md text-error">{actionError}</p>}
            <div className="mt-4 flex justify-end gap-2">
              {confirmCancel.status === "Confirmed" && hoursUntil(confirmCancel.startAt) >= noticeHoras && (
                <button
                  type="button"
                  onClick={() => onCancel(confirmCancel, true)}
                  className="mr-auto rounded-lg border border-primary px-4 py-2 text-primary text-label-md font-bold hover:bg-primary hover:text-on-primary"
                >
                  Reprogramar (acredita y elige otro horario)
                </button>
              )}
              <button
                type="button"
                onClick={() => setConfirmCancel(null)}
                className="rounded-lg border border-outline px-4 py-2 text-on-surface"
              >
                Volver
              </button>
              <button
                type="button"
                onClick={() => onCancel(confirmCancel)}
                className="rounded-lg bg-error px-4 py-2 text-on-error font-bold"
              >
                Sí, cancelar
              </button>
            </div>
          </div>
        </div>
      )}
      {/* Modal de calificación */}
      {reviewTarget && (
        <ReviewDialog
          tutorName={reviewTarget.tutorName}
          sessionLabel={formatSlotEsCr(reviewTarget.startAt)}
          initialStars={existingReview?.stars ?? 0}
          initialComment={existingReview?.comment ?? ""}
          isEditing={existingReview !== null}
          submitting={submittingReview}
          serverError={reviewError}
          onSubmit={onSubmitReview}
          onCancel={() => { setReviewTarget(null); setReviewError(null); }}
        />
      )}
    </main>
  );
}
