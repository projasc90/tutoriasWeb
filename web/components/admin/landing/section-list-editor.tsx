"use client";

/**
 * Lista de secciones de la portada: visibilidad (interruptor) y orden
 * (flechas). El backend exige que estén las 10 claves exactamente una vez y
 * que el hero no se oculte, así que aquí solo se permite reordenar y ocultar
 * lo que es ocultable.
 */

import { MaterialIcon } from "@/components/material-icon";
import { LANDING_REQUIRED_SECTIONS, LANDING_SECTION_LABELS } from "@/lib/types/landing";
import type { LandingSection, LandingSectionKey } from "@/lib/types/landing";
import { IconButton, swap } from "./fields";

export function SectionListEditor({
  sections,
  onChange,
}: {
  sections: LandingSection[];
  onChange: (sections: LandingSection[]) => void;
}) {
  const toggle = (key: LandingSectionKey) =>
    onChange(sections.map((s) => (s.key === key ? { ...s, enabled: !s.enabled } : s)));

  return (
    <div className="flex flex-col gap-2">
      {sections.map((section, index) => {
        const required = LANDING_REQUIRED_SECTIONS.includes(section.key);
        return (
          <div
            key={section.key}
            className="flex items-center gap-3 rounded-lg border border-outline-variant bg-surface-container-lowest px-3 py-2"
          >
            <span className="w-5 text-right text-label-md font-bold text-on-surface-variant">
              {index + 1}
            </span>
            <span className="flex-1 text-body-md font-semibold text-on-surface">
              {LANDING_SECTION_LABELS[section.key]}
              {required ? (
                <span className="ml-2 text-label-sm font-normal text-on-surface-variant">
                  (obligatoria)
                </span>
              ) : null}
            </span>
            <IconButton
              icon="arrow_upward"
              label="Mover arriba"
              disabled={index === 0}
              onClick={() => onChange(swap(sections, index, index - 1))}
            />
            <IconButton
              icon="arrow_downward"
              label="Mover abajo"
              disabled={index === sections.length - 1}
              onClick={() => onChange(swap(sections, index, index + 1))}
            />
            <button
              type="button"
              onClick={() => toggle(section.key)}
              disabled={required}
              aria-pressed={section.enabled}
              aria-label={`${section.enabled ? "Ocultar" : "Mostrar"} ${LANDING_SECTION_LABELS[section.key]}`}
              className={`inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-label-md font-semibold transition-colors disabled:cursor-not-allowed disabled:opacity-60 ${
                section.enabled
                  ? "bg-primary-container text-on-primary-container"
                  : "bg-surface-container-high text-on-surface-variant"
              }`}
            >
              <MaterialIcon
                name={section.enabled ? "visibility" : "visibility_off"}
                className="text-[18px]"
              />
              {section.enabled ? "Visible" : "Oculta"}
            </button>
          </div>
        );
      })}
    </div>
  );
}
