/**
 * Utilidades de los centros educativos del tutor.
 *
 * El contrato expone `institutions` (lista de hasta 5) y `institution` (el
 * primer elemento) por compatibilidad con clientes anteriores. Aquí se
 * concentra la lectura para no repetir el fallback en cada componente.
 */

/** Lista de instituciones normalizada a partir de una respuesta del API. */
export function tutorInstitutions(tutor: {
  institution?: string | null;
  institutions?: string[] | null;
}): string[] {
  if (tutor.institutions && tutor.institutions.length > 0) return tutor.institutions;
  return tutor.institution ? [tutor.institution] : [];
}

/** Texto unido para mostrar en tarjetas, encabezados y metadatos. */
export function formatInstitutions(
  tutor: { institution?: string | null; institutions?: string[] | null },
  separator = " · ",
): string {
  return tutorInstitutions(tutor).join(separator);
}
