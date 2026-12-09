import type { Metadata } from "next";
import type { ReactNode } from "react";

/**
 * Layout del add-on de Google Meet (`/meet/*`).
 *
 * Deliberadamente **sin chrome**: Meet inyecta estas rutas dentro de un iframe
 * estrecho (side panel) o a pantalla completa (main stage), así que header,
 * footer y navegación robarían espacio y no llevarían a ninguna parte.
 *
 * Hereda del layout raíz (`app/layout.tsx`) lo que sí hace falta: `AuthProvider`
 * (la sesión de Firebase se comparte con el resto del sitio) y `ToastProvider`.
 *
 * Se marca `noindex` aquí y también en `robots.ts`: el add-on no tiene contenido
 * útil fuera de una reunión y no debe aparecer en buscadores.
 */
export const metadata: Metadata = {
  title: "Pizarra · TutHoras",
  robots: { index: false, follow: false },
};

export default function MeetLayout({ children }: { children: ReactNode }) {
  return <div className="flex min-h-dvh flex-col bg-surface">{children}</div>;
}
