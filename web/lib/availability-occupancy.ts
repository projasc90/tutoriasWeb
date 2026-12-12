/**
 * Ocupación real del Gestor de Disponibilidad (Stitch 05).
 *
 * El gestor es una matriz SEMANAL recurrente, pero las reservas son fechas
 * concretas. Para cruzarlas sin tocar la API se agrega una **ventana móvil de
 * 7 días**: dentro de ese rango cada día de la semana aparece exactamente una
 * vez, así que los cupos ocupados por franja nunca superan la capacidad semanal
 * que muestra el panel.
 *
 * Reglas del proyecto que se respetan aquí:
 * - Fechas en UTC (ADR-005): la conversión a la zona del tutor se hace solo en
 *   presentación, con el `timeZoneId` de su agenda.
 * - "Ocupado" = los mismos estados que bloquean el slot en el backend
 *   (`ReservationStateMachine.SlotBlockingStates`). Los terminales liberan la hora.
 * - Los cupos de una franja se enumeran con el criterio de
 *   `SlotGenerationService`: pasos de 60 min desde `startLocal` sin desbordar
 *   `endLocal`.
 */

import type { AvailabilityRule, Reservation } from "@/lib/api";

/** Días de la ventana móvil de agregación (7 → cada weekday una sola vez). */
export const OCCUPANCY_WINDOW_DAYS = 7;

/**
 * Estados que ocupan el cupo. Espejo de `ReservationStateMachine.SlotBlockingStates`
 * en `api/AuraLearn.Domain`: PendingPayment (comprobante en revisión) y Confirmed.
 */
export const BLOCKING_RESERVATION_STATUSES = ["PendingPayment", "Confirmed"] as const;

export type BlockingReservationStatus = (typeof BLOCKING_RESERVATION_STATUSES)[number];

const BLOCKING_STATUSES = new Set<string>(BLOCKING_RESERVATION_STATUSES);

/** Reserva que ocupa un cupo concreto de la agenda. */
export type OccupiedCupo = {
  reservationId: string;
  studentName: string;
  status: BlockingReservationStatus;
  /** Inicio en UTC (ISO 8601). */
  startAt: string;
};

export type AvailabilityOccupancy = {
  /** `${weekday}|HH:mm` en la zona del tutor → reservas que ocupan ese cupo. */
  byHour: Map<string, OccupiedCupo[]>;
};

export type OccupancySummary = {
  /** Cupos publicados por las franjas (0 si el horario semanal está apagado). */
  capacityHours: number;
  /** Cupos ocupados que caen dentro de las franjas publicadas. */
  occupiedHours: number;
  freeHours: number;
  /** Reservas activas fuera de las franjas (p. ej. la franja se borró). */
  takenOutsideRules: number;
};

export type RuleOccupancy = {
  /** Inicios de cupo de la franja ("HH:mm"), en orden ascendente. */
  hours: string[];
  /** Hora local ("HH:mm") → reservas que la ocupan. */
  occupiedByHour: Map<string, OccupiedCupo[]>;
  occupiedCount: number;
  freeCount: number;
};

/** Ventana [from, to) usada para agregar reservas sobre la matriz semanal. */
export function occupancyWindowUtc(now: Date = new Date()): { fromUtc: Date; toUtc: Date } {
  return {
    fromUtc: now,
    toUtc: new Date(now.getTime() + OCCUPANCY_WINDOW_DAYS * 24 * 60 * 60 * 1000),
  };
}

/** Clave de cupo: día de la semana (0=domingo) + hora local del tutor. */
export function cupoKey(weekday: number, hhmm: string): string {
  return `${weekday}|${hhmm}`;
}

const formatters = new Map<string, Intl.DateTimeFormat>();

function formatterFor(timeZoneId: string): Intl.DateTimeFormat {
  const cached = formatters.get(timeZoneId);
  if (cached) return cached;

  let created: Intl.DateTimeFormat;
  try {
    // `en-US` da abreviaturas estables (Sun…Sat); `h23` evita el "12"/"24"
    // de la medianoche que devuelve `hour12: true`.
    created = new Intl.DateTimeFormat("en-US", {
      timeZone: timeZoneId,
      weekday: "short",
      hour: "2-digit",
      minute: "2-digit",
      hourCycle: "h23",
    });
  } catch {
    // Zona IANA inválida guardada en BD: no romper el panel por eso.
    created = new Intl.DateTimeFormat("en-US", {
      timeZone: "America/Costa_Rica",
      weekday: "short",
      hour: "2-digit",
      minute: "2-digit",
      hourCycle: "h23",
    });
  }

  formatters.set(timeZoneId, created);
  return created;
}

const WEEKDAY_FROM_ABBR: Record<string, number> = {
  Sun: 0,
  Mon: 1,
  Tue: 2,
  Wed: 3,
  Thu: 4,
  Fri: 5,
  Sat: 6,
};

