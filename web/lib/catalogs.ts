/**
 * Catálogos de plataforma (`GET /api/catalogs`).
 *
 * Fuente única de las listas de apoyo de la UI: instituciones, niveles,
 * disponibilidades, filtros de valoración, zonas horarias, materias sugeridas y
 * límites de negocio. Antes vivían hardcodeadas en `web/lib/data/*.ts`; ahora
 * las define el backend (tabla `platform_catalogs`, ADR-023) para que el portal
 * web y la app Flutter muestren exactamente lo mismo.
 *
 * El servidor siempre responde (cae a sus defaults si la fila no existe), así
 * que el `fallback` de este módulo solo cubre el caso de API caída.
 */

import { AVAILABILITIES, LEVELS, RATINGS } from "@/lib/data/tutors";
import { INSTITUTIONS } from "@/lib/data/institutions";

export type CatalogInstitution = {
  value: string;
  /** `Universidad` | `Colegio`. */
  group: string;
};

export type PlatformCatalogs = {
  institutions: CatalogInstitution[];
  institutionGroups: string[];
  levels: string[];
  availabilities: string[];
  ratingFilters: string[];
  timeZones: string[];
  suggestedSubjects: string[];
  priceMinCrc: number;
  priceMaxCrc: number;
  priceStepCrc: number;
  maxBlockSessions: number;
  crcPerUsd: number;
  updatedAt: string;
};

/**
 * Espejo de los defaults del backend (`CatalogsJson.Defaults`). Solo se usa si
 * la petición falla: mantiene el directorio operativo sin conexión.
 */
export const CATALOGS_FALLBACK: PlatformCatalogs = {
  institutions: INSTITUTIONS.map((i) => ({ value: i.value, group: i.group })),
  institutionGroups: ["Universidad", "Colegio"],
  levels: LEVELS,
  availabilities: AVAILABILITIES,
  ratingFilters: RATINGS,
  timeZones: [
    "America/Costa_Rica",
    "America/Mexico_City",
    "America/Bogota",
    "America/Lima",
    "America/Guatemala",
    "America/New_York",
    "America/Chicago",
    "America/Los_Angeles",
    "Europe/Madrid",
    "UTC",
  ],
  suggestedSubjects: [
    "Matemáticas",
    "Física",
    "Química",
    "Biología",
    "Español",
    "Inglés",
    "Estudios Sociales",
    "Cálculo",
    "Programación",
    "Estadística",
  ],
  priceMinCrc: 7000,
  priceMaxCrc: 25000,
  priceStepCrc: 1000,
  maxBlockSessions: 4,
  crcPerUsd: 520,
  updatedAt: "2026-01-01T00:00:00Z",
};

/** Normaliza una respuesta parcial del API sobre el fallback local. */
export function normalizeCatalogs(value: Partial<PlatformCatalogs>): PlatformCatalogs {
  const pick = <T>(candidate: T[] | undefined, fallback: T[]): T[] =>
    Array.isArray(candidate) && candidate.length > 0 ? candidate : fallback;

  const num = (candidate: number | undefined, fallback: number): number =>
    typeof candidate === "number" && Number.isFinite(candidate) ? candidate : fallback;

  return {
    institutions: pick(value.institutions, CATALOGS_FALLBACK.institutions),
    institutionGroups: pick(
      value.institutionGroups,
      CATALOGS_FALLBACK.institutionGroups,
    ),
    levels: pick(value.levels, CATALOGS_FALLBACK.levels),
    availabilities: pick(value.availabilities, CATALOGS_FALLBACK.availabilities),
    ratingFilters: pick(value.ratingFilters, CATALOGS_FALLBACK.ratingFilters),
    timeZones: pick(value.timeZones, CATALOGS_FALLBACK.timeZones),
    suggestedSubjects: pick(
      value.suggestedSubjects,
      CATALOGS_FALLBACK.suggestedSubjects,
    ),
    priceMinCrc: num(value.priceMinCrc, CATALOGS_FALLBACK.priceMinCrc),
    priceMaxCrc: num(value.priceMaxCrc, CATALOGS_FALLBACK.priceMaxCrc),
    priceStepCrc: num(value.priceStepCrc, CATALOGS_FALLBACK.priceStepCrc),
    maxBlockSessions: num(
      value.maxBlockSessions,
      CATALOGS_FALLBACK.maxBlockSessions,
    ),
    crcPerUsd: num(value.crcPerUsd, CATALOGS_FALLBACK.crcPerUsd),
    updatedAt: value.updatedAt ?? CATALOGS_FALLBACK.updatedAt,
  };
}
