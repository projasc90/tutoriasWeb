"use client";

/**
 * Paleta de notación matemática, con el patrón de **riel + panel** de Photoshop.
 *
 * Un riel vertical de iconos (una sección cada uno) y **un solo panel abierto** a su
 * derecha con los símbolos de esa sección. Antes las cuatro secciones estaban apiladas
 * en un panel fijo: con 30+ glifos había que recorrerlo entero cada vez y no cabía en
 * el panel lateral de Meet.
 *
 * **Por qué flota sobre el lienzo.** La barra superior ya ocupa una fila entera y en el
 * iframe de Meet cada píxel de alto se le resta al dibujo (GOTCHA-083). Este riel se
 * superpone y se cierra, así que no consume layout.
 *
 * **Por qué «armar» y no insertar.** Insertar en el centro obliga a mover el símbolo
 * después; con el modo estampa cae exactamente donde el tutor pulsa. La selección se
 * mantiene armada hasta `Escape`: escribir varias integrales seguidas es el caso típico.
 */

import { useEffect, useRef, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";

/**
 * Secciones del riel. `glyph` es para las que no tienen un Material Symbol decente
 * (no existe uno para π): se pinta el carácter, igual que en la rejilla.
 */
const SECTIONS: {
  id: string;
  label: string;
  icon?: string;
  glyph?: string;
  items: string[];
}[] = [
  {
    id: "operadores",
    label: "Operadores",
    icon: "calculate",
    items: ["+", "−", "×", "÷", "±", "=", "≠", "≤", "≥", "≈", "∞"],
  },
  {
    id: "calculo",
    label: "Cálculo",
    icon: "functions",
    items: ["∑", "∏", "∫", "∂", "√", "∛", "lim", "Δ", "→"],
  },
  {
    id: "griegas",
    label: "Griegas",
    glyph: "π",
    items: ["π", "θ", "α", "β", "λ", "μ", "σ", "φ"],
  },
  {
    id: "plantillas",
    label: "Plantillas",
    icon: "superscript",
    items: ["x²", "x³", "xⁿ", "a/b", "f(x)", "sin", "cos", "tan", "log", "ln"],
  },
];

/** Tamaños ofrecidos, como fracción de la altura del lienzo. */
export const STAMP_SIZES = [
  { id: "S", label: "Pequeño", fontSize: 0.03 },
  { id: "M", label: "Mediano", fontSize: 0.04 },
  { id: "L", label: "Grande", fontSize: 0.06 },
] as const;

export type StampSizeId = (typeof STAMP_SIZES)[number]["id"];

export function WhiteboardMathPalette({
  armed,
  onArm,
  disabled,
  size,
  onSize,
}: {
  /** Símbolo listo para colocarse, o `null`. */
  armed: string | null;
  onArm: (symbol: string | null) => void;
  disabled: boolean;
  /** Tamaño con el que se colocará (fracción de la altura del lienzo). */
  size: number;
  onSize: (fontSize: number) => void;
}) {
  /** Sección desplegada. `null` = solo el riel. */
  const [openSection, setOpenSection] = useState<string | null>(null);
  const containerRef = useRef<HTMLDivElement>(null);

  const active = SECTIONS.find((section) => section.id === openSection) ?? null;

  // Cierre por clic fuera: un panel flotante que solo se cierra pulsando su icono
  // tapa el lienzo justo cuando quieres dibujar.
  useEffect(() => {
    if (!openSection) return;

    const onPointerDown = (event: PointerEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) setOpenSection(null);
    };

    document.addEventListener("pointerdown", onPointerDown);
    return () => document.removeEventListener("pointerdown", onPointerDown);
  }, [openSection]);

  useEffect(() => {
    if (!openSection) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") setOpenSection(null);
    };

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [openSection]);

  return (
    <div
      ref={containerRef}
      className="pointer-events-none absolute left-2 top-1/2 z-20 flex -translate-y-1/2 items-start gap-1"
    >
      {/* Riel */}
      <div className="pointer-events-auto flex flex-col gap-1 rounded-lg border border-outline-variant bg-surface-container-lowest/95 p-1 shadow-sm backdrop-blur">
        {SECTIONS.map((section) => {
          const isOpen = openSection === section.id;

          return (
            <button
              key={section.id}
              type="button"
              disabled={disabled}
              title={section.label}
              aria-label={section.label}
              aria-expanded={isOpen}
              onClick={() => setOpenSection(isOpen ? null : section.id)}
              className={`grid h-8 w-8 place-items-center rounded-md transition-colors disabled:opacity-40 ${
                isOpen
                  ? "bg-primary text-on-primary"
                  : "text-on-surface-variant hover:bg-surface-container-high"
              }`}
            >
              {section.icon ? (
                <MaterialIcon name={section.icon} className="text-[18px]" />
              ) : (
                <span className="font-numeric text-title-sm leading-none">{section.glyph}</span>
              )}
            </button>
          );
        })}
      </div>

      {/* Panel de la sección activa */}
      {active && (
        <div className="pointer-events-auto flex w-56 flex-col gap-2 rounded-lg border border-outline-variant bg-surface-container-lowest/95 p-2 shadow-lg backdrop-blur">
          <div className="flex items-center justify-between">
            <p className="text-label-md font-bold text-on-surface">{active.label}</p>
            <button
              type="button"
              onClick={() => setOpenSection(null)}
              aria-label="Cerrar"
              className="rounded p-0.5 text-on-surface-variant hover:bg-surface-container-high"
            >
              <MaterialIcon name="close" className="text-[16px]" />
            </button>
          </div>

          <div className="flex flex-wrap gap-1">
            {active.items.map((symbol) => (
              <button
                key={symbol}
                type="button"
                disabled={disabled}
                aria-label={`Colocar ${symbol}`}
                aria-pressed={armed === symbol}
                onClick={() => onArm(armed === symbol ? null : symbol)}
                className={`min-w-8 rounded border px-1.5 py-1 font-numeric text-title-sm transition-colors disabled:opacity-40 ${
                  armed === symbol
                    ? "border-primary bg-primary text-on-primary"
                    : "border-outline-variant text-on-surface hover:bg-surface-container-high"
                }`}
              >
                {symbol}
              </button>
            ))}
          </div>

          {/* Tamaño: se elige ANTES de colocar. Redimensionar algo ya puesto exigiría
              ocultarlo y reinsertarlo (el log es append-only), lo que cambiaría su id
              y rompería las pilas de deshacer. */}
          <div className="border-t border-outline-variant pt-2">
            <div className="flex items-center gap-1.5">
              <span className="text-label-sm text-on-surface-variant">Tamaño</span>
              {STAMP_SIZES.map((option) => (
                <button
                  key={option.id}
                  type="button"
                  disabled={disabled}
                  aria-pressed={Math.abs(size - option.fontSize) < 0.001}
                  aria-label={option.label}
                  onClick={() => onSize(option.fontSize)}
                  className={`h-6 flex-1 rounded border text-label-sm font-bold transition-colors disabled:opacity-40 ${
                    Math.abs(size - option.fontSize) < 0.001
                      ? "border-primary bg-primary text-on-primary"
                      : "border-outline-variant text-on-surface-variant hover:bg-surface-container-high"
                  }`}
                >
                  {option.id}
                </button>
              ))}
            </div>

            {armed && (
              <div className="mt-2 flex items-center gap-2 rounded bg-primary-container px-2 py-1 text-on-primary-container">
                <span className="text-label-sm">Colocando</span>
                <span
                  className="font-numeric font-bold leading-none"
                  // Vista previa a la escala real del lienzo (alto de referencia 700 px).
                  style={{ fontSize: `${Math.round(size * 700)}px` }}
                >
                  {armed}
                </span>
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
          </div>

          <p className="text-label-sm text-on-surface-variant">
            Clic en el lienzo para colocar · Esc para soltar
          </p>
        </div>
      )}
    </div>
  );
}
