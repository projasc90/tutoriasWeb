/**
 * Mapa de tonos del contenido editable de la landing.
 *
 * En la BD se guarda una **clave** (`primary`, `tertiaryFixed`…), nunca una
 * clase de Tailwind: si se guardaran clases, cualquiera con acceso al panel
 * podría inyectar estilos arbitrarios y Tailwind no las generaría (el JIT solo
 * ve clases literales en el código). Aquí se traducen a clases literales.
 */

import type { LandingInstitution, LandingTestimonial } from "@/lib/types/landing";

/** Paleta para el texto/siglas de las instituciones de la franja de confianza. */
const INSTITUTION_TONES: Record<string, string> = {
  primary: "text-primary",
  primaryContainer: "text-primary-container",
  secondary: "text-secondary",
  tertiary: "text-tertiary",
  onSurface: "text-on-surface",
  error: "text-error",
};

/** Paleta para el avatar (fondo + texto) de los testimonios. */
const TESTIMONIAL_TONES: Record<string, string> = {
  primaryFixed: "bg-primary-fixed text-primary",
  surfaceContainer: "bg-surface-container text-on-surface",
  secondaryFixed: "bg-secondary-fixed text-on-secondary-fixed",
  tertiaryFixed: "bg-tertiary-fixed text-on-tertiary-fixed",
  primary: "bg-primary text-on-primary",
  secondary: "bg-secondary text-on-secondary",
  tertiary: "bg-tertiary text-on-tertiary",
  error: "bg-error-container text-on-error-container",
};

/** Clases del texto de la sigla de una institución (fallback: color principal). */
export function institutionToneClass(institution: LandingInstitution): string {
  return INSTITUTION_TONES[institution.tone] ?? INSTITUTION_TONES.primary;
}

/** Clases del avatar de un testimonio (fallback: superficie neutra). */
export function testimonialToneClass(testimonial: LandingTestimonial): string {
  return TESTIMONIAL_TONES[testimonial.tone] ?? TESTIMONIAL_TONES.surfaceContainer;
}

/** Opciones que ofrece el editor del Admin (clave + etiqueta en español). */
export const INSTITUTION_TONE_OPTIONS = [
  { value: "primary", label: "Primario" },
  { value: "primaryContainer", label: "Primario claro" },
  { value: "secondary", label: "Secundario" },
  { value: "tertiary", label: "Terciario" },
  { value: "onSurface", label: "Texto principal" },
  { value: "error", label: "Error" },
] as const;

/** Opciones de tono de avatar para testimonios. */
export const TESTIMONIAL_TONE_OPTIONS = [
  { value: "primaryFixed", label: "Primario fijo" },
  { value: "surfaceContainer", label: "Gris neutro" },
  { value: "secondaryFixed", label: "Secundario fijo" },
  { value: "tertiaryFixed", label: "Terciario fijo" },
  { value: "primary", label: "Primario sólido" },
  { value: "secondary", label: "Secundario sólido" },
  { value: "tertiary", label: "Terciario sólido" },
  { value: "error", label: "Alerta" },
] as const;
