"use client";

/**
 * Panel del tutor → Monedero: saldo, lo devengado pendiente de girar, el total
 * ya transferido por SINPE y el historial de liquidaciones con su comprobante.
 *
 * Antes estas cifras vivían incrustadas en `/tutor/sesiones` (ADR-019), donde
 * competían con la lista de sesiones. `/tutor/sesiones` se queda solo con las
 * sesiones y el header enlaza aquí.
 *
 * Fuente de datos: `GET /api/tutors/me/payouts` (`TutorEarningsDto`), que ya
 * compone pendiente + girado + saldo del ledger, y el comprobante se descarga
 * con `openPayoutComprobante(..., "tutor")` porque el endpoint exige Bearer.
 */

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { EarningsCard } from "@/components/tutor/earnings-card";
import { TutorPageHeader } from "@/components/tutor/tutor-page-header";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { fetchTutorEarnings, openPayoutComprobante } from "@/lib/api";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { TutorEarnings } from "@/lib/api";

export default function TutorMonederoPage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const [earnings, setEarnings] = useState<TutorEarnings | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [proofError, setProofError] = useState<string | null>(null);
  const toast = useToast();

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    (async () => {
      const result = await fetchTutorEarnings(token);
      if (cancelled) return;
      if (result.ok) setEarnings(result.data);
      else setError(result.error);
    })();
    return () => { cancelled = true; };
  }, [token]);

  if (authState.status === "loading" || authState.status === "anonymous") {
    return (
      <main className="flex flex-1 flex-col bg-background min-h-screen">
        <div className="mx-auto max-w-7xl px-6 py-12">
          <p className="text-body-lg text-on-surface-variant">Cargando…</p>
        </div>
      </main>
    );
  }

  // Comprobante SINPE de una liquidación propia (el API valida la propiedad).
  const onOpenProof = async (batchId: string): Promise<void> => {
    if (!token) return;
    setProofError(null);
    const result = await openPayoutComprobante(token, batchId, "tutor");
    if (!result.ok) {
      setProofError(result.error);
      toast.error(result.error);
    }
  };

  return (
    <main className="flex flex-1 flex-col bg-background min-h-screen">
      <TutorPageHeader
        title="Mi monedero"
        description="Lo que has devengado, lo que el equipo ya te transfirió por SINPE y el saldo disponible."
        aside={
          <Link
            href="/tutor/sesiones"
            className="inline-flex items-center gap-2 rounded-xl border border-outline-variant bg-surface-container-lowest px-4 py-3 text-label-md font-semibold text-primary transition-colors hover:bg-surface-container-low"
          >
            <MaterialIcon name="school" className="text-[20px]" />
            Ir a mis sesiones
          </Link>
        }
      />

      <section className="mx-auto w-full max-w-7xl px-6 py-10 lg:px-12">
        {error ? (
          <p role="alert" className="text-body-lg text-error">{error}</p>
        ) : !earnings ? (
          <p className="text-body-lg text-on-surface-variant">Cargando monedero…</p>
        ) : (
          <>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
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

            <section className="mt-10" aria-labelledby="payouts-title">
              <div className="mb-3 flex flex-wrap items-end justify-between gap-2">
                <h2 id="payouts-title" className="text-title-lg font-bold text-on-surface">
                  Liquidaciones recibidas
                </h2>
                <p className="text-label-md text-on-surface-variant">
                  Cada giro agrupa las sesiones completadas que el equipo te transfirió.
                </p>
              </div>

              {earnings.payouts.length === 0 ? (
                <div className="rounded-xl border border-outline-variant bg-surface-container-lowest p-10 text-center">
                  <MaterialIcon
                    name="receipt_long"
                    className="text-[36px] text-on-surface-variant"
                    aria-hidden="true"
                  />
                  <p className="mt-2 text-body-md text-on-surface-variant">
                    Todavía no tienes liquidaciones. Cuando el equipo te transfiera lo devengado,
                    el giro aparecerá aquí con su comprobante.
                  </p>
                </div>
              ) : (
                <ul className="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3">
                  {earnings.payouts.map((batch) => (
                    <li
                      key={batch.id}
                      className="flex h-full flex-col gap-3 rounded-xl border border-outline-variant bg-surface-container-lowest p-4"
                    >
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="font-numeric text-headline-sm font-bold text-on-surface">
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
                        <MaterialIcon name="attachment" className="text-[18px]" aria-hidden="true" />
                        {batch.hasComprobante ? "Ver comprobante" : "Sin comprobante"}
                      </button>
                    </li>
                  ))}
                </ul>
              )}

              {proofError && (
                <p role="alert" className="mt-3 text-label-md text-error">
                  {proofError}
                </p>
              )}
            </section>

            <p className="mt-10 rounded-xl border border-outline-variant bg-surface-container-low p-4 text-label-md text-on-surface-variant">
              <MaterialIcon name="info" className="mr-1 align-middle text-[16px] text-primary" aria-hidden="true" />
              Las sesiones completadas se liquidan con la comisión de plataforma ya descontada. El
              saldo del monedero refleja los créditos disponibles menos los giros recibidos.
            </p>
          </>
        )}
      </section>
    </main>
  );
}
