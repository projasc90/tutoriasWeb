/**
 * Instituciones de procedencia de un tutor (colegio o universidad).
 *
 * Fuente única para el wizard de postulación, el perfil del tutor y el filtro
 * del directorio. Mantener una sola lista evita que los tres formularios se
 * desincronicen al agregar instituciones.
 */

export type InstitutionGroup = "Universidad" | "Colegio";

export type Institution = {
  value: string;
  group: InstitutionGroup;
};

export const INSTITUTIONS: Institution[] = [
  { value: "UCR", group: "Universidad" },
  { value: "TEC", group: "Universidad" },
  { value: "UNA", group: "Universidad" },
  { value: "LEAD University", group: "Universidad" },
  { value: "ULACIT", group: "Universidad" },
  { value: "U Latina", group: "Universidad" },
  { value: "MEP", group: "Colegio" },
  { value: "Colegio Científico", group: "Colegio" },
  { value: "Colegio del Mundo Unido", group: "Colegio" },
  { value: "Escuela Americana", group: "Colegio" },
  { value: "Otro", group: "Colegio" },
];

/** Grupos en el orden en que se muestran en los `<optgroup>`. */
export const INSTITUTION_GROUPS: InstitutionGroup[] = ["Universidad", "Colegio"];

/** Instituciones de un grupo concreto, para renderizar `<optgroup>`. */
export function institutionsByGroup(group: InstitutionGroup): Institution[] {
  return INSTITUTIONS.filter((i) => i.group === group);
}

/** Todos los valores válidos (o `null` si no hay lista). */
export function findInstitution(value: string): Institution | undefined {
  return INSTITUTIONS.find((i) => i.value === value);
}
