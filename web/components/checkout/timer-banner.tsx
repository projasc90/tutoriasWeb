"use client";

/**
 * Banner ámbar de "slot reservado temporalmente" + cuenta regresiva (Stitch 03).
 * El contador muestra los minutos y segundos restantes de la ventana de pago.
 * Antes se pintaba `mm:00` con un cero fijo y se refrescaba cada 30 s, así que
 * el número no era real.
 */

import { MaterialIcon } from "@/components/material-icon";

/** Formatea segundos restantes como `mm:ss` (nunca negativo). */
export function formatCountdown(totalSeconds: number): string {
  const safe = Math.max(0, Math.floor(totalSeconds));
  const m = Math.floor(safe / 60);
  const s = safe % 60;
  return `${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
}

export function TimerBanner({ secondsLeft }: { secondsLeft: number }) {
  const mmss = formatCountdown(secondsLeft);

  return (
    <div className="relative mb-4 flex items-center justify-between overflow-hidden rounded-xl bg-tertiary-fixed p-4 text-on-tertiary-fixed shadow-sm">
      <div className="relative z-10 flex items-center gap-3">
        <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-tertiary/10">
          <MaterialIcon name="timer" className="text-[22px] text-tertiary" />
        </div>
        <div className="min-w-0">
          <p className="text-title-md leading-tight text-on-tertiary-fixed">Slot reservado temporalmente</p>
          <p className="text-body-md text-on-tertiary-fixed-variant">
            Bloque protegido para evitar colisiones de agenda con otros alumnos.
          </p>
        </div>
      </div>
      <div className="relative z-10 flex shrink-0 items-center gap-2 rounded-lg bg-black/10 px-3 py-1.5">
        <MaterialIcon name="lock_clock" className="text-[18px] text-tertiary" />
        {/* role=timer + aria-live=off: lectores no deben leer cada segundo */}
        <span
          role="timer"
          aria-live="off"
          className="font-numeric text-headline-sm font-bold tracking-tight text-tertiary"
        >
          {mmss}
        </span>
      </div>
    </div>
  );
}
