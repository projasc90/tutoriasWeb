import type { ReservationStatus } from "@/lib/api";

/**
 * Regla temporal de calificación de una sesión.
 *
 * Espejo de `ReviewService.CanReview` del backend. Aquí solo se usa para decidir
 * si el botón "Calificar" se muestra; el servidor es la autoridad final.
 *
 * Ventana: la reserva está `Completed` O ya pasó `Slot.EndAt + 1 h`.
 */
export const REVIEW_WINDOW_HOURS = 1;

/** Ventana de edición de una reseña ya publicada. */
export const REVIEW_EDIT_WINDOW_HOURS = 24;

export const REVIEW_MAX_COMMENT_LENGTH = 1000;
export const REVIEW_MIN_COMMENT_LENGTH = 10;

export function canReview(
  status: ReservationStatus,
  slotEndAtIso: string,
  now: Date = new Date(),
): boolean {
  if (status === "Completed") return true;
  if (status !== "Confirmed") return false;

  const endAt = new Date(slotEndAtIso).getTime();
  if (Number.isNaN(endAt)) return false;

  return now.getTime() >= endAt + REVIEW_WINDOW_HOURS * 3_600_000;
}

/** ¿Sigue abierta la ventana de edición de una reseña creada en `createdAtIso`? */
export function canEditReview(createdAtIso: string, now: Date = new Date()): boolean {
  const createdAt = new Date(createdAtIso).getTime();
  if (Number.isNaN(createdAt)) return false;

  return now.getTime() <= createdAt + REVIEW_EDIT_WINDOW_HOURS * 3_600_000;
}
