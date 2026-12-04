"use client";

/**
 * Hook de datos de liquidaciones (panel Admin): sesiones pendientes e historial
 * de giros. Mismo patrón que `use-admin-users` (estados explícitos + reload).
 */

import { useCallback, useEffect, useState } from "react";
import { fetchPayoutHistory, fetchPendingPayouts } from "@/lib/api";
import type { PendingTutorPayout, TutorPayoutBatch } from "@/lib/api";

export type PayoutsState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success" };

export function usePayouts(token: string) {
  const [pending, setPending] = useState<PendingTutorPayout[]>([]);
  const [history, setHistory] = useState<TutorPayoutBatch[]>([]);
  const [state, setState] = useState<PayoutsState>({ status: "idle" });
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let cancelled = false;

    (async () => {
      if (!token) {
        if (!cancelled) setState({ status: "idle" });
        return;
      }

      setState((prev) => (prev.status === "success" ? prev : { status: "loading" }));

      const [pendingResult, historyResult] = await Promise.all([
        fetchPendingPayouts(token),
        fetchPayoutHistory(token),
      ]);
      if (cancelled) return;

      if (!pendingResult.ok) {
        setState({ status: "error", error: pendingResult.error });
        return;
      }
      if (!historyResult.ok) {
        setState({ status: "error", error: historyResult.error });
        return;
      }

      setPending(pendingResult.data);
      setHistory(historyResult.data);
      setState({ status: "success" });
    })();

    return () => {
      cancelled = true;
    };
  }, [token, reloadKey]);

  const reload = useCallback(() => setReloadKey((k) => k + 1), []);

  return { pending, history, state, reload };
}
