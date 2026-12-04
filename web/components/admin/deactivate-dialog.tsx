"use client";

/**
 * Diálogo de desactivación / reactivación de una cuenta.
 *
 * Desactivar es una acción sensible: explica el efecto real (bloquea el login,
 * revoca las sesiones abiertas y saca al tutor del catálogo) y pide un motivo
 * que queda como auditoría funcional. Reactivar no pide motivo.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import type { AdminUser } from "@/lib/api";

export function DeactivateDialog({
  user,
  submitting,
  onConfirm,
  onCancel,
}: {
  user: AdminUser;
  submitting: boolean;
  /** Motivo solo se envía al desactivar; al reactivar llega undefined. */
  onConfirm: (reason: string | undefined) => void;
  onCancel: () => void;
}) {
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  const deactivating = user.isActive;

  const handleConfirm = () => {
    if (deactivating) {
      if (reason.trim().length < 5) {
        setError("Describe el motivo (mínimo 5 caracteres).");
        return;
      }
      onConfirm(reason.trim());
      return;
    }
    onConfirm(undefined);
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="deactivate-dialog-title"
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-6 backdrop-blur-xs"
    >
      <div className="w-full max-w-md rounded-2xl bg-surface-container-lowest p-6 shadow-lg">
        <div className="mb-4 flex items-start gap-3">
          <div
            className={`grid h-10 w-10 shrink-0 place-items-center rounded-lg ${
              deactivating
                ? "bg-error-container text-on-error-container"
                : "bg-primary-container text-on-primary-container"
            }`}
          >
            <MaterialIcon name={deactivating ? "block" : "check_circle"} className="text-[22px]" />
          </div>
          <div>
            <h2 id="deactivate-dialog-title" className="text-title-md font-bold text-on-surface">
              {deactivating ? "Desactivar cuenta" : "Reactivar cuenta"}
            </h2>
            <p className="mt-0.5 text-body-md text-on-surface-variant">{user.fullName}</p>
          </div>
        </div>

        {deactivating ? (
          <>
            <ul className="mb-4 flex flex-col gap-1.5 text-body-md text-on-surface-variant">
              <li className="flex items-start gap-2">
                <MaterialIcon name="chevron_right" className="mt-0.5 text-[18px]" />
                No podrá iniciar sesión (se rechaza con «cuenta desactivada»).
              </li>
              <li className="flex items-start gap-2">
                <MaterialIcon name="chevron_right" className="mt-0.5 text-[18px]" />
                Sus sesiones abiertas se cierran en menos de 30 segundos.
              </li>
              {user.role === "Tutor" && (
                <li className="flex items-start gap-2">
                  <MaterialIcon name="chevron_right" className="mt-0.5 text-[18px]" />
                  Desaparece del catálogo público y no admite reservas nuevas.
                </li>
              )}
            </ul>

            <div className="flex flex-col gap-1.5">
              <label
                htmlFor="deactivation-reason"
                className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant"
              >
                Motivo
              </label>
              <textarea
                id="deactivation-reason"
                value={reason}
                rows={3}
                maxLength={300}
                onChange={(e) => {
                  setReason(e.target.value);
                  setError(null);
                }}
                placeholder="Ej. comprobantes duplicados, suplantación de identidad…"
                className="resize-none rounded-lg border border-outline-variant bg-surface-container-lowest px-3 py-2.5 text-body-md text-on-surface placeholder:text-outline focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
              />
            </div>
          </>
        ) : (
          <p className="mb-4 text-body-md text-on-surface-variant">
            La cuenta volverá a estar disponible: podrá iniciar sesión y, si es tutor, aparecerá de
            nuevo en el catálogo.
          </p>
        )}

        {error && (
          <p role="alert" className="mt-3 rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
            {error}
          </p>
        )}

        <div className="mt-6 flex justify-end gap-2">
          <button
            type="button"
            onClick={onCancel}
            disabled={submitting}
            className="rounded-lg border border-outline-variant px-4 py-2 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-50"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={handleConfirm}
            disabled={submitting}
            className={`inline-flex items-center gap-1.5 rounded-lg px-4 py-2 text-label-md font-semibold transition-colors disabled:opacity-50 ${
              deactivating
                ? "bg-error text-on-error hover:opacity-90"
                : "bg-primary text-on-primary hover:bg-on-primary-fixed-variant"
            }`}
          >
            {submitting && (
              <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />
            )}
            {deactivating ? "Desactivar" : "Reactivar"}
          </button>
        </div>
      </div>
    </div>
  );
}
