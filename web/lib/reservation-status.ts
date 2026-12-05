import type { ReservationStatus } from "@/lib/api";

/**
 * Etiquetas y tonos del estado de una reserva.
 *
 * Única fuente de verdad para los badges de `/estudiante/reservas` y
 * `/tutor/sesiones`: antes el tutor usaba un ternario inline en el que todos
 * los estados caían en el mismo gris y `Rejected` no estaba contemplado.
 *
 * Los tonos son pares `bg-*`/`text-*` del tema MD3 de `app/globals.css`.
 */
export const RESERVATION_STATUS_LABEL: Record<ReservationStatus, string> = {
  PendingPayment: "Esperando pago",
  Confirmed: "Confirmada",
  Rejected: "Rechazada",
  Expired: "Expirada",
  Cancelled: "Cancelada",
  Completed: "Completada",
};

export const RESERVATION_STATUS_TONE: Record<ReservationStatus, string> = {
  PendingPayment: "bg-tertiary-container text-on-tertiary-container",
  Confirmed: "bg-primary-container text-on-primary-container",
  Rejected: "bg-error-container text-on-error-container",
  Expired: "bg-surface-container-high text-on-surface-variant",
  Cancelled: "bg-surface-container-high text-on-surface-variant",
  Completed: "bg-primary-container text-on-primary-container",
};
