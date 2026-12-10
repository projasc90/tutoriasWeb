"use client";

/**
 * Panel del tutor: sesiones confirmadas por completar y liquidadas.
 * Patrón espejo de /mis-tutorias: guard de rol Tutor + lista de cards + estado.
 *
 * El monedero y las liquidaciones recibidas viven en `/tutor/monedero`; aquí
 * solo queda el enlace con el saldo. Las sesiones se pintan agrupadas: primero
 * las que esperan pago, luego las que el tutor debe cerrar, después las
 * próximas, el histórico y al final las canceladas (ver `lib/session-order`).
 */

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { JoinSession } from "@/components/sessions/join-session";
import { WhiteboardSessionButton } from "@/components/whiteboard/whiteboard-session-button";
import { TutorPageHeader } from "@/components/tutor/tutor-page-header";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { useTutorSessions } from "@/hooks/use-tutor-sessions";
import { completeSession, cancelReservationByTutor, fetchWallet, retryMeetLink } from "@/lib/api";
import { RESERVATION_STATUS_LABEL, RESERVATION_STATUS_TONE } from "@/lib/reservation-status";
import { groupSessions } from "@/lib/session-order";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { Reservation } from "@/lib/api";

/** Espejo de `CancelReservationByTutorRequest` en la API: el servidor rechaza fuera de rango. */
const CANCEL_REASON_MIN = 10;
const CANCEL_REASON_MAX = 300;

