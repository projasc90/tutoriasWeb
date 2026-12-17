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

/**
 * Completa un documento venido del API con los campos que se añadieron después
 * de su último guardado (`postular`, las páginas legales, la ayuda y los
 * interruptores del recuadro del hero). Sin esto, un documento antiguo en BD
 * llegaría con `undefined` al editor y al render público. La normalización
 * definitiva la hace el backend; esto evita además parpadeos mientras se
 * despliega.
 */
export function normalizeLandingContent(content: LandingContent): LandingContent {
  const showcase = content.hero?.showcase;

  return {
    ...LANDING_DEFAULTS,
    ...content,
    postular: content.postular ?? LANDING_DEFAULTS.postular,
    legal: content.legal ?? LANDING_DEFAULTS.legal,
    help: content.help ?? LANDING_DEFAULTS.help,
    hero: content.hero
      ? {
          ...content.hero,
          showcase: showcase
            ? {
                ...showcase,
                imagePath: showcase.imagePath ?? null,
                showLiveLabel: showcase.showLiveLabel ?? true,
                showSessionCard: showcase.showSessionCard ?? true,
                showRating: showcase.showRating ?? true,
              }
            : content.hero.showcase,
        }
      : LANDING_DEFAULTS.hero,
  };
}
