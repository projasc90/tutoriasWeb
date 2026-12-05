import type { ReservationStatus } from "@/lib/api";

/**
 * Orden de presentación de las listas de sesiones (`/tutor/sesiones` y
 * `/estudiante/reservas`).
 *
 * El API devuelve las reservas con un `OrderBy` de repositorio que no se
 * corresponde con lo que el usuario necesita ver: el tutor recibía
 * `Slot.StartAt` **descendente** (la sesión más lejana arriba) y el estudiante
 * se ordenaba por fecha de creación. El criterio real se decide aquí, en el
 * cliente, con un único util compartido por ambas pantallas.
 *
 * Orden de bloques:
 * 1. `pendingPayment` — esperan pago (caducan en 60 min): las más urgentes primero.
 * 2. `toClose` — solo tutor: confirmadas cuya hora ya pasó y siguen sin cerrar.
 * 3. `upcoming` — confirmadas futuras: la más próxima primero.
 * 4. `past` — completadas (y, para el estudiante, confirmadas ya vencidas).
 * 5. `closed` — canceladas, rechazadas y expiradas: al final, siempre.
 */

export type SessionGroupKey =
  | "pendingPayment"
  | "toClose"
  | "upcoming"
  | "past"
  | "closed";

/** Campos mínimos que necesita el orden (los cumple `Reservation`). */
export type OrderableSession = {
  status: ReservationStatus;
  /** ISO UTC. */
  startAt: string;
  /** ISO UTC. */
  endAt: string;
  /** ISO UTC: fin de la ventana de pago de una reserva `PendingPayment`. */
  expiresAt: string;
};

export type SessionGroup<T> = {
  key: SessionGroupKey;
  title: string;
  items: T[];
};

export type SessionOrderRole = "tutor" | "student";

export type SessionOrderOptions = {
  /**
   * Rol que mira la lista. El tutor ve el bloque «Por cerrar» con las
   * confirmadas ya terminadas sin liquidar (son accionables: «Completar sesión»).
   */
  role: SessionOrderRole;
  /** Instante de referencia en ms. Se inyecta en las pruebas; por defecto, ahora. */
  now?: number;
};

const GROUP_ORDER: readonly SessionGroupKey[] = [
  "pendingPayment",
  "toClose",
  "upcoming",
  "past",
  "closed",
];

function titlesFor(role: SessionOrderRole): Record<SessionGroupKey, string> {
  return {
    pendingPayment: "Esperando pago",
    toClose: "Por cerrar",
    upcoming: "Próximas sesiones",
    past: role === "tutor" ? "Completadas" : "Sesiones anteriores",
    closed: "Canceladas y expiradas",
  };
}

function time(isoUtc: string): number {
  return new Date(isoUtc).getTime();
}

/** Ascendente por una fecha ISO (más próxima primero). */
function byAsc(field: keyof OrderableSession) {
  return (a: OrderableSession, b: OrderableSession) => time(a[field]) - time(b[field]);
}

/** Descendente por una fecha ISO (más reciente primero). */
function byDesc(field: keyof OrderableSession) {
  return (a: OrderableSession, b: OrderableSession) => time(b[field]) - time(a[field]);
}

const CLOSED_STATUSES: readonly ReservationStatus[] = ["Cancelled", "Rejected", "Expired"];

/**
 * Agrupa y ordena las sesiones para pintarlas por bloques. No muta el array
 * de entrada y descarta los bloques vacíos, así la UI decide qué títulos pinta.
 */
export function groupSessions<T extends OrderableSession>(
  sessions: readonly T[],
  { role, now = Date.now() }: SessionOrderOptions,
): SessionGroup<T>[] {
  const buckets: Record<SessionGroupKey, T[]> = {
    pendingPayment: [],
    toClose: [],
    upcoming: [],
    past: [],
    closed: [],
  };

  for (const session of sessions) {
    const hasEnded = time(session.endAt) <= now;
    const paymentWindowOpen = time(session.expiresAt) > now;
    const isClosedStatus = CLOSED_STATUSES.includes(session.status);

    if (session.status === "PendingPayment") {
      // Una ventana de pago vencida todavía puede no haberse barrido en BD
      // (expiración perezosa): se muestra al final, con las cerradas.
      (paymentWindowOpen ? buckets.pendingPayment : buckets.closed).push(session);
      continue;
    }

    if (isClosedStatus) {
      buckets.closed.push(session);
      continue;
    }

    if (session.status === "Confirmed" && hasEnded && role === "tutor") {
      buckets.toClose.push(session);
      continue;
    }

    if (session.status === "Completed" || (session.status === "Confirmed" && hasEnded)) {
      buckets.past.push(session);
      continue;
    }

    // Confirmed cuya hora no ha llegado: la única rama de estado que queda.
    buckets.upcoming.push(session);
  }

  const sorters: Record<SessionGroupKey, (a: T, b: T) => number> = {
    // Urgencia real: la ventana de pago que vence antes va arriba.
    pendingPayment: byAsc("expiresAt"),
    // Tarea pendiente del tutor: la que acaba de terminar primero.
    toClose: byDesc("endAt"),
    // La próxima sesión que va a impartir/recibir, arriba.
    upcoming: byAsc("startAt"),
    // Histórico: lo más reciente primero.
    past: byDesc("endAt"),
    closed: byDesc("endAt"),
  };

  const titles = titlesFor(role);

  return GROUP_ORDER.map((key) => ({
    key,
    title: titles[key],
    items: buckets[key].slice().sort(sorters[key]),
  })).filter((group) => group.items.length > 0);
}
