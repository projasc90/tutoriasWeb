"use client";

/**
 * Motor de reserva sticky (Stitch 02, columna derecha):
 * 1. Modalidad: siempre 1-a-1 (no hay packs)
 * 2. Tira horizontal de días (solo los que tienen horas libres)
 * 3. Horarios agrupados Mañana / Tarde / Noche, solo horas libres, con la zona
 *    horaria real del tutor (el formateo sigue en hora de Costa Rica: ver nota
 *    en `lib/time.ts` — mostrar la zona sin convertir sería peor, así que la
 *    etiqueta advierte la zona configurada por el tutor y el texto de la cita
 *    sigue indicando la hora local del motor).
 * 4. Selección de una hora o de un bloque de horas CONSECUTIVAS (un solo pago)
 * 5. Cita(s) seleccionada(s) + subtotal + CTA "Continuar al Pago/Checkout"
 * 6. Métodos de pago aceptados
 */

import Link from "next/link";
import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { useBookingRules } from "@/hooks/use-booking-rules";
import { formatCrc, formatHourEsCr } from "@/lib/time";
import type { Slot } from "@/lib/api";

/** Máximo de horas continuas por reserva (espejo de BookingBlockLimits del backend). */
export const MAX_BLOCK_SESSIONS = 4;

function franjaDe(horaLocal: number): "Mañana" | "Tarde" | "Noche" {
  if (horaLocal < 12) return "Mañana";
  if (horaLocal < 18) return "Tarde";
  return "Noche";
}

