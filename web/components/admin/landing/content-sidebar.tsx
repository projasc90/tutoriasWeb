"use client";

/**
 * Menú lateral del editor de contenido: una sola lista plana.
 *
 * Arriba, las 10 secciones de la portada en su orden real: el número es la
 * posición en la página, las flechas la reordenan y el interruptor la oculta
 * (el hero no se puede ocultar). Debajo, separadas por un divisor, las dos
 * entradas globales que no son secciones de la portada: la página de
 * postulación y el chrome compartido (menú + pie).
 *
 * El componente es controlado: la selección y el orden viven en la página para
 * que el formulario de la derecha y la barra de guardar compartan un único
 * estado del documento.
 */

import { MaterialIcon } from "@/components/material-icon";
import { IconButton, swap } from "@/components/admin/landing/fields";
import {
  LANDING_REQUIRED_SECTIONS,
  LANDING_SECTION_LABELS,
} from "@/lib/types/landing";
import type { LandingSection, LandingSectionKey } from "@/lib/types/landing";

/** Entrada seleccionable del editor: sección de portada o bloque global. */
export type ContentEntryKey =
  | LandingSectionKey
  | "postular"
  | "terms"
  | "privacy"
  | "help"
  | "chrome";

/** Bloques globales: no son secciones de la portada, así que no se ordenan. */
const GLOBAL_ENTRIES: {
  key: Extract<ContentEntryKey, "postular" | "terms" | "privacy" | "help" | "chrome">;
  label: string;
  icon: string;
}[] = [
  { key: "postular", label: "Página Postular", icon: "person_add" },
  { key: "terms", label: "Términos y condiciones", icon: "gavel" },
  { key: "privacy", label: "Política de privacidad", icon: "shield" },
  { key: "help", label: "Preguntas frecuentes", icon: "help" },
  { key: "chrome", label: "Menú y pie de página", icon: "view_quilt" },
];

export function ContentSidebar({
  sections,
  activeEntry,
  onSelect,
  onSectionsChange,
}: {
  sections: LandingSection[];
  activeEntry: ContentEntryKey;
  onSelect: (entry: ContentEntryKey) => void;
  onSectionsChange: (sections: LandingSection[]) => void;
}) {
  const toggle = (key: LandingSectionKey) =>
    onSectionsChange(
      sections.map((section) =>
        section.key === key ? { ...section, enabled: !section.enabled } : section,
      ),
    );

  return (
    <nav
      aria-label="Secciones del contenido"
      className="flex flex-col gap-1 lg:sticky lg:top-24 lg:max-h-[calc(100vh-8rem)] lg:overflow-y-auto lg:pr-1"
    >
      <p className="px-2 pb-1 text-label-sm font-bold uppercase tracking-wider text-on-surface-variant">
        Página de inicio
      </p>

      {sections.map((section, index) => {
        const active = activeEntry === section.key;
        const required = LANDING_REQUIRED_SECTIONS.includes(section.key);
        return (
          <div
            key={section.key}
            className={`flex items-center gap-1 rounded-lg pr-1 transition-colors ${
              active ? "bg-primary-container text-on-primary-container" : "hover:bg-surface-container-low"
            }`}
          >
            <button
              type="button"
              onClick={() => onSelect(section.key)}
              aria-current={active ? "true" : undefined}
              className="flex min-w-0 flex-1 items-center gap-2 rounded-lg px-2 py-2 text-left"
            >
              <span
                className={`w-4 shrink-0 text-right text-label-sm font-bold ${
                  active ? "text-on-primary-container" : "text-on-surface-variant"
                }`}
              >
                {index + 1}
              </span>
              <span
                className={`truncate text-label-md ${
                  active ? "font-bold" : "font-semibold text-on-surface"
                } ${section.enabled ? "" : "line-through opacity-60"}`}
              >
                {LANDING_SECTION_LABELS[section.key]}
              </span>
            </button>

            <IconButton
              icon="arrow_upward"
              label={`Mover ${LANDING_SECTION_LABELS[section.key]} arriba`}
              disabled={index === 0}
              onClick={() => onSectionsChange(swap(sections, index, index - 1))}
            />
            <IconButton
              icon="arrow_downward"
              label={`Mover ${LANDING_SECTION_LABELS[section.key]} abajo`}
              disabled={index === sections.length - 1}
              onClick={() => onSectionsChange(swap(sections, index, index + 1))}
            />
            <IconButton
              icon={section.enabled ? "visibility" : "visibility_off"}
              label={`${section.enabled ? "Ocultar" : "Mostrar"} ${LANDING_SECTION_LABELS[section.key]}`}
              disabled={required}
              onClick={() => toggle(section.key)}
            />
          </div>
        );
      })}

      <div className="my-2 border-t border-outline-variant" />

      <p className="px-2 pb-1 text-label-sm font-bold uppercase tracking-wider text-on-surface-variant">
        Global
      </p>

      {GLOBAL_ENTRIES.map((entry) => {
        const active = activeEntry === entry.key;
        return (
          <button
            key={entry.key}
            type="button"
            onClick={() => onSelect(entry.key)}
            aria-current={active ? "true" : undefined}
            className={`flex items-center gap-2 rounded-lg px-2 py-2 text-left transition-colors ${
              active
                ? "bg-primary-container text-on-primary-container"
                : "text-on-surface hover:bg-surface-container-low"
            }`}
          >
            <MaterialIcon
              name={entry.icon}
              className={`text-[18px] ${active ? "" : "text-on-surface-variant"}`}
            />
            <span className={`text-label-md ${active ? "font-bold" : "font-semibold"}`}>
              {entry.label}
            </span>
          </button>
        );
      })}
    </nav>
  );
}
