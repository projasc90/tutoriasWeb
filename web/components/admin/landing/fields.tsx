"use client";

/**
 * Controles reutilizables del editor de la landing.
 *
 * Son inputs nativos (sin primitivas nuevas) para que el editor no dependa del
 * design system más de lo necesario: solo tokens MD3 y `MaterialIcon`.
 */

import { MaterialIcon } from "@/components/material-icon";
import { LANDING_ROUTE_GROUPS, isSuggestedRoute } from "@/lib/landing/routes";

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
  multiline = false,
  maxLength,
}: {
  label: string;
  values: string[];
  onChange: (values: string[]) => void;
  max: number;
  placeholder?: string;
  /** Cada elemento es un párrafo (textarea) en vez de una etiqueta corta. */
  multiline?: boolean;
  maxLength?: number;
}) {
  const update = (index: number, value: string) =>
    onChange(values.map((v, i) => (i === index ? value : v)));

  const remove = (index: number) => onChange(values.filter((_, i) => i !== index));

  const inputClasses =
    "flex-1 rounded-lg border border-outline bg-surface-container-lowest px-3 py-1.5 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none";

  return (
    <div className="flex flex-col gap-2">
      <span className="text-label-md font-semibold text-on-surface">
        {label}{" "}
        <span className="font-normal text-on-surface-variant">({values.length}/{max})</span>
      </span>
      {values.map((value, index) => (
        <div key={index} className={multiline ? "flex items-start gap-2" : "flex items-center gap-2"}>
          {multiline ? (
            <textarea
              value={value}
              onChange={(e) => update(index, e.target.value)}
              maxLength={maxLength}
              placeholder={placeholder}
              rows={3}
              aria-label={`${label} ${index + 1}`}
              className={`${inputClasses} resize-y`}
            />
          ) : (
            <input
              type="text"
              value={value}
              onChange={(e) => update(index, e.target.value)}
              maxLength={maxLength}
              placeholder={placeholder}
              aria-label={`${label} ${index + 1}`}
              className={inputClasses}
            />
          )}
          <div className="flex shrink-0 flex-col gap-1">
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

/** Valor del desplegable cuando el destino no es ninguna ruta sugerida. */
const CUSTOM_HREF = "__custom__";

/**
 * Campo de destino de un enlace: desplegable con las rutas internas y anclas
 * reales del sitio, más la opción «Otra ruta o URL» que abre el texto libre.
 *
 * El Admin no conoce los slugs, así que se le sugieren; pero un enlace externo
 * (`https://…`) sigue siendo válido y el validador del backend lo acepta.
 */
export function HrefField({
  label,
  value,
  onChange,
  hint,
  allowEmpty = true,
}: {
  label: string;
  value: string | null;
  onChange: (href: string | null) => void;
  hint?: string;
  /** Permite dejar el destino vacío (texto no clicable). */
  allowEmpty?: boolean;
}) {
  const id = `href-${label.replace(/\s+/g, "-").toLowerCase()}`;
  const suggested = isSuggestedRoute(value);
  const showCustom = !suggested && (value !== null || !allowEmpty && value === null);

  const handleSelect = (next: string) => {
    if (next === CUSTOM_HREF) {
      // Al pasar a texto libre se parte de un valor vacío para no arrastrar
      // una ruta sugerida que el Admin acaba de descartar.
      if (suggested) onChange("");
      return;
    }
    onChange(next === "" ? null : next);
  };

  return (
    <div className="flex flex-col gap-1">
      <label htmlFor={id} className="text-label-md font-semibold text-on-surface">
        {label}
      </label>
      <select
        id={id}
        value={showCustom ? CUSTOM_HREF : (value ?? "")}
        onChange={(e) => handleSelect(e.target.value)}
        className="w-full rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
      >
        {allowEmpty ? <option value="">— Sin destino (solo texto) —</option> : null}
        {LANDING_ROUTE_GROUPS.map(({ group, options }) => (
          <optgroup key={group} label={group}>
            {options.map((option) => (
              <option key={option.href} value={option.href}>
                {option.label}
              </option>
            ))}
          </optgroup>
        ))}
        <option value={CUSTOM_HREF}>Otra ruta o URL…</option>
      </select>

      {showCustom ? (
        <input
          type="text"
          value={value ?? ""}
          maxLength={300}
          placeholder="/tutores, #disciplinas o https://…"
          aria-label={`${label} (valor libre)`}
          onChange={(e) => onChange(e.target.value.trim() === "" ? null : e.target.value)}
          className="w-full rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
        />
      ) : null}

      <span className="text-label-sm text-on-surface-variant">
        {hint ?? "Ruta interna, ancla de la portada o URL https://…"}
      </span>
    </div>
  );
}

/** Interruptor de visibilidad (oculta sin borrar el contenido). */
export function ToggleField({
  label,
  description,
  checked,
  onChange,
}: {
  label: string;
  description?: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
}) {
  return (
    <div className="flex items-start justify-between gap-4 rounded-lg border border-outline-variant bg-surface-container-low p-3">
      <div className="min-w-0">
        <p className="text-label-md font-semibold text-on-surface">{label}</p>
        {description ? (
          <p className="mt-0.5 text-label-sm text-on-surface-variant">{description}</p>
        ) : null}
      </div>
      <button
        type="button"
        role="switch"
        aria-checked={checked}
        aria-label={label}
        onClick={() => onChange(!checked)}
        className={`relative h-6 w-11 shrink-0 rounded-full transition-colors ${
          checked ? "bg-primary" : "bg-surface-container-highest"
        }`}
      >
        <span
          className={`absolute top-0.5 h-5 w-5 rounded-full bg-surface-container-lowest shadow-sm transition-all ${
            checked ? "left-[1.375rem]" : "left-0.5"
          }`}
        />
      </button>
    </div>
  );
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
