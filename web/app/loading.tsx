/**
 * Estado de carga por defecto de las rutas del App Router.
 *
 * Es un skeleton neutro (sin layout de página) porque cada segmento tiene su
 * propia estructura; evita el salto visual de una pantalla en blanco mientras
 * el server component resuelve datos.
 */
export default function Loading() {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 bg-background">
      <div
        className="h-10 w-10 animate-spin rounded-full border-4 border-surface-container border-t-primary"
        role="status"
        aria-label="Cargando"
      />
      <p className="text-body-md text-on-surface-variant">Cargando…</p>
    </div>
  );
}
