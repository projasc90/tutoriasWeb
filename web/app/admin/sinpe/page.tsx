"use client";

/**
 * Panel admin: cuenta SINPE Móvil de la plataforma (fila única en BD). Lo que se
 * guarde aquí es lo que el estudiante ve en el checkout: número receptor, titular
 * y motivo del pase. Antes el titular y el motivo estaban escritos en el JSX.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { SinpeAccountForm } from "@/components/admin/sinpe-account-form";
import { useAuth } from "@/hooks/use-auth";
import { useSinpeAccount } from "@/hooks/use-sinpe-account";
import { updateSinpeAccount, type SinpeAccountInput } from "@/lib/api";

export default function AdminSinpePage() {
  const { state: authState } = useAuth();
  const isAdmin = authState.status === "authenticated" && authState.session.role === "Admin";
  const token = authState.status === "authenticated" ? authState.session.token : "";

  const { state, reload } = useSinpeAccount();
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSave = async (account: SinpeAccountInput) => {
    setSaving(true);
    setSaved(false);
    setError(null);
    const result = await updateSinpeAccount(token, account);
    setSaving(false);
    if (result.ok) {
      setSaved(true);
      void reload();
    } else {
      setError(result.error ?? "No se pudo guardar la cuenta SINPE.");
    }
  };

  return (
    <main className="mx-auto w-full max-w-4xl flex-1 px-6 py-10 lg:px-12">
      <header className="mb-8 flex flex-col gap-2">
        <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-secondary-container px-3 py-1 text-label-md font-semibold text-on-secondary-container">
          <MaterialIcon name="admin_panel_settings" className="text-[16px]" />
          Panel de administración
        </span>
        <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
          Cuenta SINPE
        </h1>
        <p className="text-body-md text-on-surface-variant">
          Configura el número receptor, el nombre del titular y el motivo que el
          estudiante copia al pagar su reserva.
        </p>
      </header>

      {!isAdmin && authState.status !== "loading" ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-error/30 bg-error-container/20 py-20 text-center">
          <div className="mb-4 grid h-16 w-16 place-items-center rounded-full bg-error-container">
            <MaterialIcon name="lock" className="text-[28px] text-on-error-container" />
          </div>
          <h2 className="mb-2 text-title-md font-bold text-on-surface">Acceso restringido</h2>
          <p className="mb-6 max-w-xs text-body-md text-on-surface-variant">
            Este panel es solo para administradores. Inicia sesión con una cuenta Admin.
          </p>
        </div>
      ) : state.status === "loading" ? (
        <div className="flex items-center gap-3 rounded-xl bg-surface-container-lowest p-8 shadow-sm">
          <MaterialIcon name="progress_activity" className="animate-spin text-[24px] text-primary" />
          <p className="text-body-lg text-on-surface-variant">Cargando cuenta SINPE…</p>
        </div>
      ) : state.status === "error" ? (
        <div className="flex flex-col items-center gap-4 rounded-xl bg-surface-container-lowest p-12 text-center shadow-sm">
          <MaterialIcon name="error" className="text-[40px] text-error" />
          <p className="text-body-lg text-error">{state.error}</p>
          <button
            type="button"
            onClick={() => void reload()}
            className="rounded-lg bg-primary px-5 py-3 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant"
          >
            Reintentar
          </button>
        </div>
      ) : (
        <SinpeAccountForm
          initial={state.data}
          saving={saving}
          saved={saved}
          error={error}
          onSave={(account) => void handleSave(account)}
        />
      )}
    </main>
  );
}
