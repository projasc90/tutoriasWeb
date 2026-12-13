"use client";

/**
 * Hook del informe de ingresos de la plataforma (solo Admin).
 *
 * Sigue el patrón del resto de hooks de datos: unión discriminada
 * `loading | error | success`, recarga por contador (GOTCHA-008: la carga vive
 * en una IIFE async y se llama a `setState` dentro del effect).
 *
 * El rango es controlado por la página: cambiar fechas o paginar vuelve a pedir
 * el informe y el backend devuelve totales, serie mensual y movimientos juntos.
 */

import { useCallback, useEffect, useState } from "react";
import { fetchPlatformRevenue, type PlatformRevenue } from "@/lib/api";

export type PlatformRevenueState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success"; data: PlatformRevenue };

export type PlatformRevenueParams = {
  /** `yyyy-MM-dd` (vacío = el backend usa el rango por defecto). */
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
};

export function usePlatformRevenue(token: string | null, params: PlatformRevenueParams) {
  const { from, to, page, pageSize } = params;
  const [state, setState] = useState<PlatformRevenueState>(() =>
    token ? { status: "loading" } : { status: "idle" }
  );
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    if (!token) return;

    let cancelled = false;

    (async () => {
      setState({ status: "loading" });
      const result = await fetchPlatformRevenue(token, { from, to, page, pageSize });
      if (cancelled) return;

      setState(
        result.ok
          ? { status: "success", data: result.data }
          : { status: "error", error: result.error },
      );
    })();

    return () => {
      cancelled = true;
    };
  }, [token, from, to, page, pageSize, reloadKey]);

  const reload = useCallback(() => setReloadKey((k) => k + 1), []);

  return { state, reload };
}
