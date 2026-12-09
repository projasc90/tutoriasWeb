"use client";

/**
 * Tarjeta de búsqueda del hero. Es la puerta de entrada al directorio: al
 * enviar, lleva a `search.submitHref` (normalmente `/tutores`) **con los
 * criterios que el usuario escribió**, para que `/tutores` arranque filtrado.
 *
 * Antes el formulario no tenía `name` ni estado, el `onSubmit` era un
 * `preventDefault()` y el CTA era un `<Link>` fijo: escribir una materia y pulsar
 * «Buscar» abría el directorio sin filtros.
 *
 * Notas de contrato:
 * - El select de «Nivel» se eliminó: `Tutor` no tiene nivel y el backend no
 *   filtra por él, así que era un control que mentía (GOTCHA-053). El CMS aún
 *   guarda `levelLabel`/`levelOptions` (documentos antiguos) pero no se pintan.
 * - Los valores de disponibilidad del CMS («Hoy mismo») se normalizan al
 *   vocabulario del backend («Hoy») con `normalizeAvailability`.
 */

import { useRouter } from "next/navigation";

import { MaterialIcon } from "@/components/material-icon";
import { normalizeAvailability } from "@/lib/tutores/search-params";
import type { LandingHeroSearch } from "@/lib/types/landing";

export function HeroSearchCard({ search }: { search: LandingHeroSearch }) {
  const router = useRouter();

  /**
   * Construye el destino respetando el `submitHref` que configuró el Admin:
   * conserva su query y su hash, y añade los criterios de este buscador.
   * Si el destino no es `/tutores`, igual se navega (el Admin pudo apuntarlo a
   * otra ruta), pero solo se añaden parámetros cuando el destino los entiende.
   */
  const buildHref = (form: HTMLFormElement): string => {
    const data = new FormData(form);
    const subject = String(data.get("query") ?? "").trim();
    const availabilityRaw = String(data.get("availability") ?? "");
    const availability = normalizeAvailability(availabilityRaw);

    const [rawPath, rawHash] = search.submitHref.split("#");
    const [path, rawQuery] = rawPath.split("?");
    const params = new URLSearchParams(rawQuery ?? "");

    // Solo se añaden criterios si el destino es el directorio (o una ruta que
    // cuelgue de él). Así un submitHref externo no recibe parámetros ajenos.
    const targetsDirectory = path.startsWith("/tutores");
    if (targetsDirectory) {
      // La materia por defecto del CMS no es un filtro elegido por el usuario:
      // solo se envía si difiere del valor inicial del campo.
      if (subject && subject !== search.subjectDefault.trim()) {
        params.set("query", subject);
      } else {
        params.delete("query");
      }

      if (availability && availability !== normalizeAvailability(search.availabilityOptions[0])) {
        params.set("availability", availability);
      } else {
        params.delete("availability");
      }
    }

    const query = params.toString();
    return `${path}${query ? `?${query}` : ""}${rawHash ? `#${rawHash}` : ""}`;
  };

  const submit = (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    router.push(buildHref(e.currentTarget));
  };

  /** Los chips de materias frecuentes son atajos: filtran y navegan. */
  const searchTag = (tag: string) => {
    const [rawPath, rawHash] = search.submitHref.split("#");
    const [path, rawQuery] = rawPath.split("?");
    const params = new URLSearchParams(rawQuery ?? "");
    params.set("query", tag);
    router.push(`${path}?${params.toString()}${rawHash ? `#${rawHash}` : ""}`);
  };

  return (
    <div
      id="buscador"
      className="mb-6 w-full scroll-mt-24 rounded-xl bg-surface-container-lowest p-4 sm:p-6 shadow-elev-lg"
    >
      <form className="flex flex-col gap-4" onSubmit={submit}>
        <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
          <FieldGroup label={search.subjectLabel} className="md:col-span-2">
            <div className="relative flex items-center">
              <MaterialIcon
                name="search"
                className="absolute left-3.5 text-primary text-[20px] pointer-events-none"
              />
              <input
                type="text"
                name="query"
                defaultValue={search.subjectDefault}
                placeholder={search.subjectPlaceholder}
                aria-label={search.subjectLabel}
                className="w-full rounded-lg bg-surface-container-low py-2.5 pl-10 pr-4 text-on-surface placeholder:text-outline focus:bg-surface-container-lowest focus:outline-none transition-all text-sm"
              />
            </div>
          </FieldGroup>
          <FieldGroup label={search.availabilityLabel}>
            <Select
              label={search.availabilityLabel}
              name="availability"
              options={search.availabilityOptions}
            />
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
                onClick={() => searchTag(tag)}
                className="rounded-full bg-surface-container px-2.5 py-1 text-label-sm text-on-surface-variant hover:bg-primary-fixed hover:text-primary transition-colors"
              >
                {tag}
              </button>
            ))}
          </div>
          <button
            type="submit"
            className="inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-lg bg-primary px-6 py-3 text-title-md font-semibold text-on-primary hover:bg-on-primary-fixed-variant transition-all shadow-primary-glow"
          >
            <span>{search.submitLabel}</span>
            <MaterialIcon name="arrow_forward" className="text-[18px]" />
          </button>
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

function Select({
  label,
  name,
  options,
}: {
  label: string;
  name: string;
  options: string[];
}) {
  return (
    <div className="relative flex items-center">
      <select
        aria-label={label}
        name={name}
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
