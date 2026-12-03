"use client";

/**
 * Selector de iconos de Material Symbols. Solo ofrece el catálogo permitido
 * (espejo de la whitelist del backend), así que el Admin no puede guardar un
 * nombre que no renderice.
 */

import { useState } from "react";

import { MaterialIcon } from "@/components/material-icon";
import { LANDING_ICON_OPTIONS } from "@/lib/landing/icons";

export function IconPicker({
  value,
  onChange,
  allowEmpty = true,
  label = "Icono",
}: {
  value: string | null;
  onChange: (value: string | null) => void;
  allowEmpty?: boolean;
  label?: string;
}) {
  const [open, setOpen] = useState(false);
  const selected = LANDING_ICON_OPTIONS.find((option) => option.value === value);

  return (
    <div className="flex flex-col gap-1.5">
      <span className="text-label-md font-semibold text-on-surface">{label}</span>
      <div className="flex flex-wrap items-center gap-2">
        <button
          type="button"
          onClick={() => setOpen((v) => !v)}
          aria-expanded={open}
          className="inline-flex items-center gap-2 rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface hover:bg-surface-container-low"
        >
          <MaterialIcon name={value ?? "block"} className="text-[20px] text-primary" />
          <span>{selected?.label ?? (value ? value : "Sin icono")}</span>
          <MaterialIcon name={open ? "expand_less" : "expand_more"} className="text-[18px]" />
        </button>
        {allowEmpty && value ? (
          <button
            type="button"
            onClick={() => {
              onChange(null);
              setOpen(false);
            }}
            className="inline-flex items-center gap-1 rounded-lg px-2 py-1 text-label-md text-on-surface-variant hover:bg-surface-container-high"
          >
            <MaterialIcon name="close" className="text-[16px]" />
            Quitar
          </button>
        ) : null}
      </div>
      {open ? (
        <div className="grid max-h-64 grid-cols-[repeat(auto-fill,minmax(3rem,1fr))] gap-1 overflow-y-auto rounded-lg border border-outline-variant bg-surface-container-low p-2">
          {LANDING_ICON_OPTIONS.map((option) => (
            <button
              key={option.value}
              type="button"
              title={option.label}
              aria-label={option.label}
              aria-pressed={option.value === value}
              onClick={() => {
                onChange(option.value);
                setOpen(false);
              }}
              className={`grid aspect-square place-items-center rounded-md text-on-surface-variant hover:bg-primary-fixed hover:text-primary ${
                option.value === value ? "bg-primary-container text-on-primary" : ""
              }`}
            >
              <MaterialIcon name={option.value} className="text-[22px]" />
            </button>
          ))}
        </div>
      ) : null}
    </div>
  );
}

/** Select simple para tonos (claves cerradas) y variantes. */
export function KeySelect<T extends string>({
  label,
  value,
  options,
  onChange,
}: {
  label: string;
  value: T;
  options: readonly { value: T; label: string }[];
  onChange: (value: T) => void;
}) {
  return (
    <label className="flex flex-col gap-1">
      <span className="text-label-md font-semibold text-on-surface">{label}</span>
      <select
        value={value}
        onChange={(e) => onChange(e.target.value as T)}
        className="w-full appearance-none rounded-lg border border-outline bg-surface-container-lowest px-3 py-2 text-body-md text-on-surface focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"
      >
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </label>
  );
}