/** `${weekday}|HH:mm` en la zona del tutor, o `null` si la fecha es inválida. */
export function localWeekdayHourKey(isoUtc: string, timeZoneId: string): string | null {
  const date = new Date(isoUtc);
  if (Number.isNaN(date.getTime())) return null;

  const parts = formatterFor(timeZoneId).formatToParts(date);
  let weekday: number | undefined;
  let hour = "00";
  let minute = "00";

  for (const part of parts) {
    if (part.type === "weekday") weekday = WEEKDAY_FROM_ABBR[part.value];
    else if (part.type === "hour") hour = part.value.padStart(2, "0");
    else if (part.type === "minute") minute = part.value.padStart(2, "0");
  }

  if (weekday === undefined) return null;
  return cupoKey(weekday, `${hour}:${minute}`);
}

function parseLocalTime(value: string): number | null {
  const [hours, minutes] = value.split(":").map(Number);
  if (!Number.isFinite(hours) || !Number.isFinite(minutes)) return null;
  if (hours < 0 || hours > 24 || minutes < 0 || minutes > 59) return null;
  return hours * 60 + minutes;
}

/**
 * Inicios de cupo ("HH:mm") que genera una franja. Espejo del bucle de
 * `SlotGenerationService`: pasos de 60 min desde `startLocal`, sin pasarse de
 * `endLocal` (el backend itera en minutos enteros para no desbordar el día,
 * ERR-BE-014).
 */
export function ruleCupoHours(rule: Pick<AvailabilityRule, "startLocal" | "endLocal">): string[] {
  const start = parseLocalTime(rule.startLocal);
  const end = parseLocalTime(rule.endLocal);
  if (start === null || end === null || end <= start) return [];

  const hours: string[] = [];
  for (let minute = start; minute + 60 <= end; minute += 60) {
    const hour = Math.floor(minute / 60);
    const rest = minute % 60;
    hours.push(`${String(hour).padStart(2, "0")}:${String(rest).padStart(2, "0")}`);
  }
  return hours;
}

/**
 * Agrupa las reservas activas de la ventana móvil por día de la semana y hora
 * local del tutor. Ignora estados terminales (la hora vuelve a estar libre).
 */
export function buildAvailabilityOccupancy(
  sessions: readonly Reservation[],
  options: { timeZoneId: string; now?: Date },
): AvailabilityOccupancy {
  const { fromUtc, toUtc } = occupancyWindowUtc(options.now);
  const fromMs = fromUtc.getTime();
  const toMs = toUtc.getTime();
  const byHour = new Map<string, OccupiedCupo[]>();

  for (const session of sessions) {
    if (!BLOCKING_STATUSES.has(session.status)) continue;

    const startMs = new Date(session.startAt).getTime();
    if (Number.isNaN(startMs) || startMs < fromMs || startMs >= toMs) continue;

    const key = localWeekdayHourKey(session.startAt, options.timeZoneId);
    if (key === null) continue;

    const cupo: OccupiedCupo = {
      reservationId: session.id,
      studentName: session.studentName,
      status: session.status as BlockingReservationStatus,
      startAt: session.startAt,
    };

    const existing = byHour.get(key);
    if (existing) existing.push(cupo);
    else byHour.set(key, [cupo]);
  }

  // Un mismo cupo puede recibir varias reservas solo en un cambio de horario
  // de verano (dos instantes distintos con la misma hora local). Orden estable.
  for (const cupos of byHour.values()) {
    cupos.sort((a, b) => a.startAt.localeCompare(b.startAt));
  }

  return { byHour };
}

/** Ocupación de una franja concreta, indexada por hora local. */
export function ruleOccupancy(
  rule: Pick<AvailabilityRule, "weekday" | "startLocal" | "endLocal">,
  occupancyByHour: ReadonlyMap<string, OccupiedCupo[]>,
): RuleOccupancy {
  const hours = ruleCupoHours(rule);
  const occupiedByHour = new Map<string, OccupiedCupo[]>();
  let occupiedCount = 0;

  for (const hour of hours) {
    const cupos = occupancyByHour.get(cupoKey(rule.weekday, hour));
    if (!cupos || cupos.length === 0) continue;
    occupiedByHour.set(hour, cupos);
    occupiedCount += cupos.length;
  }

  return {
    hours,
    occupiedByHour,
    occupiedCount,
    freeCount: Math.max(0, hours.length - occupiedCount),
  };
}

/**
 * Capacidad y ocupación de las franjas que se están viendo. La capacidad se
 * calcula sobre el borrador (lo que el tutor ve en la grilla) y la ocupación
 * solo cuenta cupos publicados, para que el porcentaje nunca mienta.
 */
export function occupancySummary(
  occupancy: AvailabilityOccupancy,
  rules: readonly AvailabilityRule[],
  weeklyEnabled: boolean,
): OccupancySummary {
  const published = new Set<string>();
  let capacityHours = 0;

  if (weeklyEnabled) {
    for (const rule of rules) {
      const hours = ruleCupoHours(rule);
      capacityHours += hours.length;
      for (const hour of hours) published.add(cupoKey(rule.weekday, hour));
    }
  }

  let occupiedHours = 0;
  let takenOutsideRules = 0;

  for (const [key, cupos] of occupancy.byHour) {
    if (published.has(key)) occupiedHours += cupos.length;
    else takenOutsideRules += cupos.length;
  }

  return {
    capacityHours,
    occupiedHours,
    freeHours: Math.max(0, capacityHours - occupiedHours),
    takenOutsideRules,
  };
}
