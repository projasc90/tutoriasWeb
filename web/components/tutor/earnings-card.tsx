"use client";

/**
 * Tarjeta de una métrica de ganancias del tutor (pendiente / girado / saldo).
 *
 * Fondo neutro y **solo borde de color**: el acento va en el borde izquierdo
 * de 4 px y en el icono, de modo que el estado se distingue de un vistazo sin
 * rellenar toda la tarjeta (antes era `bg-primary`/`bg-success`/`bg-inverse-surface`
 * con texto en blanco). Se cumple así la regla de no depender solo del color
 * para comunicar el estado: el rótulo y la pista siguen siendo texto normal.
 */

import { MaterialIcon } from "@/components/material-icon";

export type EarningsTone = "pending" | "settled" | "balance";

/** Clases literales por rama: Tailwind las detecta en el build. */
const ACCENT_BORDER: Record<EarningsTone, string> = {
  pending: "border-l-primary",
  settled: "border-l-success",
  balance: "border-l-on-surface-variant",
};

const ACCENT_TEXT: Record<EarningsTone, string> = {
  pending: "text-primary",
  settled: "text-success",
  balance: "text-on-surface-variant",
};

const ACCENT_BADGE: Record<EarningsTone, string> = {
  pending: "bg-primary/10 text-primary",
  settled: "bg-success/10 text-success",
  balance: "bg-surface-container-high text-on-surface-variant",
};

export function EarningsCard({
  tone,
  icon,
  label,
  value,
  hint,
}: {
  tone: EarningsTone;
  icon: string;
  label: string;
  value: string;
  hint: string;
}) {
  return (
    <div
      className={`rounded-xl border border-outline-variant border-l-4 bg-surface-container-lowest p-5 ${ACCENT_BORDER[tone]}`}
    >
      <div className="flex items-center gap-2">
        <span
          className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${ACCENT_BADGE[tone]}`}
          aria-hidden="true"
        >
          <MaterialIcon name={icon} className="text-[18px]" />
        </span>
        <span className="text-label-md font-semibold text-on-surface-variant">{label}</span>
      </div>
      <p className={`mt-3 font-numeric text-headline-md font-bold ${ACCENT_TEXT[tone]}`}>{value}</p>
      <p className="mt-1 text-label-sm text-on-surface-variant">{hint}</p>
    </div>
  );
}
