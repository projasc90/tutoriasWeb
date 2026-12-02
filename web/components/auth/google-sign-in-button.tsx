"use client";

/**
 * Botón único de autenticación: "Continuar con Google".
 *
 * Google es el único proveedor de identidad de la UI. El botón abre el popup de
 * Firebase a través de `loginWithGoogle` del contexto de sesión y muestra los
 * estados de carga/error sin dejar el botón bloqueado.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { useAuth } from "@/hooks/use-auth";

/** Isotipo oficial de Google (cuatro colores) para el botón. */
function GoogleGlyph() {
  return (
    <svg width="18" height="18" viewBox="0 0 48 48" aria-hidden focusable="false">
      <path
        fill="#EA4335"
        d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z"
      />
      <path
        fill="#4285F4"
        d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z"
      />
      <path
        fill="#FBBC05"
        d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z"
      />
      <path
        fill="#34A853"
        d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z"
      />
    </svg>
  );
}

export function GoogleSignInButton({
  redirect,
  onAuthenticated,
  className = "",
}: {
  /** Ruta interna a la que navegar tras autenticarse (por defecto /panel). */
  redirect?: string | null;
  /**
   * Alternativa a la navegación: si se define, se invoca en lugar de navegar.
   * Lo usa el wizard de postulación, que debe continuar en el mismo paso.
   */
  onAuthenticated?: () => void;
  className?: string;
}) {
  const { loginWithGoogle, state } = useAuth();
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Mientras se restaura la sesión no se permite iniciar otra.
  const disabled = submitting || state.status === "loading";

  const handleClick = async () => {
    setSubmitting(true);
    setError(null);
    const result = await loginWithGoogle();
    if (!result.ok) {
      setError(result.error ?? "No se pudo iniciar sesión con Google.");
      setSubmitting(false);
      return;
    }
    if (onAuthenticated) {
      onAuthenticated();
      return;
    }
    // Destino final resuelto por la página (respeta redirect interno seguro).
    window.location.assign(redirect ?? "/panel");
  };

  return (
    <div className={`flex flex-col gap-3 ${className}`}>
      <button
        type="button"
        onClick={() => void handleClick()}
        disabled={disabled}
        className="inline-flex w-full items-center justify-center gap-3 rounded-xl border border-outline-variant bg-surface-container-lowest px-6 py-3.5 text-title-md font-semibold text-on-surface shadow-sm transition-colors hover:bg-surface-container disabled:opacity-60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
      >
        {submitting ? (
          <>
            <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />
            <span>Conectando con Google…</span>
          </>
        ) : (
          <>
            <GoogleGlyph />
            <span>Continuar con Google</span>
          </>
        )}
      </button>

      {error && (
        <p
          role="alert"
          className="flex items-center gap-2 rounded-lg border border-error/30 bg-error-container/20 px-3.5 py-2.5 text-body-md text-on-error-container"
        >
          <MaterialIcon name="error" className="text-[18px]" />
          {error}
        </p>
      )}
    </div>
  );
}
