"use client";

/**
 * Hook de los catálogos de plataforma (GET anónimo /api/catalogs).
 *
 * Mientras carga devuelve el fallback local para que los filtros nunca queden
 * vacíos; si la API falla, se queda con el fallback (mismo comportamiento que
 * la app Flutter).
 */

import { useCallback, useEffect, useState } from "react";
import {
  CATALOGS_FALLBACK,
  normalizeCatalogs,
  type PlatformCatalogs,
} from "@/lib/catalogs";

/** Mismo origen que el resto del cliente (`web/lib/api.ts`). */
const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5037";

export type CatalogsState = {
  status: "loading" | "error" | "success";
  data: PlatformCatalogs;
};

export function useCatalogs() {
  const [state, setState] = useState<CatalogsState>({
    status: "loading",
    data: CATALOGS_FALLBACK,
  });

  useEffect(() => {
    // IIFE async inline: llamar a un callback con setState dentro del efecto
    // dispara `react-hooks/set-state-in-effect` (GOTCHA-008).
    const controller = new AbortController();

    void (async () => {
      try {
        const res = await fetch(`${BASE_URL}/api/catalogs`, {
          signal: controller.signal,
        });
        if (!res.ok) {
          setState({ status: "error", data: CATALOGS_FALLBACK });
          return;
        }
        const json = (await res.json()) as Partial<PlatformCatalogs>;
        setState({ status: "success", data: normalizeCatalogs(json) });
      } catch (error) {
        if (error instanceof DOMException && error.name === "AbortError") return;
        setState({ status: "error", data: CATALOGS_FALLBACK });
      }
    })();

    return () => controller.abort();
  }, []);

  const reload = useCallback(() => {
    setState((prev) => ({ ...prev, status: "loading" }));
  }, []);

  return { state, reload };
}
