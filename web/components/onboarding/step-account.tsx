"use client";

import { GoogleSignInButton } from "@/components/auth/google-sign-in-button";
import { MaterialIcon } from "@/components/material-icon";

/** Identidad con la que el postulante continúa el wizard (la aporta Google). */
export type AccountData = {
  fullName: string;
  email: string;
};

/**
 * Paso 1 del wizard: identificación con Google. No se piden contraseñas: la
 * cuenta se crea en el backend en el primer inicio de sesión y el postulante
 * queda autenticado para enviar su postulación.
 */
export function StepAccount({
  onSubmit,
}: {
  onSubmit: () => void;
}) {
  return (
    <div className="flex flex-col gap-5">
      <header>
        <h2 className="text-headline-sm font-bold text-on-surface">Identifícate con Google</h2>
        <p className="mt-1 text-body-md text-on-surface-variant">
          Usaremos el nombre y el correo de tu cuenta de Google para notificarte la decisión de
          verificación. No creamos contraseñas.
        </p>
      </header>

      <GoogleSignInButton onAuthenticated={onSubmit} />

      <p className="flex items-start gap-2 rounded-lg bg-surface-container-low px-3.5 py-3 text-label-md text-on-surface-variant">
        <MaterialIcon name="verified_user" className="text-[18px] text-primary" />
        Google confirma tu correo, así evitamos cuentas falsas entre tutores.
      </p>
    </div>
  );
}
