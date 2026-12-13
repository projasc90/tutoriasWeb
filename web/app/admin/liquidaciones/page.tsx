"use client";

/**
 * Panel admin: liquidaciones al tutor por SINPE (ADR-019).
 *
 * Pestañas «Pendientes» / «Historial». En Pendientes las sesiones completadas se
 * agrupan por tutor y se seleccionan con checkbox; el total se calcula con el
 * neto devengado (ya con comisión) que devuelve el servidor. Al registrar el
 * giro se adjunta el comprobante y el total sale del monedero del tutor.
 */

import { useMemo, useState } from "react";
import Link from "next/link";
import { MaterialIcon } from "@/components/material-icon";
import { PayoutDialog } from "@/components/admin/payout-dialog";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { usePayouts } from "@/hooks/use-payouts";
import { openPayoutComprobante } from "@/lib/api";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { PendingTutorPayout } from "@/lib/api";

type Tab = "pending" | "history";

export default function AdminLiquidacionesPage() {
  const { state: authState } = useAuth();
  const isAdmin = authState.status === "authenticated" && authState.session.role === "Admin";
  const token = authState.status === "authenticated" ? authState.session.token : "";

  const { pending, history, state, reload } = usePayouts(isAdmin ? token : "");
  const [tab, setTab] = useState<Tab>("pending");
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [dialogTutor, setDialogTutor] = useState<{ id: string; name: string } | null>(null);
  const [proofError, setProofError] = useState<string | null>(null);
  const toast = useToast();

  // Agrupación por tutor: el giro se registra siempre a un solo tutor.
  const groups = useMemo(() => {
    const map = new Map<string, { tutorId: string; tutorName: string; rows: PendingTutorPayout[] }>();
    for (const row of pending) {
      const group = map.get(row.tutorId) ?? {
        tutorId: row.tutorId,
        tutorName: row.tutorName,
        rows: [],
      };
      group.rows.push(row);
      map.set(row.tutorId, group);
    }
    return [...map.values()];
  }, [pending]);

  const toggle = (reservationId: string) => {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(reservationId)) next.delete(reservationId);
      else next.add(reservationId);
      return next;
    });
  };

  const toggleAll = (rows: PendingTutorPayout[]) => {
    setSelected((prev) => {
      const next = new Set(prev);
      const allSelected = rows.every((r) => next.has(r.reservationId));
      for (const r of rows) {
        if (allSelected) next.delete(r.reservationId);
        else next.add(r.reservationId);
      }
      return next;
    });
  };

  const selectedRows = pending.filter((p) => selected.has(p.reservationId));
  const selectedTotal = selectedRows.reduce((sum, r) => sum + r.amountCrc, 0);
  const selectedTutorIds = new Set(selectedRows.map((r) => r.tutorId));
  const selectionValid = selectedRows.length > 0 && selectedTutorIds.size === 1;

  const openDialog = () => {
    if (!selectionValid) return;
    setDialogTutor({ id: selectedRows[0].tutorId, name: selectedRows[0].tutorName });
  };

  const afterPayout = () => {
    setDialogTutor(null);
    setSelected(new Set());
    reload();
  };

  return (
    <main className="mx-auto w-full max-w-7xl flex-1 px-6 py-10 lg:px-12">
      <header className="mb-8 flex flex-col gap-2">
        <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-secondary-container px-3 py-1 text-label-md font-semibold text-on-secondary-container">
          <MaterialIcon name="admin_panel_settings" className="text-[16px]" />
          Panel de administración
        </span>
        <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">Liquidaciones</h1>
        <p className="text-body-md text-on-surface-variant">
          Gira al tutor lo devengado por sus sesiones completadas. El total se descuenta de su
          monedero y queda el comprobante del SINPE en el historial.
        </p>
      </header>

      {!isAdmin && authState.status !== "loading" ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-error/30 bg-error-container/20 py-20 text-center">
          <div className="mb-4 grid h-16 w-16 place-items-center rounded-full bg-error-container">
            <MaterialIcon name="lock" className="text-[28px] text-on-error-container" />
          </div>
          <h2 className="mb-2 text-title-md font-bold text-on-surface">Acceso restringido</h2>
          <p className="mb-6 max-w-xs text-body-md text-on-surface-variant">
            Esta sección es solo para administradores.
          </p>
          <Link
            href="/login"
            className="rounded-lg bg-primary px-6 py-2.5 text-label-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant"
          >
            Iniciar sesión
          </Link>
        </div>
      ) : isAdmin ? (
        <>
          {proofError && (
            <p role="alert" className="mb-4 rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
              {proofError}
            </p>
          )}

          <div role="tablist" aria-label="Vistas de liquidaciones" className="mb-6 flex gap-1 rounded-lg bg-surface-container-low p-1">
            {(
              [
                ["pending", "Pendientes", pending.length],
                ["history", "Historial", history.length],
              ] as const
            ).map(([key, label, count]) => (
              <button
                key={key}
                type="button"
                role="tab"
                aria-selected={tab === key}
                onClick={() => setTab(key)}
                className={
                  tab === key
                    ? "flex-1 rounded bg-surface-container-lowest px-3 py-2 text-label-md font-semibold text-on-surface shadow-sm"
                    : "flex-1 rounded px-3 py-2 text-label-md font-semibold text-on-surface-variant transition-colors hover:text-on-surface"
                }
              >
                {label}
                {count > 0 && (
                  <span className="ml-1.5 rounded-full bg-primary-container px-1.5 py-0.5 text-label-sm text-on-primary-container">
                    {count}
                  </span>
                )}
              </button>
            ))}
          </div>

          {state.status === "loading" ? (
            <div className="flex flex-col gap-3" aria-busy="true">
              {Array.from({ length: 3 }).map((_, i) => (
                <div key={i} className="h-24 animate-pulse rounded-xl bg-surface-container-lowest shadow-sm" />
              ))}
            </div>
          ) : state.status === "error" ? (
            <p role="alert" className="rounded-xl border border-error/30 bg-error-container/20 p-6 text-body-md text-on-error-container">
              {state.error}
            </p>
          ) : tab === "pending" ? (
            groups.length === 0 ? (
              <div className="flex flex-col items-center justify-center rounded-xl bg-surface-container-lowest py-16 text-center shadow-sm">
                <MaterialIcon name="task_alt" className="text-[40px] text-primary" />
                <p className="mt-2 text-body-md text-on-surface-variant">
                  No hay sesiones pendientes de girar. Todo está al día.
                </p>
              </div>
            ) : (
              <div className="flex flex-col gap-5">
                {groups.map((group) => {
                  const allSelected = group.rows.every((r) => selected.has(r.reservationId));
                  return (
                    <section
                      key={group.tutorId}
                      className="rounded-xl bg-surface-container-lowest p-5 shadow-sm"
                    >
                      <header className="mb-4 flex flex-wrap items-center justify-between gap-2">
                        <div className="flex items-center gap-2.5">
                          <input
                            type="checkbox"
                            checked={allSelected}
                            onChange={() => toggleAll(group.rows)}
                            aria-label={`Seleccionar todas las sesiones de ${group.tutorName}`}
                            className="h-4 w-4 rounded border-outline text-primary focus:ring-primary/30"
                          />
                          <h2 className="text-title-md font-bold text-on-surface">{group.tutorName}</h2>
                          <span className="rounded-full bg-surface-container-high px-2.5 py-0.5 text-label-sm font-semibold text-on-surface-variant">
                            {group.rows.length} sesión{group.rows.length === 1 ? "" : "es"}
                          </span>
                        </div>
                        <p className="text-label-md text-on-surface-variant">
                          Total pendiente:{" "}
                          <strong className="text-on-surface">
                            {formatCrc(group.rows.reduce((s, r) => s + r.amountCrc, 0))}
                          </strong>
                        </p>
                        {/* Teléfono de cobro del tutor: sin él no se puede hacer el pase SINPE. */}
                        <p className="mt-1 flex items-center gap-1 text-label-sm text-on-surface-variant">
                          <MaterialIcon name="smartphone" className="text-[14px]" />
                          {group.rows[0]?.tutorPhone
                            ? `SINPE: ${group.rows[0].tutorPhone}`
                            : "Sin teléfono registrado"}
                        </p>
                      </header>

                      <ul className="flex flex-col divide-y divide-outline-variant/50">
                        {group.rows.map((row) => (
                          <li key={row.reservationId} className="flex items-center gap-3 py-2.5">
                            <input
                              type="checkbox"
                              checked={selected.has(row.reservationId)}
                              onChange={() => toggle(row.reservationId)}
                              aria-label={`Incluir la sesión del ${formatSlotEsCr(row.startAt)}`}
                              className="h-4 w-4 rounded border-outline text-primary focus:ring-primary/30"
                            />
                            <div className="min-w-0 flex-1">
                              <p className="truncate text-body-md font-semibold text-on-surface">
                                {formatSlotEsCr(row.startAt)}
                              </p>
                              <p className="truncate text-label-md text-on-surface-variant">
                                Estudiante: {row.studentName}
                              </p>
                            </div>
                            <span className="text-title-md font-bold text-on-surface">
                              {formatCrc(row.amountCrc)}
                            </span>
                          </li>
                        ))}
                      </ul>
                    </section>
                  );
                })}
              </div>
            )
          ) : history.length === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-xl bg-surface-container-lowest py-16 text-center shadow-sm">
              <MaterialIcon name="receipt_long" className="text-[40px] text-on-surface-variant" />
              <p className="mt-2 text-body-md text-on-surface-variant">
                Todavía no hay giros registrados.
              </p>
            </div>
          ) : (
            <ul className="flex flex-col gap-3">
              {history.map((batch) => (
                <li
                  key={batch.id}
                  className="flex flex-wrap items-center gap-3 rounded-xl bg-surface-container-lowest p-4 shadow-sm"
                >
                  <div className="grid h-10 w-10 shrink-0 place-items-center rounded-full bg-primary-container text-on-primary-container">
                    <MaterialIcon name="payments" className="text-[20px]" />
                  </div>
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-title-md font-bold text-on-surface">{batch.tutorName}</p>
                    <p className="truncate text-label-md text-on-surface-variant">
                      Comprobante {batch.confirmationNumber} · {batch.sessionCount} sesión
                      {batch.sessionCount === 1 ? "" : "es"}
                    </p>
                  </div>
                  <div className="text-right">
                    <p className="text-title-md font-bold text-on-surface">{formatCrc(batch.totalCrc)}</p>
                    <p className="text-label-sm text-on-surface-variant">
                      {formatSlotEsCr(batch.createdAt)}
                    </p>
                  </div>
                  {batch.hasComprobante && (
                    <button
                      type="button"
                      onClick={() =>
                        void openPayoutComprobante(token, batch.id).then((r) => {
                          if (!r.ok) {
                            setProofError(r.error);
                            toast.error(r.error);
                          }
                        })
                      }
                      className="inline-flex items-center gap-1 rounded-lg border border-outline-variant px-3 py-1.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low"
                    >
                      <MaterialIcon name="attachment" className="text-[18px]" />
                      Ver comprobante
                    </button>
                  )}
                </li>
              ))}
            </ul>
          )}
        </>
      ) : null}

      {/* Barra flotante con la selección actual */}
      {selectedRows.length > 0 && (
        <div className="sticky bottom-4 z-30 mt-6 flex flex-wrap items-center justify-between gap-3 rounded-xl bg-inverse-surface px-5 py-3 text-inverse-on-surface shadow-lg">
          <p className="text-body-md">
            {selectedRows.length} sesión{selectedRows.length === 1 ? "" : "es"} seleccionada
            {selectedRows.length === 1 ? "" : "s"} ·{" "}
            <strong>{formatCrc(selectedTotal)}</strong>
          </p>
          <button
            type="button"
            onClick={openDialog}
            disabled={!selectionValid}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
          >
            <MaterialIcon name="send" className="text-[18px]" />
            {selectionValid ? "Girar al tutor" : "Un solo tutor por giro"}
          </button>
        </div>
      )}

      {dialogTutor && selectionValid && (
        <PayoutDialog
          token={token}
          tutorName={dialogTutor.name}
          rows={selectedRows}
          onClose={() => setDialogTutor(null)}
          onCreated={afterPayout}
        />
      )}
    </main>
  );
}
