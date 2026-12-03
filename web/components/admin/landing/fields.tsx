"use client";

/**
 * Controles reutilizables del editor de la landing.
 *
 * Son inputs nativos (sin primitivas nuevas) para que el editor no dependa del
 * design system más de lo necesario: solo tokens MD3 y `MaterialIcon`.
 */

import { MaterialIcon } from "@/components/material-icon";

export function TextField({
  label,
  value,
  onChange,
  maxLength,
  multiline = false,
  placeholder,
  hint,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  maxLength?: number;
  multiline?: boolean;
  placeholder?: string;
  hint?: string;
}) {
  const id = `field-${label.replace(/\s+/g, "-").toLowerCase()}`;

  return (
    <label htmlFor={id} className="flex flex-col gap-1">
      <span className="text-label-md font-semibold text-on-surface">
        {label}
        {maxLength ? (
          <span className="ml-1 font-normal text-on-surface-variant">
            ({value.length}/{maxLength})
          </span>
        ) : null}
      </span>
      {multiline ? (
        <textarea
          id={id}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          maxLength={maxLength}
          placeholder={placeholder}
          rows={3}
          className="w-full resize-y rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
        />
      ) : (
        <input
          id={id}
          type="text"
          value={value}
          onChange={(e) => onChange(e.target.value)}
          maxLength={maxLength}
          placeholder={placeholder}
          className="w-full rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
        />
      )}
      {hint ? <span className="text-label-sm text-on-surface-variant">{hint}</span> : null}
    </label>
  );
}

/** Lista simple de textos (tags, ventajas, opciones de un select). */
export function StringListField({
  label,
  values,
  onChange,
  max,
  placeholder,
}: {
  label: string;
  values: string[];
  onChange: (values: string[]) => void;
  max: number;
  placeholder?: string;
}) {
  const update = (index: number, value: string) =>
    onChange(values.map((v, i) => (i === index ? value : v)));

  const remove = (index: number) => onChange(values.filter((_, i) => i !== index));

  return (
    <div className="flex flex-col gap-2">
      <span className="text-label-md font-semibold text-on-surface">
        {label}{" "}
        <span className="font-normal text-on-surface-variant">({values.length}/{max})</span>
      </span>
      {values.map((value, index) => (
        <div key={index} className="flex items-center gap-2">
          <input
            type="text"
            value={value}
            onChange={(e) => update(index, e.target.value)}
            placeholder={placeholder}
            aria-label={`${label} ${index + 1}`}
            className="flex-1 rounded-lg border border-outline bg-surface-container-lowest px-3 py-1.5 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
          />
          <IconButton
            icon="arrow_upward"
            label={`Subir ${label} ${index + 1}`}
            disabled={index === 0}
            onClick={() => onChange(swap(values, index, index - 1))}
          />
          <IconButton
            icon="arrow_downward"
            label={`Bajar ${label} ${index + 1}`}
            disabled={index === values.length - 1}
            onClick={() => onChange(swap(values, index, index + 1))}
          />
          <IconButton
            icon="delete"
            label={`Quitar ${label} ${index + 1}`}
            onClick={() => remove(index)}
          />
        </div>
      ))}
      {values.length < max ? (
        <button
          type="button"
          onClick={() => onChange([...values, ""])}
          className="inline-flex w-fit items-center gap-1 rounded-lg px-2.5 py-1.5 text-label-md font-semibold text-primary hover:bg-surface-container-low"
        >
          <MaterialIcon name="add" className="text-[18px]" />
          Añadir
        </button>
      ) : null}
    </div>
  );
}

/**
 * Lista de objetos editables (instituciones, pilares, tarjetas, pasos…).
 * Cada ítem se pinta con `renderItem`, que recibe un `update` para aplicar
 * cambios parciales sin repetir el manejo de arrays en cada sección.
 */
export function ItemList<T>({
  title,
  items,
  onChange,
  createItem,
  max,
  addLabel,
  renderItem,
}: {
  title: string;
  items: T[];
  onChange: (items: T[]) => void;
  createItem: () => T;
  max: number;
  addLabel: string;
  renderItem: (
    item: T,
    update: (patch: Partial<T>) => void,
    index: number,
  ) => React.ReactNode;
}) {
  const updateAt = (index: number, patch: Partial<T>) =>
    onChange(items.map((item, i) => (i === index ? { ...item, ...patch } : item)));

  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <span className="text-label-md font-semibold text-on-surface">
          {title}{" "}
          <span className="font-normal text-on-surface-variant">
            ({items.length}/{max})
          </span>
        </span>
      </div>
      {items.map((item, index) => (
        <div key={index} className="rounded-lg border border-outline-variant bg-surface-container-low p-3">
          <div className="mb-3 flex items-center justify-end gap-1">
            <IconButton
              icon="arrow_upward"
              label="Mover arriba"
              disabled={index === 0}
              onClick={() => onChange(swap(items, index, index - 1))}
            />
            <IconButton
              icon="arrow_downward"
              label="Mover abajo"
              disabled={index === items.length - 1}
              onClick={() => onChange(swap(items, index, index + 1))}
            />
            <IconButton
              icon="delete"
              label="Quitar"
              onClick={() => onChange(items.filter((_, i) => i !== index))}
            />
          </div>
          <div className="flex flex-col gap-3">
            {renderItem(item, (patch) => updateAt(index, patch), index)}
          </div>
        </div>
      ))}
      {items.length < max ? (
        <button
          type="button"
          onClick={() => onChange([...items, createItem()])}
          className="inline-flex w-fit items-center gap-1 rounded-lg px-2.5 py-1.5 text-label-md font-semibold text-primary hover:bg-surface-container-low"
        >
          <MaterialIcon name="add" className="text-[18px]" />
          {addLabel}
        </button>
      ) : null}
    </div>
  );
}

export function IconButton({
  icon,
  label,
  onClick,
  disabled = false,
}: {
  icon: string;
  label: string;
  onClick: () => void;
  disabled?: boolean;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      title={label}
      className="grid h-7 w-7 place-items-center rounded-md text-on-surface-variant hover:bg-surface-container-high hover:text-on-surface disabled:cursor-not-allowed disabled:opacity-30"
    >
      <MaterialIcon name={icon} className="text-[18px]" />
    </button>
  );
}

/** Intercambia dos posiciones sin mutar el array original. */
export function swap<T>(items: T[], from: number, to: number): T[] {
  const copy = [...items];
  const [item] = copy.splice(from, 1);
  copy.splice(to, 0, item);
  return copy;
}

/** Tarjeta con título para agrupar un bloque del editor. */
export function EditorCard({
  title,
  description,
  children,
}: {
  title: string;
  description?: string;
  children: React.ReactNode;
}) {
  return (
    <section className="flex flex-col gap-4 rounded-xl bg-surface-container-lowest p-5 shadow-sm">
      <header>
        <h2 className="text-title-md font-bold text-on-surface">{title}</h2>
        {description ? (
          <p className="mt-0.5 text-body-md text-on-surface-variant">{description}</p>
        ) : null}
      </header>
      {children}
    </section>
  );
}
