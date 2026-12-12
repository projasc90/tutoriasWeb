"use client";

/**
 * Paleta de notación matemática.
 *
 * **Por qué flota a la izquierda y no es una barra más.** La barra superior ya ocupa
 * una fila entera y en el iframe de Meet cada píxel de alto se le resta al lienzo
 * (GOTCHA-083). Este panel se superpone al canvas y se pliega, así que no consume
 * espacio de layout: cuando no se usa, desaparece.
 *
 * **Por qué «armar» y no insertar.** Insertar en el centro del lienzo obliga a mover
 * el símbolo después; con el modo estampa el símbolo cae exactamente donde el tutor
 * pulsa, que es donde lo quería. La selección **se mantiene armada** hasta `Escape`:
 * escribir una suma con cinco `∑` es el caso típico y volver a la paleta cada vez lo
 * haría inútil.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";

/**
 * Símbolos agrupados por uso. Son texto plano: viajan como `kind: "text"`, así que no
 * requieren ningún tipo de evento nuevo ni tocar el backend.
 */
const GROUPS: { label: string; items: string[] }[] = [
  {
    label: "Operadores",
    items: ["+", "−", "×", "÷", "±", "=", "≠", "≤", "≥", "≈", "∞"],
  },
  {
    label: "Cálculo",
    items: ["∑", "∏", "∫", "∂", "√", "∛", "lim", "Δ", "→"],
  },
  {
    label: "Griegas",
    items: ["π", "θ", "α", "β", "λ", "μ", "σ", "φ"],
  },
  {
    label: "Plantillas",
    items: ["x²", "x³", "xⁿ", "a/b", "f(x)", "sin", "cos", "tan", "log", "ln"],
  },
];

export function WhiteboardMathPalette({
  armed,
  onArm,
  disabled,
}: {
  /** Símbolo listo para colocarse, o `null`. */
  armed: string | null;
  onArm: (symbol: string | null) => void;
  disabled: boolean;
}) {
  const [open, setOpen] = useState(true);

  return (
    <div className="pointer-events-none absolute left-2 top-1/2 z-20 -translate-y-1/2">
      <div className="pointer-events-auto flex items-start gap-1">
        <button
          type="button"
          onClick={() => setOpen((value) => !value)}
          aria-expanded={open}
          aria-label={open ? "Ocultar símbolos" : "Mostrar símbolos"}
          className="grid h-7 w-7 shrink-0 place-items-center rounded-md border border-outline-variant bg-surface-container-lowest/95 text-on-surface-variant shadow-sm backdrop-blur hover:bg-surface-container-high"
        >
          <MaterialIcon name={open ? "chevron_left" : "functions"} className="text-[16px]" />
        </button>

        {open && (
          <div className="flex max-h-[70vh] w-[13.5rem] flex-col gap-1.5 overflow-y-auto rounded-lg border border-outline-variant bg-surface-container-lowest/95 p-1.5 shadow-lg backdrop-blur">
            {armed && (
              <div className="flex items-center gap-1 rounded bg-primary-container px-1.5 py-1 text-on-primary-container">
                <span className="text-label-sm">Colocando</span>
                <span className="font-numeric text-title-sm font-bold">{armed}</span>
                <button
                  type="button"
                  onClick={() => onArm(null)}
                  aria-label="Dejar de colocar"
                  className="ml-auto rounded p-0.5 hover:bg-primary/20"
                >
                  <MaterialIcon name="close" className="text-[14px]" />
                </button>
              </div>
            )}

            {GROUPS.map((group) => (
              <div key={group.label}>
                <p className="px-0.5 pb-0.5 text-label-sm font-bold text-on-surface-variant">
                  {group.label}
                </p>

                {/* Filas horizontales: el panel es estrecho y alto, así que los
                    glifos se reparten en una rejilla compacta. */}
                <div className="flex flex-wrap gap-1">
                  {group.items.map((symbol) => (
                    <button
                      key={symbol}
                      type="button"
                      disabled={disabled}
                      aria-label={`Colocar ${symbol}`}
                      aria-pressed={armed === symbol}
                      onClick={() => onArm(armed === symbol ? null : symbol)}
                      className={`min-w-7 rounded border px-1.5 py-0.5 font-numeric text-title-sm transition-colors disabled:opacity-40 ${
                        armed === symbol
                          ? "border-primary bg-primary text-on-primary"
                          : "border-outline-variant text-on-surface hover:bg-surface-container-high"
                      }`}
                    >
                      {symbol}
                    </button>
                  ))}
                </div>
              </div>
            ))}

            <p className="px-0.5 pt-0.5 text-label-sm text-on-surface-variant">
              Clic en el lienzo para colocar · Esc para soltar
            </p>
          </div>
        )}
      </div>
    </div>
  );
}
