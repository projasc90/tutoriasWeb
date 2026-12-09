"use client";

/**
 * Editor del bloque «Enfoque pedagógico» del perfil público: título propio,
 * hasta 3 pasos (título + descripción) y los dos interruptores de visibilidad
 * (metodología y reseñas). Validación espejo de `UpdateTutorProfileValidator`.
 *
 * El tutor puede ocultar el bloque sin borrar el texto: al volver a activarlo
 * reaparece tal cual (misma semántica que los enlaces ocultos del CMS).
 */

import { MaterialIcon } from "@/components/material-icon";
import { ToggleField } from "@/components/admin/landing/fields";
import { Field, inputClass } from "@/components/onboarding/shared";
import type { TutorApproachItem } from "@/lib/api";

/** Espejo de `ApproachItemsCodec` (backend). */
export const MAX_APPROACH_ITEMS = 3;
export const MAX_APPROACH_TITLE = 60;
export const MAX_APPROACH_DESCRIPTION = 240;

type Props = {
  title: string;
  items: TutorApproachItem[];
  hidden: boolean;
  reviewsHidden: boolean;
  onChange: (next: {
    approachTitle: string;
    approachItems: TutorApproachItem[];
    approachHidden: boolean;
    reviewsHidden: boolean;
  }) => void;
};

/** Rellena con 3 filas vacías para que el tutor vea los espacios disponibles. */
export function withEmptyApproachRows(items: TutorApproachItem[]): TutorApproachItem[] {
  const rows = items.slice(0, MAX_APPROACH_ITEMS);
  while (rows.length < MAX_APPROACH_ITEMS) rows.push({ title: "", description: "" });
  return rows;
}

export function ApproachEditor({
  title,
  items,
  hidden,
  reviewsHidden,
  onChange,
}: Props) {
  const rows = withEmptyApproachRows(items);

  const setRow = (index: number, patch: Partial<TutorApproachItem>) => {
    const next = rows.map((row, i) => (i === index ? { ...row, ...patch } : row));
    onChange({ approachTitle: title, approachItems: next, approachHidden: hidden, reviewsHidden });
  };

  return (
    <section className="flex flex-col gap-4">
      <header>
        <h3 className="flex items-center gap-2 text-title-md font-bold text-on-surface">
          <MaterialIcon name="psychology" className="text-[20px] text-primary" />
          Enfoque pedagógico
        </h3>
        <p className="mt-1 text-body-md text-on-surface-variant">
          Aparece en tu perfil público sobre tu biografía. Puedes ocultarlo sin
          perder lo que escribas.
        </p>
      </header>

      <Field
        label="Título del bloque"
        htmlFor="approach-title"
        hint="Si lo dejas vacío se usa «Enfoque Pedagógico & Metodología»."
      >
        <input
          id="approach-title"
          type="text"
          maxLength={120}
          placeholder="Ej. Método de resolución guiada"
          value={title}
          onChange={(e) =>
            onChange({
              approachTitle: e.target.value,
              approachItems: rows,
              approachHidden: hidden,
              reviewsHidden,
            })
          }
          className={inputClass}
        />
      </Field>

      <div className="space-y-3">
        {rows.map((row, index) => (
          <div key={index} className="space-y-2 rounded-lg border border-outline-variant bg-surface-container-low p-3">
            <div className="flex items-center gap-2">
              <span className="grid h-7 w-7 shrink-0 place-items-center rounded-lg bg-primary-fixed text-label-md font-bold text-primary">
                {index + 1}
              </span>
              <input
                type="text"
                aria-label={`Título del paso ${index + 1}`}
                maxLength={MAX_APPROACH_TITLE}
                placeholder="Título del paso (ej. Diagnóstico inicial)"
                value={row.title}
                onChange={(e) => setRow(index, { title: e.target.value })}
                className={inputClass}
              />
            </div>
            <textarea
              aria-label={`Descripción del paso ${index + 1}`}
              rows={2}
              maxLength={MAX_APPROACH_DESCRIPTION}
              placeholder="Describe cómo lo trabajas (opcional)."
              value={row.description}
              onChange={(e) => setRow(index, { description: e.target.value })}
              className={`${inputClass} resize-y`}
            />
          </div>
        ))}
        <p className="text-label-sm text-outline">
          Los pasos sin título no se publican. Máximo {MAX_APPROACH_ITEMS} pasos.
        </p>
      </div>

      <ToggleField
        label="Mostrar metodología en mi perfil"
        description="Al desactivarlo, tus estudiantes solo verán tu biografía."
        checked={!hidden}
        onChange={(visible) =>
          onChange({ approachTitle: title, approachItems: rows, approachHidden: !visible, reviewsHidden })
        }
      />

      <ToggleField
        label="Mostrar reseñas de estudiantes"
        description="Tu calificación sigue visible en la cabecera; esto solo oculta la lista de reseñas."
        checked={!reviewsHidden}
        onChange={(visible) =>
          onChange({ approachTitle: title, approachItems: rows, approachHidden: hidden, reviewsHidden: !visible })
        }
      />
    </section>
  );
}
