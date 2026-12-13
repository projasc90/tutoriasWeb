/**
 * Helpers de presentación de las páginas legales.
 *
 * La fecha la sella el servidor (solo cambia cuando esa página se edita). Se
 * formatea en español de Costa Rica y sin hora: un documento legal se fecha por
 * día, no por minuto.
 */

/** ISO UTC → «6 de diciembre de 2026». Vacío o inválido → «sin fecha registrada». */
export function formatLegalDate(iso: string | null | undefined): string {
  if (!iso) return "sin fecha registrada";

  const date = new Date(iso);
  if (Number.isNaN(date.getTime()) || date.getUTCFullYear() <= 1) {
    return "sin fecha registrada";
  }

  return new Intl.DateTimeFormat("es-CR", {
    timeZone: "America/Costa_Rica",
    day: "numeric",
    month: "long",
    year: "numeric",
  }).format(date);
}
