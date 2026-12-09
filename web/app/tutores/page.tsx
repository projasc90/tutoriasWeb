import type { Metadata } from "next";
import { TutoresDirectory } from "@/components/tutores/tutores-directory";
import { parseFilters } from "@/lib/tutores/search-params";
import type { FilterState } from "@/lib/types/tutor";

/**
 * Directorio público de tutores.
 *
 * El contenido es interactivo (filtros, orden, paginación) y vive en un
 * componente cliente, pero la página es un server component para poder emitir
 * metadata: un `"use client"` en `page.tsx` lo impide y el directorio heredaba
 * el título genérico del layout raíz.
 *
 * Los filtros llegan como `searchParams` (Next 16: Promise) para que la búsqueda
 * del hero de la portada aterrice con los criterios ya aplicados. Parsearlos
 * aquí evita `useSearchParams()` en el cliente y su límite de Suspense.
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

export default async function TutoresPage({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const raw = await searchParams;
  // `URLSearchParams` acepta solo strings: se toma el primer valor de cada clave.
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(raw)) {
    const first = Array.isArray(value) ? value[0] : value;
    if (first) params.set(key, first);
  }

  const initialFilters: FilterState = parseFilters(params);

  return <TutoresDirectory initialFilters={initialFilters} />;
}
