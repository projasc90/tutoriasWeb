"use client";

/**
 * Tarjeta de búsqueda del hero. Necesita ser client component por el
 * `onSubmit` del formulario y los selects controlados por el navegador; el
 * resto del hero es estático y se renderiza en el servidor.
 */

import Link from "next/link";

import { MaterialIcon } from "@/components/material-icon";
import type { LandingHeroSearch } from "@/lib/types/landing";

export function HeroSearchCard({ search }: { search: LandingHeroSearch }) {
  return (
    <div
      id="buscador"
      className="mb-6 w-full scroll-mt-24 rounded-xl bg-surface-container-lowest p-4 sm:p-6 shadow-elev-lg"
    >
      <form className="flex flex-col gap-4" onSubmit={(e) => e.preventDefault()}>
        <div className="grid grid-cols-1 gap-3 md:grid-cols-12">
          <FieldGroup label={search.subjectLabel} className="md:col-span-6">
            <div className="relative flex items-center">
              <MaterialIcon
                name="search"
                className="absolute left-3.5 text-primary text-[20px] pointer-events-none"
              />
              <input
                type="text"
                defaultValue={search.subjectDefault}
                placeholder={search.subjectPlaceholder}
                aria-label={search.subjectLabel}
                className="w-full rounded-lg bg-surface-container-low py-2.5 pl-10 pr-4 text-on-surface placeholder:text-outline focus:bg-surface-container-lowest focus:outline-none transition-all text-sm"
              />
            </div>
          </FieldGroup>
          <FieldGroup label={search.levelLabel} className="md:col-span-3">
            <Select label={search.levelLabel} options={search.levelOptions} />
          </FieldGroup>
          <FieldGroup label={search.availabilityLabel} className="md:col-span-3">
            <Select label={search.availabilityLabel} options={search.availabilityOptions} />
          </FieldGroup>
        </div>
        <div className="flex flex-col items-stretch justify-between gap-3 pt-2 sm:flex-row sm:items-center">
          <div className="flex flex-wrap items-center gap-1.5">
            <span className="text-label-sm text-outline mr-1 uppercase tracking-wider">
              {search.frequentLabel}
            </span>
            {search.frequentTags.map((tag) => (
              <button
                key={tag}
                type="button"
                className="rounded-full bg-surface-container px-2.5 py-1 text-label-sm text-on-surface-variant hover:bg-primary-fixed hover:text-primary transition-colors"
              >
                {tag}
              </button>
            ))}
          </div>
          <Link
            href={search.submitHref}
            className="inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-lg bg-primary px-6 py-3 text-title-md font-semibold text-on-primary hover:bg-on-primary-fixed-variant transition-all shadow-primary-glow"
          >
            <span>{search.submitLabel}</span>
            <MaterialIcon name="arrow_forward" className="text-[18px]" />
          </Link>
        </div>
      </form>
    </div>
  );
}

function FieldGroup({
  label,
  className,
  children,
}: {
  label: string;
  className?: string;
  children: React.ReactNode;
}) {
  return (
    <div className={className}>
      <label className="flex flex-col gap-1.5">
        <span className="text-label-sm text-on-surface-variant uppercase tracking-wider font-semibold">
          {label}
        </span>
        {children}
      </label>
    </div>
  );
}

function Select({ label, options }: { label: string; options: string[] }) {
  return (
    <div className="relative flex items-center">
      <select
        aria-label={label}
        defaultValue={options[0]}
        className="w-full appearance-none rounded-lg bg-surface-container-low py-2.5 pl-3 pr-8 text-on-surface focus:bg-surface-container-lowest focus:outline-none transition-all text-sm"
      >
        {options.map((opt) => (
          <option key={opt} value={opt}>
            {opt}
          </option>
        ))}
      </select>
      <MaterialIcon
        name="expand_more"
        className="absolute right-3 text-on-surface-variant text-[18px] pointer-events-none"
      />
    </div>
  );
}
