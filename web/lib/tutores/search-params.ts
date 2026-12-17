/**
 * Codec entre la URL del directorio (`/tutores?query=…&availability=…`) y el
 * `FilterState` que usa la UI.
 *
 * Existe porque hay dos caminos que producen filtros:
 *   1. la búsqueda del hero de la portada (redirige a `/tutores`), y
 *   2. el propio directorio (sidebar + buscador).
 * Sin un único codec, la portada mandaba parámetros que `/tutores` ignoraba y
 * cada control inventaba su propio vocabulario.
 *
 * Vocabulario: el mismo que acepta `GET /api/tutors` (`query`, `institution`,
 * `availability`, `minRating`, `priceMin`, `priceMax`).
 */

import { ALL_INSTITUTIONS, AVAILABILITIES, DEFAULT_FILTERS, MIN_PRICE_CRC } from "@/lib/data/tutors";
import type { FilterState } from "@/lib/types/tutor";

/**
 * Valores que el CMS del hero usa y que no coinciden con el vocabulario del
 * directorio. «Hoy mismo» es el copy del hero; el backend solo entiende «Hoy».
 */
const AVAILABILITY_ALIASES: Record<string, string> = {
  "hoy mismo": "Hoy",
  hoy: "Hoy",
  "esta semana": "Esta semana",
  "fines de semana": "Fines de semana",
};

/** Normaliza la disponibilidad al valor exacto que acepta `AvailabilityWindow`. */
export function normalizeAvailability(raw: string | null | undefined): string {
  if (!raw) return DEFAULT_FILTERS.availability;
  const normalized = AVAILABILITY_ALIASES[raw.trim().toLowerCase()];
  if (!normalized) return DEFAULT_FILTERS.availability;
  // Se compara con el catálogo para que un cambio en `AVAILABILITIES` no deje
  // pasar un valor que el backend rechazaría con 400.
  return AVAILABILITIES.includes(normalized) ? normalized : DEFAULT_FILTERS.availability;
}

/** Lee los parámetros del navegador y devuelve un `FilterState` válido. */
export function parseFilters(params: URLSearchParams): FilterState {
  const minRating = params.get("minRating");
  const priceMin = Number(params.get("priceMin"));
  const priceMax = Number(params.get("priceMax"));

  return {
    query: params.get("query")?.trim() ?? "",
    institution: params.get("institution")?.trim() || ALL_INSTITUTIONS,
    availability: normalizeAvailability(params.get("availability")),
    // Solo se aceptan las opciones que ofrece la UI; el resto cae al default.
    minRating: minRating && /^\d(\.\d)?$/.test(minRating) ? `${minRating}+` : DEFAULT_FILTERS.minRating,
    // El piso de precio es ₡7.000: un valor menor cae al default (no se admite ₡0).
    priceMin: Number.isFinite(priceMin) && priceMin >= MIN_PRICE_CRC ? priceMin : DEFAULT_FILTERS.priceMin,
    priceMax: Number.isFinite(priceMax) && priceMax > 0 && priceMax <= DEFAULT_FILTERS.priceMax
      ? priceMax
      : DEFAULT_FILTERS.priceMax,
  };
}

/**
 * Serializa el estado a query string, omitiendo los valores por defecto para que
 * la URL quede corta (`/tutores?query=Física` en lugar de seis parámetros).
 */
export function filtersToQueryString(filters: FilterState): string {
  const params = new URLSearchParams();
  if (filters.query.trim()) params.set("query", filters.query.trim());
  if (filters.institution !== ALL_INSTITUTIONS) params.set("institution", filters.institution);
  if (filters.availability !== DEFAULT_FILTERS.availability) {
    params.set("availability", filters.availability);
  }
  if (filters.minRating !== DEFAULT_FILTERS.minRating) {
    params.set("minRating", filters.minRating.replace("+", ""));
  }
  if (filters.priceMin > DEFAULT_FILTERS.priceMin) params.set("priceMin", String(filters.priceMin));
  if (filters.priceMax < DEFAULT_FILTERS.priceMax) params.set("priceMax", String(filters.priceMax));

  const qs = params.toString();
  return qs ? `?${qs}` : "";
}
