import type { ReservationStatus } from "@/lib/api";

/**
 * Regla temporal para "entrar" a una sesión reservada.
 *
 * Espejo de la ventana que se comunica en la UI; el servidor NO la valida
 * (el enlace de Meet es el mismo antes y después, y quien tiene la reserva ya
 * lo conoce). Aquí solo se decide si el botón está activo para evitar que el
 * estudiante entre a una sala vacía media hora antes.
 */

/** Se puede entrar desde este margen antes del inicio. */
export const JOIN_OPEN_MINUTES_BEFORE = 15;

/** ...y hasta este margen después del fin (cortesía para retrasos). */
export const JOIN_CLOSE_MINUTES_AFTER = 30;

export type JoinWindowState = "open" | "too-early" | "closed" | "unavailable";

/**
 * Estado de la ventana de entrada de una reserva.
 *
 * - `unavailable`: la reserva no está confirmada o no hay enlace.
 * - `too-early`: faltan más de `JOIN_OPEN_MINUTES_BEFORE` minutos.
 * - `open`: entre el margen previo y el posterior.
 * - `closed`: la sesión terminó hace más de `JOIN_CLOSE_MINUTES_AFTER`.
 */
export function joinWindow(
  status: ReservationStatus,
  meetLink: string | null,
  startAtIso: string,
  endAtIso: string,
  now: Date = new Date(),
): JoinWindowState {
  if (status !== "Confirmed" || !meetLink) return "unavailable";

  const startAt = new Date(startAtIso).getTime();
  const endAt = new Date(endAtIso).getTime();
  if (Number.isNaN(startAt) || Number.isNaN(endAt)) return "unavailable";

  const opensAt = startAt - JOIN_OPEN_MINUTES_BEFORE * 60_000;
  const closesAt = endAt + JOIN_CLOSE_MINUTES_AFTER * 60_000;
  const current = now.getTime();

  if (current < opensAt) return "too-early";
  if (current > closesAt) return "closed";
  return "open";
}

/** Texto de apoyo bajo el botón, según el estado de la ventana. */
export function joinWindowHint(state: JoinWindowState): string {
  switch (state) {
    case "open":
      return "La sala está abierta. Pulsa para unirte.";
    case "too-early":
      return `El botón se habilita ${JOIN_OPEN_MINUTES_BEFORE} min antes de la sesión.`;
    case "closed":
      return "La sesión ya terminó.";
    default:
      return "El enlace se genera al confirmar el pago.";
  }
}
