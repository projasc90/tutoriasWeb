"use client";

/**
 * Selector múltiple de centros educativos (máximo 5).
 *
 * Las opciones salen de `lib/data/institutions.ts`, la misma fuente que usaba
 * el select de un solo valor. Un tutor puede declarar colegio y/o universidad.
 */

import { MaterialIcon } from "@/components/material-icon";
import { INSTITUTION_GROUPS, institutionsByGroup } from "@/lib/data/institutions";

export const MAX_INSTITUTIONS = 5;

export function InstitutionMultiSelect({
  id,
  label = "Centros educativos",
  value,
  onChange,
  error,
  disabled = false,
  emptyChip = "Ningún centro seleccionado",
  hint = "Selecciona al menos uno. Puedes añadir hasta 5 (colegio y universidad).",
}: {
  id: string;
  label?: string;
  value: string[];
  onChange: (next: string[]) => void;
  error?: string;
  disabled?: boolean;
  emptyChip?: string;
  hint?: string;
}) {
  const toggle = (option: string) => {
    if (disabled) return;
    if (value.includes(option)) {
      onChange(value.filter((item) => item !== option));
      return;
    }
    if (value.length >= MAX_INSTITUTIONS) return;
    onChange([...value, option]);
  };

  return (
    <div className="flex flex-col gap-1.5">
      <span className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
        {label}
      </span>

      {value.length > 0 ? (
        <div className="flex flex-wrap gap-2" aria-label="Centros seleccionados">
          {value.map((item) => (
            <span
              key={item}
              className="inline-flex items-center gap-1.5 rounded-full bg-primary-container/15 px-3 py-1.5 text-label-md font-semibold text-primary"
            >
              {item}
              <button
                type="button"
                disabled={disabled}
                onClick={() => toggle(item)}
                aria-label={`Quitar ${item}`}
                className="grid place-items-center rounded-full transition-colors hover:text-error disabled:opacity-50"
              >
                <MaterialIcon name="close" className="text-[14px]" />
              </button>
            </span>
          ))}
        </div>
      ) : (
        <p className="text-label-md text-outline">{emptyChip}</p>
      )}

      <div
        id={id}
        className="mt-1 flex flex-col gap-3 rounded-lg border border-outline-variant bg-surface-container-lowest p-3"
        role="group"
      >
        {INSTITUTION_GROUPS.map((group) => (
          <div key={group}>
            <p
              id={`${id}-${group}`}
              className="mb-1.5 text-label-sm font-semibold text-on-surface-variant"
            >
              {group}
            </p>
            <div className="flex flex-wrap gap-x-4 gap-y-1.5" aria-labelledby={`${id}-${group}`}>
              {institutionsByGroup(group).map((option) => {
                const checked = value.includes(option.value);
                const full = value.length >= MAX_INSTITUTIONS && !checked;
                return (
                  <label
                    key={option.value}
                    className={`flex items-center gap-2 text-body-md ${
                      full ? "cursor-not-allowed opacity-50" : "cursor-pointer"
                    }`}
                  >
                    <input
                      type="checkbox"
                      checked={checked}
                      disabled={disabled || full}
                      onChange={() => toggle(option.value)}
                      className="h-4 w-4 accent-primary"
                    />
                    <span className="text-on-surface">{option.value}</span>
                  </label>
                );
              })}
            </div>
          </div>
        ))}
      </div>

      <p className="text-label-sm text-outline">
        {value.length}/{MAX_INSTITUTIONS} · {hint}
      </p>
      {error ? (
        <p role="alert" className="text-label-md text-error">
          {error}
        </p>
      ) : null}
    </div>
  );
}
