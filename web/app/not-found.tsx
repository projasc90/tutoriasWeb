import Link from "next/link";

/**
 * 404 del sitio. `not-found` no puede ser async ni usar hooks de sesión, así que
 * ofrece enlaces neutros (portada y directorio) en vez de un redirect por rol.
 */
export default function NotFound() {
  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-6 bg-background px-6 text-center">
      <span
        className="material-symbols-outlined text-6xl text-on-surface-variant"
        aria-hidden="true"
      >
        search_off
      </span>
      <div className="flex flex-col gap-2">
        <h1 className="text-headline-md font-bold text-on-surface">
          No encontramos esta página
        </h1>
        <p className="max-w-md text-body-md text-on-surface-variant">
          El enlace puede haber cambiado o el contenido ya no está disponible.
        </p>
      </div>
      <div className="flex flex-wrap items-center justify-center gap-3">
        <Link
          href="/"
          className="rounded-full bg-primary px-6 py-3 text-label-md font-semibold text-on-primary transition-opacity hover:opacity-90"
        >
          Volver al inicio
        </Link>
        <Link
          href="/tutores"
          className="rounded-full border border-outline-variant px-6 py-3 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container"
        >
          Ver tutores
        </Link>
      </div>
    </main>
  );
}
