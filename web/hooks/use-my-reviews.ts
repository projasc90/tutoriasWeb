"use client";

/**
 * Hook de reseñas escritas por el estudiante autenticado.
 *
 * Se usa en /estudiante/reservas para saber qué reservas ya fueron calificadas
 * (y poder ofrecer "Editar reseña" dentro de la ventana de 24 h).
 */

import { useCallback, useEffect, useState } from "react";
import { fetchMyReviews } from "@/lib/api";
import type { MyReview } from "@/lib/types/review";

export type MyReviewsState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success"; data: MyReview[] };

export function useMyReviews(token: string | null) {
  const [state, setState] = useState<MyReviewsState>(() =>
    token ? { status: "loading" } : { status: "idle" },
  );
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    if (!token) return;

    const controller = new AbortController();
    let cancelled = false;

    (async () => {
      const result = await fetchMyReviews(token);
      if (cancelled || controller.signal.aborted) return;

      if (result.ok) {
        setState({ status: "success", data: result.data });
      } else {
        setState({ status: "error", error: result.error });
      }
    })();

    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [token, reloadKey]);

  const reload = useCallback(() => setReloadKey((k) => k + 1), []);

  /** Mapa reservationId → reseña, para resolver la card de cada reserva. */
  const byReservation = state.status === "success"
    ? new Map(state.data.map((r) => [r.reservationId, r]))
    : new Map<string, MyReview>();

  return { state, reload, byReservation };
}
