"use client";

import { useEffect, useState } from "react";
import { GoogleSignInButton } from "@/components/auth/google-sign-in-button";
import { BrandLogo } from "@/components/landing/brand-logo";
import { MaterialIcon } from "@/components/material-icon";
import { useLandingContent } from "@/hooks/use-landing-content";
import { DEFAULT_LOGIN_REDIRECT, readInternalRedirect } from "@/lib/redirect";

/**
 * Inicio de sesión. Google es el único proveedor: la cuenta se crea en el
 * primer acceso, así que no hay formulario de correo y contraseña que mantener
 * (el endpoint `POST /api/auth/login` sigue existiendo para clientes que aún lo
 * usan, p. ej. sesiones legacy creadas con contraseña).
 *
 * La marca viene de `chrome.nav` (`landing_settings`), igual que el header: un
 * cambio en `/admin/landing` se refleja aquí sin tocar código.
 */
export default function LoginPage() {
  const { content } = useLandingContent();
  const brand = content.chrome.nav;
  // Redirect se lee tras el mount (client-only) para no exigir Suspense en prerender.
  const [redirect, setRedirect] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    void (async () => {
      await Promise.resolve();
      if (!cancelled) setRedirect(readInternalRedirect(window.location.search));
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <main className="flex flex-1 items-center justify-center bg-surface px-6 py-16">
      <div className="w-full max-w-md rounded-2xl bg-surface-container-lowest p-8 shadow-sm">
        <div className="mb-6 flex flex-col items-center gap-3 text-center">
          <BrandLogo
            brandLetter={brand.brandLetter}
            brandName={brand.brandName}
            size="lg"
            stacked
          />
          <h1 className="text-headline-sm font-bold tracking-tight text-on-surface">
            Inicia sesión
          </h1>
          <p className="text-body-md text-on-surface-variant">
            Accede a tus tutorías, reservas y progresos con tu cuenta de Google.
          </p>
          {redirect && (
            <p
              role="status"
              className="flex items-center justify-center gap-2 rounded-lg bg-primary-container/40 px-3 py-2 text-label-md text-on-primary-container"
            >
              <MaterialIcon name="lock_open" className="text-[18px]" aria-hidden />
              Inicia sesión para continuar con tu reserva
            </p>
          )}
        </div>

        <GoogleSignInButton redirect={redirect ?? DEFAULT_LOGIN_REDIRECT} />

        <p className="mt-3 text-center text-label-md text-on-surface-variant">
          Si es tu primera vez, tu cuenta se crea automáticamente.
        </p>
      </div>
    </main>
  );
}
