"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { GoogleSignInButton } from "@/components/auth/google-sign-in-button";
import { useAuth } from "@/hooks/use-auth";
import { DEFAULT_LOGIN_REDIRECT, readInternalRedirect } from "@/lib/redirect";

export default function LoginPage() {
  const router = useRouter();
  const { login } = useAuth();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  // El acceso con contraseña queda como opción secundaria para cuentas que ya
  // la tienen; el camino principal (y el alta de cuentas nuevas) es Google.
  const [showPasswordForm, setShowPasswordForm] = useState(false);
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

  const set = (key: "email" | "password") => (e: React.ChangeEvent<HTMLInputElement>) => {
    if (key === "email") setEmail(e.target.value);
    else setPassword(e.target.value);
  };

  const validate = (): boolean => {
    const next: typeof errors = {};
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) next.email = "Ingresa un correo válido.";
    if (password.length < 8) next.password = "Mínimo 8 caracteres.";
    setErrors(next);
    return Object.keys(next).length === 0;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!validate()) return;

    setSubmitting(true);
    setServerError(null);
    const result = await login({ email, password });
    setSubmitting(false);

    if (!result.ok) {
      setServerError(result.error ?? "No se pudo iniciar sesión.");
      return;
    }
    router.push(redirect ?? DEFAULT_LOGIN_REDIRECT);
  };

  return (
    <main className="flex flex-1 items-center justify-center bg-surface px-6 py-16">
      <div className="w-full max-w-md rounded-2xl bg-surface-container-lowest p-8 shadow-sm">
        <div className="mb-6 flex flex-col items-center gap-3 text-center">
          <span
            aria-hidden
            className="grid h-12 w-12 place-items-center rounded-xl bg-gradient-to-br from-primary to-primary-container text-on-primary text-xl font-extrabold"
          >
            T
          </span>
          <h1 className="text-headline-sm font-bold tracking-tight text-on-surface">
            Inicia sesión en TutHoras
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

        <div className="mt-6 border-t border-outline-variant/60 pt-5">
          {!showPasswordForm ? (
            <button
              type="button"
              onClick={() => setShowPasswordForm(true)}
              className="mx-auto block text-body-md font-semibold text-primary hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
            >
              Usar correo y contraseña
            </button>
          ) : (
            <form className="flex flex-col gap-5" onSubmit={(e) => void handleSubmit(e)} noValidate>
              <div className="flex flex-col gap-1.5">
                <label
                  htmlFor="email"
                  className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant"
                >
                  Correo
                </label>
                <input
                  id="email"
                  type="email"
                  autoComplete="email"
                  placeholder="tu@correo.com"
                  value={email}
                  onChange={set("email")}
                  aria-invalid={!!errors.email}
                  className="w-full rounded-lg border border-outline-variant bg-surface-container-lowest px-3.5 py-2.5 text-sm text-on-surface placeholder:text-outline transition-colors focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 aria-invalid:border-error aria-invalid:ring-2 aria-invalid:ring-error/20"
                />
                {errors.email && (
                  <p role="alert" className="text-label-md text-error">
                    {errors.email}
                  </p>
                )}
              </div>

              <div className="flex flex-col gap-1.5">
                <label
                  htmlFor="password"
                  className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant"
                >
                  Contraseña
                </label>
                <input
                  id="password"
                  type="password"
                  autoComplete="current-password"
                  placeholder="••••••••"
                  value={password}
                  onChange={set("password")}
                  aria-invalid={!!errors.password}
                  className="w-full rounded-lg border border-outline-variant bg-surface-container-lowest px-3.5 py-2.5 text-sm text-on-surface placeholder:text-outline transition-colors focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 aria-invalid:border-error aria-invalid:ring-2 aria-invalid:ring-error/20"
                />
                {errors.password && (
                  <p role="alert" className="text-label-md text-error">
                    {errors.password}
                  </p>
                )}
              </div>

              {serverError && (
                <p
                  role="alert"
                  className="flex items-center gap-2 rounded-lg border border-error/30 bg-error-container/20 px-3.5 py-2.5 text-body-md text-on-error-container"
                >
                  <MaterialIcon name="error" className="text-[18px]" />
                  {serverError}
                </p>
              )}

              <button
                type="submit"
                disabled={submitting}
                className="inline-flex items-center justify-center gap-2 rounded-xl bg-primary px-6 py-3.5 text-title-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-60"
              >
                {submitting ? (
                  <>
                    <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />
                    <span>Iniciando sesión…</span>
                  </>
                ) : (
                  <>
                    <span>Iniciar Sesión</span>
                    <MaterialIcon name="arrow_forward" className="text-[18px]" />
                  </>
                )}
              </button>
              <p className="text-center text-label-md text-on-surface-variant">
                ¿Olvidaste tu contraseña? Entra con Google usando el mismo correo.
              </p>
            </form>
          )}
        </div>
      </div>
    </main>
  );
}
