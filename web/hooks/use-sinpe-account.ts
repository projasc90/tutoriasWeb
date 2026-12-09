"use client";

/**
 * Hook de la cuenta SINPE de plataforma (GET público /api/sinpe-account).
 * La consumen el checkout (número, titular y motivo reales) y el panel Admin
 * para editarla. La edición vive en `updateSinpeAccount` (lib/api.ts).
 */

import { useCallback, useEffect, useState } from "react";
import { fetchSinpeAccount, type SinpeAccount } from "@/lib/api";

export type SinpeAccountState =
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success"; data: SinpeAccount };

export function useSinpeAccount() {
  const [state, setState] = useState<SinpeAccountState>({ status: "loading" });

  useEffect(() => {
    let cancelled = false;

    (async () => {
      const result = await fetchSinpeAccount();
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
  }, []);

  const reload = useCallback(async () => {
    const result = await fetchSinpeAccount();
    setState(
      result.ok
        ? { status: "success", data: result.data }
        : { status: "error", error: result.error },
    );
  }, []);

  return { state, reload };
}
