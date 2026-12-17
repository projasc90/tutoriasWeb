/**
 * Acceso al contenido de la landing desde el servidor (Next.js App Router).
 *
 * La portada es un server component: pide el documento a `GET /api/landing` con
 * una ventana de revalidación corta (60 s) para que los cambios del Admin se
 * reflejen sin redeploy, y cae a `LANDING_DEFAULTS` si el API no responde (build
 * o caída del backend nunca rompen la portada).
 */

import { LANDING_DEFAULTS, normalizeLandingContent } from "@/lib/landing/defaults";
import { API_URL } from "@/lib/env";
import type { LandingContent } from "@/lib/types/landing";
import type { PlatformRatingStats } from "@/lib/types/review";

/** Segundos de caché de la portada; el Admin ve sus cambios tras esta ventana. */
export const LANDING_REVALIDATE_SECONDS = 60;

/**
 * Contenido vigente para renderizar la landing. Nunca lanza: ante cualquier
 * fallo devuelve el documento por defecto.
 */
export async function getLandingContent(): Promise<LandingContent> {
  try {
    const res = await fetch(`${API_URL}/api/landing`, {
      next: { revalidate: LANDING_REVALIDATE_SECONDS },
    });
    if (!res.ok) return LANDING_DEFAULTS;

    const content = (await res.json()) as LandingContent;
    return isLandingContent(content) ? normalizeLandingContent(content) : LANDING_DEFAULTS;
  } catch {
    return LANDING_DEFAULTS;
  }
}

/**
 * Calificación real de la plataforma para el badge del hero.
 *
 * Misma ventana de revalidación que el contenido de la landing. Ante cualquier
 * fallo devuelve `null`: el hero oculta el badge en vez de mostrar un dato
 * inventado o desactualizado de un fichero.
 */
export async function getPlatformRating(): Promise<PlatformRatingStats | null> {
  try {
    const res = await fetch(`${API_URL}/api/landing/rating`, {
      next: { revalidate: LANDING_REVALIDATE_SECONDS },
    });
    if (!res.ok) return null;

    const data = (await res.json()) as Partial<PlatformRatingStats>;
    if (typeof data.average !== "number" || typeof data.count !== "number") return null;

    return { average: data.average, count: data.count };
  } catch {
    return null;
  }
}

/**
 * Sonda mínima de forma: distingue un documento válido de una respuesta de
 * error en HTML o un objeto vacío. No valida contenido (de eso se encarga el
 * backend); solo evita renderizar una portada a medias.
 */
function isLandingContent(value: unknown): value is LandingContent {
  if (typeof value !== "object" || value === null) return false;
  const candidate = value as Partial<LandingContent>;
  return (
    Array.isArray(candidate.sections) &&
    candidate.sections.length > 0 &&
    typeof candidate.hero?.titleLead === "string" &&
    typeof candidate.chrome?.nav?.brandName === "string"
  );
}
