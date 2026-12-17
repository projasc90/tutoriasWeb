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

/** Piso de la tarifa por hora del tutor (CRC); espejo de `CatalogsJson.PriceMinFloorCrc`. */
export const MIN_PRICE_CRC = 7000;

export const DEFAULT_FILTERS: FilterState = {
  query: "",
  institution: ALL_INSTITUTIONS,
  availability: "Cualquiera",
  minRating: "Cualquiera",
  priceMin: MIN_PRICE_CRC,
  priceMax: 25000,
};