export function BookingEngine(props: {
  tutorName: string;
  slots: Slot[];
  /** Horas seleccionadas (vacío = ninguna). Puede ser un bloque continuo. */
  selectedSlotIds: string[];
  onToggleSlot: (id: string) => void;
  priceCrc: number;
  wallet: number | null;
  payWithWallet: boolean;
  onPayWithWalletChange: (v: boolean) => void;
  disabled: boolean;
  loading: boolean;
  onSubmit: () => void;
  /** Sin sesión: la reserva exige login (backend devuelve 401). */
  requiresLogin: boolean;
  /** Ruta /login?redirect=... para retomar el flujo tras autenticar. */
  loginHref: string | null;
  /** Materia elegida (obligatoria para reservar). */
  subject: string | null;
  /** Etiqueta legible de la zona horaria del tutor (ej. «Costa Rica (GMT-6)»). */
  timeZoneLabel: string;
}) {
  const {
    slots, selectedSlotIds, onToggleSlot,
    priceCrc,
    wallet, payWithWallet, onPayWithWalletChange,
    disabled, loading, onSubmit,
    requiresLogin, loginHref,
    subject,
    timeZoneLabel,
  } = props;

  // Agrupa por día (key determinista YYYY-MM-DD en zona CR) + label es-CR
  const byDay = new Map<string, { weekdayAbbr: string; dayNum: string; label: string; sortKey: string; slots: Slot[] }>();
  for (const s of slots) {
    const key = dayKeyOf(s);
    const d = new Date(s.startAt);
    if (!byDay.has(key)) {
      const fmt = new Intl.DateTimeFormat("es-CR", {
        timeZone: "America/Costa_Rica",
        weekday: "short",
        day: "2-digit",
        month: "short",
      });
      const parts = fmt.formatToParts(d);
      const dayNum = parts.find((p) => p.type === "day")?.value ?? "";
      const abbr = (parts.find((p) => p.type === "weekday")?.value ?? "").toUpperCase().slice(0, 3);
      byDay.set(key, { weekdayAbbr: abbr, dayNum, label: fmt.format(d), sortKey: key, slots: [] });
    }
    byDay.get(key)!.slots.push(s);
  }
  const days = [...byDay.entries()].sort(([, a], [, b]) => a.sortKey.localeCompare(b.sortKey));

  // Selección ordenada por hora: define el bloque y el subtotal.
  const selectedSlots = slots
    .filter((s) => selectedSlotIds.includes(s.id))
    .sort((a, b) => a.startAt.localeCompare(b.startAt));
  const sessionCount = selectedSlots.length;
  const subtotal = priceCrc * Math.max(sessionCount, 1);

  // Cargo de servicio definido por el Admin: se suma UNA vez por compra (igual que
  // el backend, que lo guarda en la primera reserva del bloque). Si no hay monto,
  // platformFee vale 0 y la fila no se muestra.
  const { state: reglasState } = useBookingRules();
  const platformFee =
    reglasState.status === "success" ? (reglasState.data.platformFeeCrc ?? 0) : 0;
  const feeLabel =
    reglasState.status === "success" && reglasState.data.platformFeeDescription
      ? reglasState.data.platformFeeDescription
      : "Comisión de servicio";
  const total = subtotal + platformFee;
  const walletOk = wallet !== null && wallet >= total;

  const first = selectedSlots[0] ?? null;
  const last = selectedSlots[selectedSlots.length - 1] ?? null;

  // Día **activo**: el que el usuario está mirando. Antes se confundía con el
  // día del slot elegido y al cambiar de día se auto-marcaba la primera hora;
  // ahora mirar un día no reserva nada (GOTCHA-035).
  const [viewDayKey, setViewDayKey] = useState<string | null>(null);
  const activeDayKey = first ? dayKeyOf(first) : (viewDayKey ?? days[0]?.[0] ?? null);

  // Selecciona día: solo cambia lo que se mira, sin marcar ninguna hora.
  const handleSelectDay = (key: string) => {
    if (activeDayKey === key) return;
    setViewDayKey(key);
  };

  return (
    <aside className="space-y-4 lg:sticky lg:top-24">
      <div className="relative overflow-hidden rounded-2xl bg-surface-container-lowest p-6 shadow-xl">
        {/* Header */}
        <div className="flex items-center gap-2 pb-2">
          <MaterialIcon name="event_available" className="text-[22px] text-primary" />
          <h3 className="text-headline-sm text-on-surface">Motor de Reserva</h3>
        </div>

        {/* 1. Modalidad: siempre 1-a-1 (el pack de 4 sesiones ya no existe) */}
        <div className="space-y-2 pt-2">
          <label className="block text-label-md font-semibold text-on-surface">
            1. Modalidad y Duración de la Sesión
          </label>
          <div className="flex items-center justify-between rounded-xl bg-primary-fixed/30 p-3">
            <div className="flex items-center gap-3">
              <div className="flex h-5 w-5 items-center justify-center rounded-full bg-primary text-on-primary">
                <MaterialIcon name="done" className="text-[14px]" />
              </div>
              <div>
                <h4 className="text-title-md text-on-surface">Clase Individual 1-a-1</h4>
                <p className="text-label-sm text-on-surface-variant">
                  60 minutos · puedes reservar hasta {MAX_BLOCK_SESSIONS} horas seguidas
                </p>
              </div>
            </div>
            <div className="text-right">
              <span className="font-bold text-primary">{formatCrc(priceCrc)}</span>
            </div>
          </div>
        </div>

        {/* 2. Tira de días */}
        <div className="space-y-2 pt-4">
          <label className="block text-label-md font-semibold text-on-surface">
            2. Fecha
          </label>
          {days.length === 0 ? (
            <p className="rounded-lg bg-surface-container-low p-3 text-body-md text-on-surface-variant">
              Sin horarios disponibles en los próximos 14 días.
            </p>
          ) : (
            <div className="grid grid-cols-6 gap-1.5 overflow-x-auto text-center">
              {days.slice(0, 6).map(([key, { weekdayAbbr, dayNum }]) => {
                const isSel = activeDayKey === key;
                return (
                  <button
                    key={key}
                    type="button"
                    onClick={() => handleSelectDay(key)}
                    className={`p-2 transition-colors ${
                      isSel
                        ? "rounded-lg bg-primary text-on-primary shadow-sm"
                        : "rounded-lg bg-surface-container-low text-on-surface hover:bg-surface-container"
                    }`}
                  >
                    <span className={`block text-label-sm ${isSel ? "font-bold text-on-primary" : "text-on-surface-variant"}`}>
                      {weekdayAbbr}
                    </span>
                    <span className={`font-bold ${isSel ? "text-on-primary" : "text-on-surface"}`}>{dayNum}</span>
                  </button>
                );
              })}
            </div>
          )}
        </div>

        {/* 3. Horarios libres del día seleccionado */}
        <div className="space-y-3 pt-4">
          <div className="flex items-center justify-between">
            <label className="text-label-md font-semibold text-on-surface">
              3. Horarios Disponibles
            </label>
            <span className="flex items-center gap-0.5 text-label-sm text-primary">
              <span className="h-1.5 w-1.5 animate-ping rounded-full bg-primary" />
              {slotsOfSelectedDay().length} libres
            </span>
          </div>
          {/* Zona horaria real del tutor (la configura en /tutor/disponibilidad) */}
          <p className="text-label-sm text-on-surface-variant">
            {timeZoneLabel}
          </p>
          {slotsOfSelectedDay().length === 0 ? (
            <p className="rounded-lg bg-surface-container-low p-3 text-body-md text-on-surface-variant">
              Este día ya no tiene horas libres. Elige otro día.
            </p>
          ) : (
            (["Mañana", "Tarde", "Noche"] as const).map((franja) => {
              const slotsFranja = slotsOfSelectedDay()
                .filter((s) => franjaDe(localHour(s.startAt)) === franja)
                .sort((a, b) => a.startAt.localeCompare(b.startAt));
              if (slotsFranja.length === 0) return null;
              return (
                <div key={franja}>
                  <span className="mb-1.5 flex items-center gap-1 text-label-sm uppercase tracking-wider text-secondary">
                    <MaterialIcon
                      name={franja === "Mañana" ? "wb_sunny" : franja === "Tarde" ? "wb_twilight" : "nightlight"}
                      className="text-[14px]"
                    />{" "}
                    {franja}
                  </span>
                  <div className="grid grid-cols-3 gap-2">
                    {slotsFranja.map((s) => {
                      const isSel = selectedSlotIds.includes(s.id);
                      // Una hora que dejaría un hueco entre dos seleccionadas no se
                      // puede marcar: el bloque debe ser continuo.
                      const wouldGap = !isSel && breaksContiguity(s, selectedSlots, slotsFranja);
                      return (
                        <button
                          key={s.id}
                          type="button"
                          onClick={() => onToggleSlot(s.id)}
                          disabled={wouldGap || (sessionCount >= MAX_BLOCK_SESSIONS && !isSel)}
                          aria-pressed={isSel}
                          className={`rounded-lg py-2 px-1 transition-colors ${
                            isSel
                              ? "bg-primary font-bold text-on-primary shadow-sm"
                              : wouldGap || sessionCount >= MAX_BLOCK_SESSIONS
                                ? "cursor-not-allowed bg-surface-container-low/50 text-on-surface-variant/40 line-through"
                                : "bg-surface-container-low text-on-surface hover:bg-primary-fixed/40"
                          }`}
                        >
                          {formatHourEsCr(s.startAt)}
                        </button>
                      );
                    })}
                  </div>
                </div>
              );
            })
          )}
          <p className="text-label-sm text-on-surface-variant">
            Puedes marcar horas seguidas para reservarlas en un solo pago (máx. {MAX_BLOCK_SESSIONS}).
          </p>
        </div>

        {/* Cita(s) seleccionada(s) */}
        <div className="mt-4 space-y-1 rounded-xl bg-surface-container-low p-3">
          <div className="flex items-center gap-1.5 text-label-md font-bold text-primary">
            <MaterialIcon name="event" className="text-[18px]" />
            <span>{sessionCount > 1 ? "Sesiones seleccionadas:" : "Cita seleccionada:"}</span>
          </div>
          <p className="pl-6 text-body-md font-semibold text-on-surface">
            {sessionCount === 0
              ? activeDayKey
                ? `Día elegido: ${byDay.get(activeDayKey)?.label}. Falta el horario`
                : "Elige día y horario"
              : sessionCount === 1
                ? `${dayLabelOf(first!)}, ${formatHourEsCr(first!.startAt)}`
                : `${dayLabelOf(first!)} · ${formatHourEsCr(first!.startAt)} – ${endHourOf(last!)} · ${sessionCount} sesiones`}
          </p>
        </div>

        {/* Aviso de login requerido (explorar es libre; reservar exige sesión) */}
        {requiresLogin && loginHref && (
          <div
            role="status"
            className="mt-4 flex items-start gap-2.5 rounded-xl bg-primary-fixed/40 p-3"
          >
            <MaterialIcon name="lock" className="shrink-0 text-[20px] text-primary" />
            <div className="space-y-0.5">
              <p className="text-label-md font-bold text-on-surface">Inicia sesión para reservar</p>
              <p className="text-label-sm text-on-surface-variant">
                Puedes explorar días y horarios sin cuenta; para confirmar tu reserva iniciamos sesión y
                volvemos aquí con tu horario elegido.
              </p>
            </div>
          </div>
        )}

        {/* Precio + CTA */}
        <div className="mt-4 space-y-2 pt-2">
          <div className="flex items-baseline justify-between">
            <span className="text-body-md text-on-surface-variant">
              {sessionCount > 1 ? `Subtotal (${sessionCount} sesiones):` : "Subtotal de la sesión:"}
            </span>
            <span className="text-headline-md font-extrabold text-on-surface">{formatCrc(subtotal)}</span>
          </div>
          {platformFee > 0 && (
            <>
              {/* Cargo de servicio: texto secundario (`text-label-sm`, el mismo de
                  «Puedes marcar horas seguidas…»). Es un dato de desglose, no un
                  precio principal: si va a `text-body-md` compite con el subtotal
                  y el total. */}
              <div className="flex items-baseline justify-between">
                <span className="flex items-center gap-1 text-label-sm text-on-surface-variant">
                  <MaterialIcon name="percent" className="text-[14px]" />
                  {feeLabel}
                </span>
                <span className="text-label-sm font-semibold text-on-surface-variant">{formatCrc(platformFee)}</span>
              </div>
              <div className="flex items-baseline justify-between border-t border-outline-variant/60 pt-2">
                <span className="text-body-md font-semibold text-on-surface">Total a pagar</span>
                <span className="text-headline-md font-extrabold text-primary">{formatCrc(total)}</span>
              </div>
            </>
          )}
          {sessionCount > 1 && (
            <p className="text-label-sm text-on-surface-variant">
              Se pagan juntas: un solo comprobante SINPE para las {sessionCount} sesiones.
            </p>
          )}
          {wallet !== null && (
            <label className={`flex items-center gap-2 rounded-lg p-2 text-label-md ${
              walletOk ? "bg-surface-container-low text-on-surface" : "bg-surface-container-low text-on-surface-variant"
            }`}>
              <input
                type="checkbox"
                checked={payWithWallet}
                disabled={!walletOk}
                onChange={(e) => onPayWithWalletChange(e.target.checked)}
                className="size-4 accent-[var(--primary)]"
              />
              {walletOk
                ? `Pagar con monedero (saldo ${formatCrc(wallet)})`
                : `Saldo insuficiente (${formatCrc(wallet)})`}
            </label>
          )}
          {requiresLogin && loginHref ? (
            <Link
              href={loginHref}
              className="group mt-2 flex w-full items-center justify-center gap-2 rounded-xl bg-primary px-6 py-3.5 text-title-md font-bold text-on-primary shadow-lg transition-all hover:scale-[1.01]"
            >
              <MaterialIcon name="login" className="text-[20px]" />
              <span>Inicia sesión para reservar</span>
              <MaterialIcon name="arrow_forward" className="text-[20px] transition-transform group-hover:translate-x-1" />
            </Link>
          ) : (
            <button
              type="button"
              onClick={onSubmit}
              disabled={disabled || loading || (!payWithWallet && sessionCount === 0) || !subject}
              className="group mt-2 flex w-full items-center justify-center gap-2 rounded-xl bg-primary px-6 py-3.5 text-title-md font-bold text-on-primary shadow-lg transition-all hover:scale-[1.01] disabled:opacity-50"
            >
              <span>
                {loading
                  ? "Creando reserva…"
                  : !subject
                    ? "Elige una materia para continuar"
                    : payWithWallet
                      ? "Reservar con mi saldo"
                      : "Continuar al Pago / Checkout"}
              </span>
              <MaterialIcon name="arrow_forward" className="text-[20px] transition-transform group-hover:translate-x-1" />
            </button>
          )}
        </div>

        {/* Política real de la plataforma */}
        <div className="mt-4 flex items-start gap-2.5 rounded-xl bg-surface-container p-3">
          <MaterialIcon name="event_available" className="shrink-0 text-[22px] text-primary" />
          <div className="space-y-0.5">
            <p className="text-label-md font-bold text-on-surface">Cancelación con crédito</p>
            <p className="text-label-sm text-on-surface-variant">
              Cancela con la anticipación mínima y el monto se abona a tu monedero para la próxima reserva.
            </p>
          </div>
        </div>

        {/* Método aceptado (único: ADR-014) */}
        <div className="mt-4 flex items-center justify-center gap-4 pt-3 text-label-sm text-on-surface-variant">
          <span className="flex items-center gap-1 font-semibold text-primary">
            <span className="h-2 w-2 rounded-full bg-primary" />
            Pago con SINPE Móvil
          </span>
          <span>•</span>
          <span>Colones costarricenses (₡)</span>
        </div>
      </div>
    </aside>
  );

  function slotsOfSelectedDay(): Slot[] {
    if (!activeDayKey) return [];
    return byDay.get(activeDayKey)?.slots ?? [];
  }
}

