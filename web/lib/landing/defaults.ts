/**
 * Acceso al contenido de la landing.
 *
 * `LANDING_DEFAULTS` sale del JSON canónico que también alimenta el seed del
 * backend (`landing-defaults.json` → `LandingContentDefaults.SeedJson`). Se usa
 * como fallback: el build y la portada nunca dependen de que el API esté
 * disponible, y si la BD está vacía se renderiza exactamente lo mismo.
 */

import raw from "./landing-defaults.json";
import type { LandingContent } from "@/lib/types/landing";

/** Contenido vigente congelado en build (mismo documento que el seed del API). */
export const LANDING_DEFAULTS: LandingContent = {
  ...(raw as Omit<LandingContent, "updatedAt">),
  updatedAt: "",
};

/** Copia profunda de los defaults (para inicializar el editor sin mutar el módulo). */
export function cloneLandingDefaults(): LandingContent {
  return JSON.parse(JSON.stringify(LANDING_DEFAULTS)) as LandingContent;
}
