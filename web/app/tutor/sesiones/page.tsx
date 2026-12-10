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
import { completeSession, fetchWallet, retryMeetLink } from "@/lib/api";
import { RESERVATION_STATUS_LABEL, RESERVATION_STATUS_TONE } from "@/lib/reservation-status";
import { groupSessions } from "@/lib/session-order";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { Reservation } from "@/lib/api";

export default function TutorSessionsPage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { state, reload } = useTutorSessions(token);
  const [wallet, setWallet] = useState<number | null>(null);
  const [completingId, setCompletingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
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
                          {canComplete && (
                            <button
                              type="button"
                              disabled={completingId === r.id}
                              onClick={() => onComplete(r)}
                              className="mt-auto self-start rounded-lg bg-primary px-4 py-2 text-on-primary text-label-md font-bold hover:bg-on-primary-fixed-variant disabled:opacity-50"
                            >
                              {completingId === r.id ? "Completando…" : "Completar sesión"}
                            </button>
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