export default function TutorSessionsPage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { state, reload } = useTutorSessions(token);
  const [wallet, setWallet] = useState<number | null>(null);
  const [completingId, setCompletingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  // Cancelación por el tutor: la justificación es obligatoria (la exige el API).
  const [cancelTarget, setCancelTarget] = useState<Reservation | null>(null);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelError, setCancelError] = useState<string | null>(null);
  const [cancellingId, setCancellingId] = useState<string | null>(null);

  const toast = useToast();

  const sessions = state.status === "success" ? state.data : null;
  const groups = useMemo(
    () => (sessions ? groupSessions(sessions, { role: "tutor" }) : []),
    [sessions],
  );

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    (async () => {
      const walletResult = await fetchWallet(token);
      if (cancelled) return;
      if (walletResult.ok) setWallet(walletResult.data.balanceCrc);
    })();
    return () => { cancelled = true; };
  }, [token, state]); // recarga tras completar una sesión

  if (authState.status === "loading" || authState.status === "anonymous") {
    return (
      <main className="flex flex-1 flex-col bg-background min-h-screen">
        <div className="mx-auto max-w-7xl px-6 py-12">
          <p className="text-body-lg text-on-surface-variant">Cargando…</p>
        </div>
      </main>
    );
  }

  const onComplete = async (r: Reservation) => {
    setActionError(null);
    setCompletingId(r.id);
    const result = await completeSession(token!, r.id);
    setCompletingId(null);
    if (result.ok) {
      reload();
    } else {
      setActionError(result.error);
      toast.error(result.error);
    }
  };

  // Reintento del enlace de la sala cuando la creación automática falló.
  const onRetryMeet = async (r: Reservation): Promise<boolean> => {
    if (!token) return false;
    const result = await retryMeetLink(token, r.id);
    if (result.ok) reload();
    return result.ok && Boolean(result.data.meetLink);
  };

  const openCancel = (r: Reservation) => {
    setCancelTarget(r);
    setCancelReason("");
    setCancelError(null);
  };

  const closeCancel = () => {
    setCancelTarget(null);
    setCancelReason("");
    setCancelError(null);
  };

  const onCancelSession = async (r: Reservation) => {
    if (!token) return;
    setCancelError(null);
    setCancellingId(r.id);
    const result = await cancelReservationByTutor(token, r.id, cancelReason.trim());
    setCancellingId(null);
    if (result.ok) {
      closeCancel();
      reload();
      toast.success("Sesión cancelada. El estudiante ya puede ver el motivo.");
    } else {
      setCancelError(result.error);
    }
  };

  return (
    <main className="flex flex-1 flex-col bg-background min-h-screen">
        <TutorPageHeader
          title="Mis sesiones"
          description="Cierra tus sesiones confirmadas una vez concluidas: el pago se liquida a tu monedero."
          aside={
            <Link
              href="/tutor/monedero"
              aria-label="Ver mi monedero y las liquidaciones recibidas"
              className="inline-flex items-center gap-3 rounded-xl border border-outline-variant bg-surface-container-lowest px-4 py-3 shadow-sm transition-colors hover:bg-surface-container-low"
            >
              <MaterialIcon name="account_balance_wallet" className="text-[24px] text-primary" aria-hidden="true" />
              <div>
                <p className="text-label-md text-on-surface-variant">Monedero</p>
                <p className="font-numeric text-title-md font-bold text-on-surface">
                  {wallet !== null ? formatCrc(wallet) : "—"}
                </p>
              </div>
              <MaterialIcon name="chevron_right" className="text-[20px] text-on-surface-variant" aria-hidden="true" />
            </Link>
          }
        />

        <section className="mx-auto w-full max-w-7xl px-6 py-10 lg:px-12">
          {state.status === "loading" ? (
            <p className="text-body-lg text-on-surface-variant">Cargando sesiones…</p>
          ) : state.status === "error" ? (
            <p className="text-body-lg text-error">{state.error}</p>
          ) : state.status === "success" && state.data.length === 0 ? (
            <div className="rounded-xl border border-outline-variant bg-surface-container-lowest p-12 text-center">
              <MaterialIcon name="school" className="text-[40px] text-on-surface-variant" />
              <p className="mt-2 text-body-md text-on-surface-variant">
                Aún no tienes sesiones reservadas.
              </p>
              <Link href="/tutores" className="mt-4 inline-block text-primary hover:underline">
                Ver el directorio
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
                      const canComplete = r.status === "Confirmed" && hasEnded(r.endAt);
                      // Mismo criterio que `ReservationStateMachine.CanCancelByTutor`:
                      // una confirmada ya vencida se completa, no se cancela.
                      const canCancelByTutor =
                        (r.status === "PendingPayment" || r.status === "Confirmed") &&
                        !hasEnded(r.endAt);
                      return (
                        <article key={r.id} className="flex h-full flex-col rounded-xl border border-outline-variant bg-surface-container-lowest p-5">
                          <div className="flex flex-wrap items-center gap-3">
                            <h3 className="text-title-md font-bold text-on-surface">{r.studentName}</h3>
                            <span className={`rounded-full px-2.5 py-0.5 text-label-sm font-semibold ${RESERVATION_STATUS_TONE[r.status]}`}>
                              {RESERVATION_STATUS_LABEL[r.status]}
                            </span>
                          </div>
                          <p className="mt-2 text-body-md text-on-surface-variant capitalize font-numeric">
                            <span className="text-numeric-table">{formatSlotEsCr(r.startAt)}</span>
                            {" — "}
                            <span className="text-numeric-table">{formatHourEnd(r.endAt)}</span>
                            {" · "}
                            <span className="text-numeric-table">{formatCrc(r.priceCrc)}</span>
                          </p>
                          {/* Qué debe preparar el tutor: materia obligatoria y temas
                              opcionales que el alumno escribió en el checkout. */}
                          {r.subject && (
                            <p className="mt-2 flex items-center gap-1.5 text-label-md font-semibold text-primary">
                              <MaterialIcon name="menu_book" className="text-[16px]" aria-hidden="true" />
                              {r.subject}
                            </p>
                          )}
                          {r.topics && (
                            <div className="mt-2 rounded-lg bg-surface-container-low p-3">
                              <p className="flex items-center gap-1.5 text-label-sm font-bold uppercase tracking-wider text-secondary">
                                <MaterialIcon name="notes" className="text-[14px]" aria-hidden="true" />
                                Temas de la sesión
                              </p>
                              <p className="mt-1 text-body-md text-on-surface">{r.topics}</p>
                            </div>
                          )}
                          {r.status === "Cancelled" && r.cancellationReason && (
                            <p className="mt-2 text-label-md text-error">
                              Cancelada por el tutor: {r.cancellationReason}
                            </p>
                          )}
                          {r.status === "Completed" && (
                            <div className="mt-2 flex flex-wrap items-center gap-2">
                              <p className="min-w-0 flex-1 text-label-md text-on-primary-container rounded-lg bg-primary-container p-3">
                                Sesión completada: el neto ya está en tu monedero.
                              </p>
                              {token && (
                                <WhiteboardSessionButton
                                  token={token}
                                  reservationId={r.id}
                                  title={`${r.studentName ?? "Estudiante"} · ${formatSlotEsCr(r.startAt)}`}
                                  compact
                                />
                              )}
                            </div>
                          )}
                          {r.status === "Confirmed" && (
                            <div className="mt-3">
                              <JoinSession
                                reservation={r}
                                canRetry
                                onRetry={() => onRetryMeet(r)}
                              />
                            </div>
                          )}
                          {(canComplete || canCancelByTutor) && (
                            <div className="mt-auto flex flex-wrap items-center gap-2 pt-4">
                              {canComplete && (
                                <button
                                  type="button"
                                  disabled={completingId === r.id}
                                  onClick={() => onComplete(r)}
                                  className="rounded-lg bg-primary px-4 py-2 text-on-primary text-label-md font-bold hover:bg-on-primary-fixed-variant disabled:opacity-50"
                                >
                                  {completingId === r.id ? "Completando…" : "Completar sesión"}
                                </button>
                              )}
                              {canCancelByTutor && (
                                <button
                                  type="button"
                                  onClick={() => openCancel(r)}
                                  className="rounded-lg border border-error px-4 py-2 text-error text-label-md font-bold hover:bg-error hover:text-on-error"
                                >
                                  Cancelar sesión
                                </button>
                              )}
                            </div>
                          )}
                          {actionError && completingId === r.id && (
                            <p className="mt-2 text-label-md text-error">{actionError}</p>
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

        {/* Modal de cancelación: el tutor debe justificar el motivo y el estudiante lo verá. */}
        {cancelTarget && (
          <div
            className="fixed inset-0 z-50 grid place-items-center bg-black/50 p-4"
            role="dialog"
            aria-modal="true"
            aria-labelledby="cancel-session-title"
          >
            <div className="w-full max-w-md rounded-xl bg-surface-container-lowest p-6 shadow-xl">
              <h2 id="cancel-session-title" className="text-title-md font-bold text-on-surface">
                Cancelar sesión
              </h2>
              <p className="mt-2 text-body-md text-on-surface-variant">
                Vas a cancelar la sesión con <strong>{cancelTarget.studentName}</strong> del{" "}
                {formatSlotEsCr(cancelTarget.startAt)}.
              </p>
              <p className="mt-3 rounded-lg bg-tertiary-container p-3 text-label-md text-on-tertiary-container">
                {cancelTarget.status === "Confirmed"
                  ? "El estudiante recibirá el monto íntegro en su monedero: al ser una cancelación tuya, no aplica la ventana de anticipación."
                  : "La reserva todavía no tiene pago confirmado, así que no hay monto que devolver."}
              </p>
              <label htmlFor="cancel-reason" className="mt-4 flex flex-col gap-1.5">
                <span className="text-label-md font-semibold text-on-surface">
                  Motivo (mínimo {CANCEL_REASON_MIN} caracteres)
                </span>
                <textarea
                  id="cancel-reason"
                  value={cancelReason}
                  onChange={(event) => setCancelReason(event.target.value)}
                  rows={3}
                  maxLength={CANCEL_REASON_MAX}
                  placeholder="Ej. tuve una emergencia familiar y no podré atender."
                  className="rounded-lg bg-surface-container-low px-3 py-2 text-on-surface focus:outline-none focus:ring-2 focus:ring-primary"
                />
                <span className="self-end text-label-sm text-on-surface-variant">
                  {cancelReason.trim().length}/{CANCEL_REASON_MAX}
                </span>
              </label>
              {cancelError && (
                <p role="alert" className="mt-2 text-label-md text-error">{cancelError}</p>
              )}
              <div className="mt-4 flex justify-end gap-2">
                <button
                  type="button"
                  onClick={closeCancel}
                  className="rounded-lg border border-outline px-4 py-2 text-on-surface"
                >
                  Volver
                </button>
                <button
                  type="button"
                  onClick={() => void onCancelSession(cancelTarget)}
                  disabled={
                    cancelReason.trim().length < CANCEL_REASON_MIN ||
                    cancellingId === cancelTarget.id
                  }
                  className="rounded-lg bg-error px-4 py-2 text-on-error font-bold disabled:opacity-50"
                >
                  {cancellingId === cancelTarget.id ? "Cancelando…" : "Sí, cancelar"}
                </button>
              </div>
            </div>
          </div>
        )}
      </main>
  );
}

function hasEnded(isoUtc: string): boolean {
  return new Date(isoUtc).getTime() <= Date.now();
}

function formatHourEnd(isoUtc: string): string {
  return new Intl.DateTimeFormat("es-CR", {
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
    timeZone: "America/Costa_Rica",
  }).format(new Date(isoUtc));
}
