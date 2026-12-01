/**
 * Constantes de filtro del directorio de tutores.
 *
 * Los datos de tutores ya NO viven aquí: el directorio consume la API real
 * (GET /api/tutors vía web/hooks/use-tutors.ts). Este módulo conserva solo
 * las opciones de la UI de filtros.
 */

import { INSTITUTIONS } from "@/lib/data/institutions";
import type { FilterState } from "@/lib/types/tutor";

/** Opción "sin filtro" del directorio; el resto sale de la fuente única. */
export const ALL_INSTITUTIONS = "Todas";

export const INSTITUTION_OPTIONS = [
  ALL_INSTITUTIONS,
  ...INSTITUTIONS.map((i) => i.value),
];

export const LEVELS = [
  "Todos",
  "Colegio (Secundaria)",
  "Bachillerato Internacional",
  "Examen de Admisión",
  "Grado",
  "Posgrado",
];
export const AVAILABILITIES = ["Cualquiera", "Hoy", "Esta semana", "Fines de semana"];
export const RATINGS = ["Cualquiera", "4.5+", "4.0+", "3.5+"];

export const DEFAULT_FILTERS: FilterState = {
  query: "",
  institution: ALL_INSTITUTIONS,
  level: "Todos",
  availability: "Cualquiera",
  minRating: "Cualquiera",
  priceMin: 0,
  priceMax: 25000,
};
