"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { GoogleSignInButton } from "@/components/auth/google-sign-in-button";
import { BrandLogo } from "@/components/landing/brand-logo";
import { MaterialIcon } from "@/components/material-icon";
import { useLandingContent } from "@/hooks/use-landing-content";
import { DEFAULT_LOGIN_REDIRECT, readInternalRedirect } from "@/lib/redirect";

/**
 * Alta de cuenta: con Google como único proveedor, la cuenta se crea en el
 * primer inicio de sesión (el backend la da de alta como Estudiante). Esta
 * página existe para no romper enlaces/reservas que apuntan a /registro.
 *
 * La marca llega de `chrome.nav` (`landing_settings`), igual que el header, para
 * que el cambio de nombre/monograma en `/admin/landing` se refleje aquí.
 */
export default function RegistroPage() {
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
            Crea tu cuenta de estudiante
          </h1>
          <p className="text-body-md text-on-surface-variant">
            Reserva tutorías verificadas y paga con SINPE Móvil. Solo necesitas tu cuenta de Google.
          </p>
          {redirect && (
            <p
              role="status"
              className="flex items-center justify-center gap-2 rounded-lg bg-primary-container/40 px-3 py-2 text-label-md text-on-primary-container"
            >
              <MaterialIcon name="lock_open" className="text-[18px]" aria-hidden />
              Crea tu cuenta para continuar con tu reserva
            </p>
          )}
        </div>

        <GoogleSignInButton redirect={redirect ?? DEFAULT_LOGIN_REDIRECT} />

        <p className="mt-3 text-center text-label-md text-on-surface-variant">
          Usaremos el nombre y el correo de tu cuenta de Google. No creamos contraseñas.
        </p>

        <p className="mt-6 border-t border-outline-variant/60 pt-5 text-center text-body-md text-on-surface-variant">
          ¿Ya tienes cuenta?{" "}
          <Link href="/login" className="text-primary font-semibold hover:underline">
            Inicia sesión
          </Link>
        </p>
      </div>
    </main>
  );
}
