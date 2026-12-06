"use client";

import { useEffect } from "react";

/**
 * Frontera de error del App Router.
 *
 * Sin este archivo, cualquier excepción de render deja una pantalla en blanco
 * sin explicación. Se registra el `digest` (id que Next asigna al error) para
 * poder correlacionarlo con el log del servidor.
 */
export default function Error({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    console.error("[web] Error de render:", {
      message: error.message,
      digest: error.digest,
    });
  }, [error]);

  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-6 bg-background px-6 text-center">
      <span
        className="material-symbols-outlined text-6xl text-error"
        aria-hidden="true"
      >
        error
      </span>
      <div className="flex flex-col gap-2">
        <h1 className="text-headline-md font-bold text-on-surface">
          Algo salió mal
        </h1>
        <p className="max-w-md text-body-md text-on-surface-variant">
          Ocurrió un error inesperado al cargar esta página. Puedes intentarlo
          de nuevo; si persiste, comparte el código de referencia.
        </p>
        {error.digest ? (
          <p className="font-mono text-label-sm text-on-surface-variant">
            Referencia: {error.digest}
          </p>
        ) : null}
      </div>
      <button
        type="button"
        onClick={reset}
        className="rounded-full bg-primary px-6 py-3 text-label-md font-semibold text-on-primary transition-opacity hover:opacity-90"
      >
        Reintentar
      </button>
    </main>
  );
}