// ── Helpers locales ──

/**
 * ¿Marcar `candidate` dejaría un hueco dentro de la selección?
 *
 * El bloque debe ser continuo: si el candidato cae entre dos horas ya
 * seleccionadas sin ser adyacente a ambas, marcarlo rompería la continuidad.
 * Solo se evalúa dentro del mismo día (el bloque no cruza días).
 */
function breaksContiguity(
  candidate: Slot,
  selected: Slot[],
  sameDaySlots: Slot[],
): boolean {
  if (selected.length === 0) return false;

  // Todas las horas del día ordenadas: la continuidad se mide por adyacencia.
  const indexOf = (s: Slot) => sameDaySlots.findIndex((x) => x.id === s.id);
  const candidateIndex = indexOf(candidate);
  if (candidateIndex < 0) return false;

  const selectedIndexes = selected
    .map(indexOf)
    .filter((i) => i >= 0)
    .sort((a, b) => a - b);

  if (selectedIndexes.length === 0) return false;

  // El bloque actual debe seguir siendo un rango contiguo; si el candidato
  // queda dentro del rango ya está seleccionado (no aplica) y si queda fuera,
  // solo es válido si es adyacente a un extremo.
  const min = selectedIndexes[0];
  const max = selectedIndexes[selectedIndexes.length - 1];
  return candidateIndex !== min - 1 && candidateIndex !== max + 1;
}

function localHour(isoUtc: string): number {
  const v = new Intl.DateTimeFormat("es-CR", {
    timeZone: "America/Costa_Rica",
    hour: "2-digit",
    hour12: false,
  }).formatToParts(new Date(isoUtc))
    .find((p) => p.type === "hour")
    ?.value.replace(/\u200e/g, "") ?? "0";
  return Number(v) % 24; // "24" del formatter 00h → 0
}

function dayKeyOf(slot: Slot): string {
  return new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Costa_Rica",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date(slot.startAt)); // "YYYY-MM-DD"
}

function dayLabelOf(slot: Slot): string {
  return new Intl.DateTimeFormat("es-CR", {
    timeZone: "America/Costa_Rica",
    weekday: "long",
    day: "2-digit",
    month: "long",
  }).format(new Date(slot.startAt));
}

/** Hora de fin del último slot del bloque (p. ej. "13:00"). */
function endHourOf(slot: Slot): string {
  return new Intl.DateTimeFormat("es-CR", {
    timeZone: "America/Costa_Rica",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  }).format(new Date(slot.endAt));
}
