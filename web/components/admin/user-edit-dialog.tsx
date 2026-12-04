"use client";

/**
 * Diálogo para editar el nombre de una cuenta desde `/admin/usuarios`.
 *
 * El email no se edita: es la llave de vinculación con Google
 * (`external_subject` es estable, el email no), y cambiarlo rompería la sesión
 * del usuario en el proveedor.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import type { AdminUser } from "@/lib/api";

export function UserEditDialog({
  user,
  submitting,
  onSave,
  onCancel,
}: {
  user: AdminUser;
  submitting: boolean;
  onSave: (fullName: string) => void;
  onCancel: () => void;
}) {
  const [fullName, setFullName] = useState(user.fullName);
  const [error, setError] = useState<string | null>(null);

  const handleSave = () => {
    const trimmed = fullName.trim();
    if (trimmed.length < 3) {
      setError("El nombre debe tener al menos 3 caracteres.");
      return;
    }
    if (trimmed === user.fullName) {
      setError("No hay cambios que guardar.");
      return;
    }
    onSave(trimmed);
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="user-edit-title"
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-6 backdrop-blur-xs"
    >
      <div className="w-full max-w-md rounded-2xl bg-surface-container-lowest p-6 shadow-lg">
        <div className="mb-4 flex items-start gap-3">
          <div className="grid h-10 w-10 shrink-0 place-items-center rounded-lg bg-primary-container text-on-primary-container">
            <MaterialIcon name="edit" className="text-[22px]" />
          </div>
          <div>
            <h2 id="user-edit-title" className="text-title-md font-bold text-on-surface">
              Editar usuario
            </h2>
            <p className="mt-0.5 text-body-md text-on-surface-variant">{user.email}</p>
          </div>
        </div>

        <div className="flex flex-col gap-1.5">
          <label
            htmlFor="user-full-name"
            className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant"
          >
            Nombre completo
          </label>
          <input
            id="user-full-name"
            type="text"
            value={fullName}
            maxLength={200}
            onChange={(e) => {
              setFullName(e.target.value);
              setError(null);
            }}
            className="rounded-lg border border-outline-variant bg-surface-container-lowest px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
          />
          <p className="text-label-sm text-on-surface-variant">
            El correo no se puede cambiar: es el vínculo con la cuenta de Google.
          </p>
        </div>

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
            onClick={handleSave}
            disabled={submitting}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-semibold text-on-primary transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
          >
            {submitting && (
              <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />
            )}
            Guardar
          </button>
        </div>
      </div>
    </div>
  );
}
