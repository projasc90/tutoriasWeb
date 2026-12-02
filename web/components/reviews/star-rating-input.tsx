"use client";

/**
 * Selector de estrellas accesible (1-5).
 *
 * Implementado con radios nativos ocultos + etiquetas: el teclado y los
 * lectores de pantalla funcionan sin JS adicional.
 */

import { MaterialIcon } from "@/components/material-icon";

const STARS = [1, 2, 3, 4, 5];

export function StarRatingInput({
  value,
  onChange,
  disabled = false,
}: {
  value: number;
  onChange: (value: number) => void;
  disabled?: boolean;
}) {
  return (
    <fieldset className="flex flex-col gap-1.5" disabled={disabled}>
      <legend className="mb-1 text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
        Calificación
      </legend>
      <div className="flex items-center gap-1">
        {STARS.map((star) => (
          <label
            key={star}
            className={`cursor-pointer rounded p-0.5 transition-transform hover:scale-110 ${
              disabled ? "cursor-not-allowed opacity-60" : ""
            }`}
            title={`${star} ${star === 1 ? "estrella" : "estrellas"}`}
          >
            <input
              type="radio"
              name="review-stars"
              value={star}
              checked={value === star}
              onChange={() => onChange(star)}
              className="sr-only"
              aria-label={`${star} de 5 estrellas`}
            />
            <MaterialIcon
              name="star"
              filled={star <= value}
              className={`text-[28px] ${
                star <= value ? "text-tertiary" : "text-outline-variant"
              }`}
            />
          </label>
        ))}
        <span className="ml-2 text-label-md font-semibold text-on-surface-variant" aria-live="polite">
          {value > 0 ? `${value}/5` : "Selecciona"}
        </span>
      </div>
    </fieldset>
  );
}
