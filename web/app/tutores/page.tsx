import type { Metadata } from "next";
import { TutoresDirectory } from "@/components/tutores/tutores-directory";

/**
 * Directorio público de tutores.
 *
 * El contenido es interactivo (filtros, orden, paginación) y vive en un
 * componente cliente, pero la página es un server component para poder emitir
 * metadata: un `"use client"` en `page.tsx` lo impide y el directorio heredaba
 * el título genérico del layout raíz.
 */
export const metadata: Metadata = {
  title: "Directorio de tutores certificados",
  description:
    "Explora tutores verificados de las principales instituciones de Costa Rica, filtra por materia, nivel, valoración y precio, y reserva tu primera sesión.",
  alternates: { canonical: "/tutores" },
  openGraph: {
    title: "Directorio de tutores certificados · TutHoras",
    description:
      "Filtra por institución, nivel, valoración y precio. Tutores verificados con disponibilidad inmediata.",
    url: "/tutores",
  },
};

export default function TutoresPage() {
  return <TutoresDirectory />;
}
