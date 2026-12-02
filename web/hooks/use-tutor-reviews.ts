"use client";

/**
 * Hook de reseñas públicas de un tutor (perfil /tutores/[id]).
 *
 * Paginación incremental: `loadMore()` anexa la siguiente página.
 * Estados explícitos (idle | loading | error | success), sin toasts.
 */

import { useCallback, useEffect, useState } from "react";
import { fetchTutorReviews } from "@/lib/api";
import type { Review } from "@/lib/types/review";

const PAGE_SIZE = 5;

export type TutorReviewsState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | {
      status: "success";
      data: Review[];
      totalCount: number;
      hasMore: boolean;
      isLoadingMore: boolean;
      /** Error al cargar una página adicional (la lista ya cargada sigue visible). */
      loadError: string | null;
    };

export function useTutorReviews(tutorId: string | null) {
  const [state, setState] = useState<TutorReviewsState>(() =>
    tutorId ? { status: "loading" } : { status: "idle" },
  );

  useEffect(() => {
    if (!tutorId) return;

    let cancelled = false;

    (async () => {
      const result = await fetchTutorReviews(tutorId, 1, PAGE_SIZE);
      if (cancelled) return;

      if (!result.ok) {
        setState({ status: "error", error: result.error });
        return;
      }

      setState({
        status: "success",
        data: result.data.items,
        totalCount: result.data.totalCount,
        hasMore: result.data.items.length < result.data.totalCount,
        isLoadingMore: false,
        loadError: null,
      });
    })();

    return () => {
      cancelled = true;
    };
  }, [tutorId]);

  const loadMore = useCallback(async () => {
    if (!tutorId) return;
    if (state.status !== "success" || !state.hasMore || state.isLoadingMore) return;

    const currentPage = Math.floor(state.data.length / PAGE_SIZE) + 1;
    setState({ ...state, isLoadingMore: true, loadError: null });

    const result = await fetchTutorReviews(tutorId, currentPage, PAGE_SIZE);

    if (!result.ok) {
      setState({ ...state, isLoadingMore: false, loadError: result.error });
      return;
    }

    const merged = [...state.data, ...result.data.items];
    setState({
      status: "success",
      data: merged,
      totalCount: result.data.totalCount,
      hasMore: merged.length < result.data.totalCount,
      isLoadingMore: false,
      loadError: null,
    });
  }, [tutorId, state]);

  return { state, loadMore };
}
