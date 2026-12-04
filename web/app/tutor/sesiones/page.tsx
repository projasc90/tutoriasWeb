"use client";

/**
 * Panel del tutor: sesiones confirmadas por completar y liquidadas.
 * Patrón espejo de /mis-tutorias: guard de rol Tutor + lista de cards + estado.
 */

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { JoinSession } from "@/components/sessions/join-session";
import { TutorPageHeader, HeaderMetric } from "@/components/tutor/tutor-page-header";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { useTutorSessions } from "@/hooks/use-tutor-sessions";
import { completeSession, fetchTutorEarnings, fetchWallet, retryMeetLink, openPayoutComprobante } from "@/lib/api";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { Reservation, TutorEarnings } from "@/lib/api";

export default function TutorSessionsPage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { state, reload } = useTutorSessions(token);
  const [wallet, setWallet] = useState<number | null>(null);
  const [earnings, setEarnings] = useState<TutorEarnings | null>(null);
  const [payoutError, setPayoutError] = useState<string | null>(null);
  const [completingId, setCompletingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const toast = useToast();

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    (async () => {
      const [walletResult, earningsResult] = await Promise.all([
        fetchWallet(token),
        fetchTutorEarnings(token),
      ]);
      if (cancelled) return;
      if (walletResult.ok) setWallet(walletResult.data.balanceCrc);
      if (earningsResult.ok) setEarnings(earningsResult.data);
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

  // Comprobante SINPE de una liquidación propia (el API valida la propiedad).
  const onOpenProof = async (batchId: string): Promise<void> => {
    if (!token) return;
    setPayoutError(null);
    const result = await openPayoutComprobante(token, batchId, "tutor");
    if (!result.ok) {
      setPayoutError(result.error);
      toast.error(result.error);
    }
  };

  return (
    <main className="flex flex-1 flex-col bg-background min-h-screen">
        <TutorPageHeader
          title="Mis sesiones"
          description="Cierra tus sesiones confirmadas una vez concluidas: el pago se liquida a tu monedero."
          aside={
            <HeaderMetric
              icon="account_balance_wallet"
              label="Monedero"
              value={wallet !== null ? formatCrc(wallet) : "—"}
            />
          }
        />

        <section className="mx-auto w-full max-w-7xl px-6 py-10 lg:px-12">
          {/* Ganancias: pendiente de girar vs. ya girado por SINPE (ADR-019).
              Cards rellenas: el color comunica el estado de un vistazo. */}
          {earnings && (
            <div className="mb-8 grid grid-cols-1 gap-4 sm:grid-cols-3">
              <EarningsCard
                tone="pending"
                icon="schedule"
                label="Pendiente de girar"
                value={formatCrc(earnings.pendingCrc)}
                hint="Sesiones completadas que el equipo aún no te ha transferido."
              />
              <EarningsCard
                tone="settled"
                icon="check_circle"
                label="Ya girado"
                value={formatCrc(earnings.settledCrc)}
                hint="Total transferido a tu cuenta por SINPE."
              />
              <EarningsCard
                tone="balance"
                icon="account_balance_wallet"
                label="Saldo del monedero"
                value={formatCrc(earnings.balanceCrc)}
                hint="Créditos disponibles menos giros."
              />
            </div>
          )}

          {/* Liquidaciones recibidas: cada giro con su comprobante descargable. */}
          {earnings && earnings.payouts.length > 0 && (
            <section className="mb-8" aria-labelledby="payouts-title">
              <h2 id="payouts-title" className="mb-3 text-title-lg font-bold text-on-surface">
                Liquidaciones recibidas
              </h2>
              <ul className="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3">
                {earnings.payouts.map((batch) => (
                  <li
                    key={batch.id}
                    className="flex h-full flex-col gap-3 rounded-xl bg-surface-container-lowest p-4 shadow-sm"
                  >
                    <div className="flex items-start justify-between gap-2">
                      <div className="min-w-0">
                        <p className="text-headline-sm font-bold text-on-surface">
                          {formatCrc(batch.totalCrc)}
                        </p>
                        <p className="mt-0.5 truncate text-label-md text-on-surface-variant">
                          {batch.sessionCount} sesión{batch.sessionCount === 1 ? "" : "es"} ·{" "}
                          {formatSlotEsCr(batch.createdAt)}
                        </p>
                      </div>
                      <span className="shrink-0 rounded-full bg-success/10 px-2.5 py-0.5 text-label-sm font-semibold text-success">
                        Girado
                      </span>
                    </div>

                    <p className="text-label-sm text-on-surface-variant">
                      Comprobante{" "}
                      <span className="font-numeric font-semibold text-on-surface">
                        {batch.confirmationNumber}
                      </span>
                    </p>

                    <button
                      type="button"
                      onClick={() => void onOpenProof(batch.id)}
                      disabled={!batch.hasComprobante}
                      className="mt-auto inline-flex items-center gap-1.5 self-start rounded-lg border border-outline-variant px-3 py-1.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:cursor-not-allowed disabled:opacity-50"
                    >
                      <MaterialIcon name="attachment" className="text-[18px]" />
                      {batch.hasComprobante ? "Ver comprobante" : "Sin comprobante"}
                    </button>
                  </li>
                ))}
              </ul>
              {payoutError && (
                <p role="alert" className="mt-3 text-label-md text-error">
                  {payoutError}
                </p>
              )}
            </section>
          )}

          {state.status === "loading" ? (
            <p className="text-body-lg text-on-surface-variant">Cargando sesiones…</p>
          ) : state.status === "error" ? (
            <p className="text-body-lg text-error">{state.error}</p>
          ) : state.status === "success" && state.data.length === 0 ? (
            <div className="rounded-xl bg-surface-container-lowest p-12 text-center shadow-sm">
              <MaterialIcon name="school" className="text-[40px] text-on-surface-variant" />
              <p className="mt-2 text-body-md text-on-surface-variant">
                Aún no tienes sesiones reservadas.
              </p>
              <Link href="/tutores" className="mt-4 inline-block text-primary hover:underline">
                Ver el directorio
              </Link>
            </div>
          ) : state.status === "success" ? (
            <div className="grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3">
              {state.data.map((r) => {
                const canComplete = r.status === "Confirmed" && hasEnded(r.endAt);
                return (
                  <article key={r.id} className="flex h-full flex-col rounded-xl bg-surface-container-lowest p-5 shadow-sm">
                    <div className="flex flex-wrap items-center gap-3">
                      <h3 className="text-title-md font-bold text-on-surface">{r.studentName}</h3>
                      <span className="rounded-full bg-surface-container-high px-3 py-1 text-label-sm text-on-surface-variant">
                        {r.status === "Confirmed"
                          ? "Confirmada"
                          : r.status === "Completed"
                            ? "Completada"
                            : r.status === "PendingPayment"
                              ? "Esperando pago"
                              : r.status === "Expired"
                                ? "Expirada"
                                : r.status === "Cancelled"
                                  ? "Cancelada"
                                  : "Rechazada"}
                      </span>
                    </div>
                    <p className="mt-2 text-body-md text-on-surface-variant capitalize font-numeric">
                      <span className="text-numeric-table">{formatSlotEsCr(r.startAt)}</span>
                      {" — "}
                      <span className="text-numeric-table">{formatHourEnd(r.endAt)}</span>
                      {" · "}
                      <span className="text-numeric-table">{formatCrc(r.priceCrc)}</span>
                    </p>
                    {r.status === "Completed" && (
                      <p className="mt-2 text-label-md text-on-primary-container rounded-lg bg-primary-container p-3">
                        Sesión completada: el neto ya está en tu monedero.
                      </p>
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
          ) : null}
        </section>
      </main>
  );
}

function hasEnded(isoUtc: string): boolean {
  return new Date(isoUtc).getTime() <= Date.now();
}

/** Tarjeta de una métrica de ganancias (pendiente / girado / saldo).
 *
 * Rellena por estado: el color es la señal principal y el texto va en blanco
 * sobre el relleno (tokens `on-*` del tema, no blanco crudo).
 */
function EarningsCard({
  tone,
  icon,
  label,
  value,
  hint,
}: {
  tone: "pending" | "settled" | "balance";
  icon: string;
  label: string;
  value: string;
  hint: string;
}) {
  // Clases literales: Tailwind las detecta en el build (nada de interpolación
  // dinámica de nombres de clase).
  const shell =
    tone === "pending"
      ? "bg-primary text-on-primary"
      : tone === "settled"
        ? "bg-success text-on-success"
        : "bg-inverse-surface text-inverse-on-surface";

  return (
    <div className={`rounded-xl p-5 shadow-md ${shell}`}>
      <div className="flex items-center gap-2 opacity-90">
        <MaterialIcon name={icon} className="text-[20px]" />
        <span className="text-label-md font-semibold">{label}</span>
      </div>
      <p className="mt-2 text-headline-md font-bold">{value}</p>
      <p className="mt-1 text-label-sm opacity-80">{hint}</p>
    </div>
  );
}

function formatHourEnd(isoUtc: string): string {
  return new Intl.DateTimeFormat("es-CR", {
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
    timeZone: "America/Costa_Rica",
  }).format(new Date(isoUtc));
}
