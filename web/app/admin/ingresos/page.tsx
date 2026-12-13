"use client";

/**
 * Ingresos de la plataforma (/admin/ingresos).
 *
 * Dos fuentes de dinero, que el Admin necesita ver juntas para cuadrar caja:
 * - **Cargo de servicio**: monto fijo que paga el estudiante además del precio
 *   del tutor. Se reconoce al confirmar el pago y no se devuelve en cancelaciones.
 * - **Comisión porcentual**: se descuenta del pago al tutor al completar la sesión.
 *
 * Los montos son los ya congelados en la reserva y en el ledger: cambiar la regla
 * hoy no reescribe el histórico.
 */

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";
import { useAuth } from "@/hooks/use-auth";
import { usePlatformRevenue } from "@/hooks/use-platform-revenue";
import { formatCrc } from "@/lib/time";
import type { PlatformRevenueMovement } from "@/lib/api";

/** Fecha + hora de un movimiento, en hora de Costa Rica. */
function formatMomentEsCr(iso: string): string {
  return new Intl.DateTimeFormat("es-CR", {
    timeZone: "America/Costa_Rica",
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(iso));
}

/** `2026-11` → «noviembre de 2026». */
function formatMonth(month: string): string {
  const [year, rawMonth] = month.split("-");
  const date = new Date(Date.UTC(Number(year), Number(rawMonth) - 1, 1));
  return new Intl.DateTimeFormat("es-CR", { timeZone: "UTC", month: "long", year: "numeric" })
    .format(date);
}

function MovementRow({ movement }: { movement: PlatformRevenueMovement }) {
  const isFee = movement.kind === "fee";
  return (
    <tr className="border-t border-outline-variant/40">
      <td className="px-4 py-3 text-label-sm text-on-surface-variant whitespace-nowrap">
        {formatMomentEsCr(movement.occurredAt)}
      </td>
      <td className="px-4 py-3">
        <span
          className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-label-sm font-semibold ${
            isFee
              ? "bg-primary-container text-on-primary-container"
              : "bg-secondary-container text-on-secondary-container"
          }`}
        >
          <MaterialIcon name={isFee ? "percent" : "account_balance_wallet"} className="text-[14px]" />
          {isFee ? "Cargo de servicio" : "Comisión"}
        </span>
      </td>
      <td className="px-4 py-3 text-body-md text-on-surface">{movement.tutorName}</td>
      <td className="px-4 py-3 text-body-md text-on-surface-variant">{movement.studentName}</td>
      <td className="px-4 py-3 text-right font-numeric text-body-md text-on-surface-variant">
        {formatCrc(movement.sessionPriceCrc)}
      </td>
      <td className="px-4 py-3 text-right font-numeric text-body-md font-bold text-primary">
        {formatCrc(movement.amountCrc)}
      </td>
    </tr>
  );
}

export default function AdminRevenuePage() {
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;
  const isAdmin = authState.status === "authenticated" && authState.session.role === "Admin";

  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [page, setPage] = useState(1);

  // Cambiar el rango vuelve a la primera página: la página 4 de otro rango no
  // significa nada para el Admin.
  const params = useMemo(
    () => ({
      from: from || undefined,
      to: to || undefined,
      page,
      pageSize: 25,
    }),
    [from, to, page],
  );

  const { state } = usePlatformRevenue(isAdmin ? token : null, params);

  useEffect(() => {
    if (authState.status === "anonymous") router.replace("/login");
  }, [authState.status, router]);

  if (authState.status === "loading" || authState.status === "anonymous") {
    return (
      <main className="flex flex-1 flex-col bg-background min-h-screen">
        <div className="mx-auto max-w-5xl px-6 py-12">
          <p className="text-body-lg text-on-surface-variant">Verificando acceso…</p>
        </div>
      </main>
    );
  }

  if (!isAdmin) {
    return (
      <main className="flex flex-1 flex-col bg-background min-h-screen">
        <div className="mx-auto max-w-5xl px-6 py-12 text-center">
          <h1 className="text-headline-md font-bold text-on-surface">Acceso restringido</h1>
          <p className="mt-2 text-body-md text-on-surface-variant">
            Esta sección es solo para administradores de TutHoras.
          </p>
          <Link href="/login" className="mt-4 inline-block text-primary hover:underline">
            Cambiar de cuenta
          </Link>
        </div>
      </main>
    );
  }

  const data = state.status === "success" ? state.data : null;
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <main className="flex flex-1 flex-col bg-background min-h-screen">
      <section className="bg-surface-container-low border-b border-outline-variant/40">
        <div className="mx-auto max-w-7xl px-6 py-10 lg:px-12">
          <h1 className="text-headline-lg font-bold text-on-surface">Ingresos de la plataforma</h1>
          <p className="mt-1 text-body-md text-on-surface-variant">
            Cargos de servicio cobrados al estudiante y comisiones retenidas al tutor.
            Sin fechas se muestran los últimos 6 meses.
          </p>
        </div>
      </section>

      <section className="mx-auto w-full max-w-7xl px-6 py-8 lg:px-12">
        {/* Rango de fechas */}
        <div className="flex flex-wrap items-end gap-3 rounded-xl bg-surface-container-lowest p-4 shadow-sm">
          <label className="flex flex-col gap-1 text-label-sm font-semibold text-on-surface-variant">
            Desde
            <input
              type="date"
              value={from}
              onChange={(e) => {
                setFrom(e.target.value);
                setPage(1);
              }}
              className="rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
            />
          </label>
          <label className="flex flex-col gap-1 text-label-sm font-semibold text-on-surface-variant">
            Hasta
            <input
              type="date"
              value={to}
              onChange={(e) => {
                setTo(e.target.value);
                setPage(1);
              }}
              className="rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
            />
          </label>
          {(from || to) && (
            <button
              type="button"
              onClick={() => {
                setFrom("");
                setTo("");
                setPage(1);
              }}
              className="mb-0.5 inline-flex items-center gap-1 rounded-lg px-3 py-2 text-label-md text-on-surface-variant hover:bg-surface-container-high hover:text-on-surface"
            >
              <MaterialIcon name="close" className="text-[16px]" />
              Limpiar
            </button>
          )}
        </div>

        {state.status === "loading" ? (
          <div className="mt-6 flex items-center gap-3 rounded-xl bg-surface-container-lowest p-8 shadow-sm">
            <MaterialIcon name="progress_activity" className="animate-spin text-[24px] text-primary" />
            <p className="text-body-lg text-on-surface-variant">Cargando ingresos…</p>
          </div>
        ) : state.status === "error" ? (
          <p className="mt-6 rounded-xl bg-error-container p-4 text-body-md text-on-error-container">
            {state.error}
          </p>
        ) : data ? (
          <>
            {/* Totales del rango */}
            <div className="mt-6 grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
              <article className="rounded-xl border border-outline-variant border-l-4 border-l-primary bg-surface-container-lowest p-5">
                <p className="text-label-md font-semibold uppercase tracking-wider text-secondary">
                  Ingreso total
                </p>
                <p className="mt-1 font-numeric text-headline-lg font-extrabold text-on-surface">
                  {formatCrc(data.totalRevenueCrc)}
                </p>
                <p className="mt-1 text-label-sm text-on-surface-variant">
                  {data.from} → {data.to}
                </p>
              </article>
              <article className="rounded-xl border border-outline-variant border-l-4 border-l-[var(--primary)] bg-surface-container-lowest p-5">
                <p className="text-label-md font-semibold uppercase tracking-wider text-secondary">
                  Cargos de servicio
                </p>
                <p className="mt-1 font-numeric text-headline-md font-bold text-on-surface">
                  {formatCrc(data.feeRevenueCrc)}
                </p>
                <p className="mt-1 text-label-sm text-on-surface-variant">
                  Cobrados al estudiante con el pago
                </p>
              </article>
              <article className="rounded-xl border border-outline-variant border-l-4 border-l-success bg-surface-container-lowest p-5">
                <p className="text-label-md font-semibold uppercase tracking-wider text-secondary">
                  Comisiones
                </p>
                <p className="mt-1 font-numeric text-headline-md font-bold text-on-surface">
                  {formatCrc(data.commissionRevenueCrc)}
                </p>
                <p className="mt-1 text-label-sm text-on-surface-variant">
                  Retenidas al completar la sesión
                </p>
              </article>
              <article className="rounded-xl border border-outline-variant border-l-4 border-l-on-surface-variant bg-surface-container-lowest p-5">
                <p className="text-label-md font-semibold uppercase tracking-wider text-secondary">
                  Sesiones facturadas
                </p>
                <p className="mt-1 font-numeric text-headline-md font-bold text-on-surface">
                  {formatCrc(data.tutorSalesCrc)}
                </p>
                <p className="mt-1 text-label-sm text-on-surface-variant">
                  Precio de los tutores, sin cargos
                </p>
              </article>
            </div>

            {/* Movimientos */}
            <div className="mt-8 overflow-hidden rounded-xl bg-surface-container-lowest shadow-sm">
              <div className="flex flex-wrap items-center justify-between gap-2 px-5 py-4">
                <h2 className="text-title-md font-bold text-on-surface">Movimientos</h2>
                <span className="text-label-md text-on-surface-variant">
                  {data.totalCount} en total · página {data.page} de {totalPages}
                </span>
              </div>

              {data.items.length === 0 ? (
                <div className="px-5 pb-10 pt-4 text-center">
                  <MaterialIcon name="receipt_long" className="text-[36px] text-on-surface-variant" />
                  <p className="mt-2 text-body-md text-on-surface-variant">
                    No hay ingresos en este rango. Define un cargo de servicio en{" "}
                    <Link href="/admin/configuracion" className="text-primary hover:underline">
                      Reglas de reserva
                    </Link>
                    .
                  </p>
                </div>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full min-w-[720px] text-left">
                    <thead className="bg-surface-container-low text-label-sm uppercase tracking-wider text-secondary">
                      <tr>
                        <th className="px-4 py-2 font-semibold">Fecha</th>
                        <th className="px-4 py-2 font-semibold">Origen</th>
                        <th className="px-4 py-2 font-semibold">Tutor</th>
                        <th className="px-4 py-2 font-semibold">Estudiante</th>
                        <th className="px-4 py-2 text-right font-semibold">Sesión</th>
                        <th className="px-4 py-2 text-right font-semibold">Ingreso</th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.items.map((movement) => (
                        <MovementRow
                          key={`${movement.reservationId}-${movement.kind}`}
                          movement={movement}
                        />
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {totalPages > 1 && (
                <div className="flex items-center justify-end gap-2 border-t border-outline-variant/40 px-5 py-3">
                  <button
                    type="button"
                    onClick={() => setPage((p) => Math.max(1, p - 1))}
                    disabled={data.page <= 1}
                    className="inline-flex items-center gap-1 rounded-lg px-3 py-1.5 text-label-md text-on-surface-variant hover:bg-surface-container-high disabled:opacity-40"
                  >
                    <MaterialIcon name="chevron_left" className="text-[18px]" />
                    Anterior
                  </button>
                  <button
                    type="button"
                    onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                    disabled={data.page >= totalPages}
                    className="inline-flex items-center gap-1 rounded-lg px-3 py-1.5 text-label-md text-on-surface-variant hover:bg-surface-container-high disabled:opacity-40"
                  >
                    Siguiente
                    <MaterialIcon name="chevron_right" className="text-[18px]" />
                  </button>
                </div>
              )}
            </div>

            {/* Agrupaciones del rango completo */}
            <div className="mt-8 grid grid-cols-1 gap-6 lg:grid-cols-2">
              <div className="rounded-xl bg-surface-container-lowest p-5 shadow-sm">
                <h2 className="text-title-md font-bold text-on-surface">Por mes</h2>
                {data.months.length === 0 ? (
                  <p className="mt-3 text-body-md text-on-surface-variant">Sin datos.</p>
                ) : (
                  <table className="mt-3 w-full text-left">
                    <thead className="text-label-sm uppercase tracking-wider text-secondary">
                      <tr>
                        <th className="py-2 font-semibold">Mes</th>
                        <th className="py-2 text-right font-semibold">Cargo</th>
                        <th className="py-2 text-right font-semibold">Comisión</th>
                        <th className="py-2 text-right font-semibold">Total</th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.months.map((month) => (
                        <tr key={month.month} className="border-t border-outline-variant/40">
                          <td className="py-2 text-body-md text-on-surface">{formatMonth(month.month)}</td>
                          <td className="py-2 text-right font-numeric text-body-md text-on-surface-variant">
                            {formatCrc(month.feeCrc)}
                          </td>
                          <td className="py-2 text-right font-numeric text-body-md text-on-surface-variant">
                            {formatCrc(month.commissionCrc)}
                          </td>
                          <td className="py-2 text-right font-numeric text-body-md font-bold text-on-surface">
                            {formatCrc(month.totalCrc)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>

              <div className="rounded-xl bg-surface-container-lowest p-5 shadow-sm">
                <h2 className="text-title-md font-bold text-on-surface">Por tutor</h2>
                {data.tutors.length === 0 ? (
                  <p className="mt-3 text-body-md text-on-surface-variant">Sin datos.</p>
                ) : (
                  <table className="mt-3 w-full text-left">
                    <thead className="text-label-sm uppercase tracking-wider text-secondary">
                      <tr>
                        <th className="py-2 font-semibold">Tutor</th>
                        <th className="py-2 text-right font-semibold">Movs.</th>
                        <th className="py-2 text-right font-semibold">Total</th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.tutors.map((tutor) => (
                        <tr key={tutor.tutorId} className="border-t border-outline-variant/40">
                          <td className="py-2 text-body-md text-on-surface">{tutor.tutorName}</td>
                          <td className="py-2 text-right font-numeric text-body-md text-on-surface-variant">
                            {tutor.movementCount}
                          </td>
                          <td className="py-2 text-right font-numeric text-body-md font-bold text-on-surface">
                            {formatCrc(tutor.totalCrc)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>
            </div>
          </>
        ) : null}
      </section>
    </main>
  );
}
