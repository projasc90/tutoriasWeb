"use client";

/**
 * Barra de herramientas del lienzo.
 *
 * Se usan `<input type="range">` nativos estilizados con los tokens MD3, en lugar de
 * añadir un componente de slider: `web/components/ui` no tiene ninguno y el repo no
 * incorpora dependencias nuevas sin justificación (ADR-002).
 */

import { MaterialIcon } from "@/components/material-icon";
import type { WhiteboardTool } from "@/components/meet/whiteboard-canvas";

/** Paleta corta y distinguible, con el azul de marca como primera opción. */
const COLORS = [
  { value: "#3c59d5", label: "Azul" },
  { value: "#1f1f1f", label: "Negro" },
  { value: "#d93025", label: "Rojo" },
  { value: "#188038", label: "Verde" },
  { value: "#e37400", label: "Naranja" },
  { value: "#9334e6", label: "Violeta" },
] as const;

export type WhiteboardToolSettings = {
  tool: WhiteboardTool;
  color: string;
  width: number;
  opacity: number;
};

export function WhiteboardToolbar({
  settings,
  onChange,
  onUndo,
  onRedo,
  onClear,
  canUndo,
  canRedo,
  disabled,
}: {
  settings: WhiteboardToolSettings;
  onChange: (next: Partial<WhiteboardToolSettings>) => void;
  onUndo: () => void;
  onRedo: () => void;
  onClear: () => void;
  canUndo: boolean;
  canRedo: boolean;
  disabled: boolean;
}) {
  const isEraser = settings.tool === "eraser";

  return (
    <div className="flex flex-wrap items-center gap-1.5">
      {/* Herramientas */}
      <div
        role="group"
        aria-label="Herramientas"
        className="flex items-center gap-1 rounded-lg border border-outline-variant p-1"
      >
        <ToolButton
          active={!isEraser}
          label="Lápiz"
          icon="edit"
          onClick={() => onChange({ tool: "pen" })}
        />
        <ToolButton
          active={isEraser}
          label="Goma"
          icon="ink_eraser"
          onClick={() => onChange({ tool: "eraser" })}
        />
      </div>

      {/* Colores y grosor: solo tienen sentido con el lápiz. */}
      <div
        role="group"
        aria-label="Color y grosor"
        className={`flex items-center gap-2 rounded-lg border border-outline-variant p-1 pl-2 transition-opacity ${
          isEraser ? "pointer-events-none opacity-40" : ""
        }`}
      >
        <div className="flex items-center gap-1">
          {COLORS.map((swatch) => (
            <button
              key={swatch.value}
              type="button"
              aria-label={swatch.label}
              aria-pressed={settings.color === swatch.value}
              onClick={() => onChange({ color: swatch.value, tool: "pen" })}
              className={`h-5 w-5 rounded-full border-2 transition-transform hover:scale-110 ${
                settings.color === swatch.value
                  ? "border-on-surface"
                  : "border-transparent"
              }`}
              style={{ backgroundColor: swatch.value }}
            />
          ))}
        </div>

        <label className="flex items-center gap-1.5 text-label-sm text-on-surface-variant">
          <span className="sr-only">Grosor</span>
          <input
            type="range"
            min={1}
            max={20}
            step={1}
            value={settings.width}
            onChange={(event) => onChange({ width: Number(event.target.value) })}
            className="h-1 w-14 cursor-pointer accent-primary sm:w-20"
          />
          <span className="w-4 text-right font-numeric text-on-surface">{settings.width}</span>
        </label>

        <label className="flex items-center gap-1.5 text-label-sm text-on-surface-variant">
          <span className="sr-only">Opacidad</span>
          <input
            type="range"
            min={10}
            max={100}
            step={10}
            value={Math.round(settings.opacity * 100)}
            onChange={(event) => onChange({ opacity: Number(event.target.value) / 100 })}
            className="h-1 w-14 cursor-pointer accent-primary sm:w-20"
          />
          <span className="w-8 text-right font-numeric text-on-surface">
            {Math.round(settings.opacity * 100)}%
          </span>
        </label>
      </div>

      {/* Historial */}
      <div
        role="group"
        aria-label="Historial"
        className="flex items-center gap-1 rounded-lg border border-outline-variant p-1"
      >
        <ToolButton
          active={false}
          label="Deshacer"
          icon="undo"
          disabled={disabled || !canUndo}
          onClick={onUndo}
        />
        <ToolButton
          active={false}
          label="Rehacer"
          icon="redo"
          disabled={disabled || !canRedo}
          onClick={onRedo}
        />
        <ToolButton
          active={false}
          label="Limpiar"
          icon="delete_sweep"
          disabled={disabled}
          onClick={onClear}
        />
      </div>
    </div>
  );
}

function ToolButton({
  active,
  label,
  icon,
  disabled = false,
  onClick,
}: {
  active: boolean;
  label: string;
  icon: string;
  disabled?: boolean;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      title={label}
      aria-label={label}
      aria-pressed={active}
      disabled={disabled}
      onClick={onClick}
      className={`grid h-8 w-8 place-items-center rounded-md transition-colors disabled:opacity-35 ${
        active
          ? "bg-primary text-on-primary"
          : "text-on-surface-variant hover:bg-surface-container-high"
      }`}
    >
      <MaterialIcon name={icon} className="text-[18px]" />
    </button>
  );
}
