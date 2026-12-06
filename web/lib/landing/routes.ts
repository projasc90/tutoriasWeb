/**
 * Rutas internas y anclas que el editor de la landing puede ofrecer en los
 * desplegables de destino.
 *
 * Por qué existe: el Admin no conoce los slugs del sitio (`/tutores`,
 * `/postular`…) ni las anclas de la portada, y hasta ahora tenía que
 * escribirlos de memoria. Esta lista es la fuente única de sugerencias; el
 * campo de destino sigue admitiendo texto libre y URLs externas.
 *
 * Criterio de inclusión: solo destinos razonables para navegación **pública**.
 * Se excluyen `/admin/*`, `/tutor/*`, `/estudiante/*`, `/panel`, `/checkout/*`
 * y `/mis-tutorias` porque exigen sesión y rol: enlazarlos desde el menú
 * público llevaría a un redirect de login.
 */

export type LandingRouteGroup =
  | "Plataforma"
  | "Cuenta"
  | "Legal y soporte"
  | "Secciones de la portada";

export type LandingRouteOption = {
  /** Destino tal cual se guarda en `href`. */
  href: string;
  /** Etiqueta legible para el desplegable. */
  label: string;
  group: LandingRouteGroup;
};

export const LANDING_ROUTE_OPTIONS: LandingRouteOption[] = [
  // Páginas públicas
  { href: "/", label: "Inicio (portada)", group: "Plataforma" },
  { href: "/tutores", label: "Buscar tutores (directorio)", group: "Plataforma" },
  { href: "/postular", label: "Conviértete en tutor", group: "Plataforma" },
  { href: "/registro", label: "Crear cuenta", group: "Cuenta" },
  { href: "/login", label: "Iniciar sesión", group: "Cuenta" },
  // Legales y soporte: el editor del CMS puede enlazarlas desde el pie de página
  // (antes el seed las dejaba sin destino y el footer no era navegable).
  { href: "/ayuda", label: "Ayuda / Preguntas frecuentes", group: "Legal y soporte" },
  { href: "/terminos", label: "Términos y Condiciones", group: "Legal y soporte" },
  { href: "/privacidad", label: "Política de Privacidad", group: "Legal y soporte" },

  // Anclas de la portada (se reescriben a «/#ancla» desde otras rutas)
  { href: "#buscador", label: "Portada · Buscador", group: "Secciones de la portada" },
  { href: "#como-funciona", label: "Portada · Cómo funciona", group: "Secciones de la portada" },
  { href: "#catalogo", label: "Portada · Tutores destacados", group: "Secciones de la portada" },
  { href: "#disciplinas", label: "Portada · Materias populares", group: "Secciones de la portada" },
  { href: "#ser-tutor", label: "Portada · Ser tutor", group: "Secciones de la portada" },
];

/** Grupos en orden de presentación, cada uno con sus opciones. */
export const LANDING_ROUTE_GROUPS: { group: LandingRouteGroup; options: LandingRouteOption[] }[] = (
  ["Plataforma", "Cuenta", "Legal y soporte", "Secciones de la portada"] as LandingRouteGroup[]
).map((group) => ({
  group,
  options: LANDING_ROUTE_OPTIONS.filter((option) => option.group === group),
}));

/** `true` si el valor coincide con una sugerencia (para no mostrar dos campos). */
export function isSuggestedRoute(href: string | null): boolean {
  return href !== null && LANDING_ROUTE_OPTIONS.some((option) => option.href === href);
}

/** URL absoluta http/https: el héroe y el menú la usan tal cual. */
export function isExternalHref(href: string | null): boolean {
  return href !== null && /^https?:\/\//i.test(href);
}

/** Ancla de la portada (`#seccion`): desde otra ruta debe resolverse a `/#seccion`. */
export function isHomeAnchor(href: string | null): boolean {
  return href !== null && href.startsWith("#");
}
