"use client";

/**
 * Hook del contenido de la landing para componentes cliente (el header se usa
 * en todas las páginas, así que no puede depender de props del server).
 *
 * Estrategia: devuelve `LANDING_DEFAULTS` de inmediato —sin spinner ni
 * layout shift— y refina en segundo plano con `GET /api/landing`. La caché es a
 * nivel de módulo para que la primera página que monte el header haga una sola
 * petición y el resto la reutilice. Si el API falla, se queda con los defaults.
 */

import { useCallback, useEffect, useState } from "react";
import { fetchLandingContent } from "@/lib/api";
import { LANDING_DEFAULTS } from "@/lib/landing/defaults";
import type { LandingContent } from "@/lib/types/landing";

/** Caché compartida entre montajes del header/footer. */
let cached: LandingContent | null = null;
let inflight: Promise<LandingContent | null> | null = null;

function loadOnce(): Promise<LandingContent | null> {
  if (cached) return Promise.resolve(cached);
  if (inflight) return inflight;

  inflight = (async () => {
    const result = await fetchLandingContent();
    if (result.ok) cached = result.data;
    inflight = null;
    return cached;
  })();

  return inflight;
}

/**
 * Invalida la caché compartida. Lo llama el editor de contenido tras guardar:
 * sin esto, el header y el pie de las demás páginas seguirían mostrando el
 * menú anterior hasta recargar (GOTCHA-041).
 *
 * No dispara ninguna petición: el próximo montaje de `useLandingContent` vuelve
 * a pedir el documento.
 */
export function invalidateLandingContentCache(): void {
  cached = null;
  inflight = null;
}

export function useLandingContent(): {
  content: LandingContent;
  refresh: () => void;
} {
  const [content, setContent] = useState<LandingContent>(cached ?? LANDING_DEFAULTS);

  useEffect(() => {
    let cancelled = false;

    void loadOnce().then((loaded) => {
      if (!cancelled && loaded) setContent(loaded);
    });

    return () => {
      cancelled = true;
    };
  }, []);

  const refresh = useCallback(() => {
    invalidateLandingContentCache();
    void loadOnce().then((loaded) => {
      if (loaded) setContent(loaded);
    });
  }, []);

  return { content, refresh };
}
