/**
 * Catálogo de iconos de Material Symbols que el editor del Admin puede asignar.
 *
 * Espejo de `LandingContentOptions.Icons` (backend). Solo se ofrecen símbolos
 * que el font de Material Symbols renderiza: un nombre inexistente no muestra
 * nada (el icono sale vacío) y el Admin no tendría forma de saberlo.
 */

export type LandingIconOption = { value: string; label: string };

/** Lista curada, ordenada por área temática. */
export const LANDING_ICON_OPTIONS: LandingIconOption[] = [
  // Marca / confianza
  { value: "verified", label: "Verificado" },
  { value: "verified_user", label: "Usuario verificado" },
  { value: "workspace_premium", label: "Premium" },
  { value: "shield", label: "Escudo" },
  { value: "lock_reset", label: "Garantía" },
  { value: "check_circle", label: "Check" },
  { value: "support_agent", label: "Soporte" },
  { value: "gavel", label: "Legal" },

  // Académico
  { value: "school", label: "Escuela" },
  { value: "menu_book", label: "Libro" },
  { value: "auto_stories", label: "Lectura" },
  { value: "history_edu", label: "Historia" },
  { value: "quiz", label: "Examen" },
  { value: "lightbulb", label: "Idea" },
  { value: "emoji_objects", label: "Creatividad" },
  { value: "psychology", label: "Psicología" },
  { value: "calculate", label: "Cálculo" },
  { value: "functions", label: "Matemáticas" },

  // Ciencias / ingeniería
  { value: "science", label: "Ciencia" },
  { value: "biotech", label: "Biotecnología" },
  { value: "terminal", label: "Programación" },
  { value: "computer", label: "Computación" },
  { value: "engineering", label: "Ingeniería" },
  { value: "rocket_launch", label: "Cohete" },
  { value: "agriculture", label: "Agronomía" },
  { value: "medical_services", label: "Salud" },

  // Negocios / idiomas / arte
  { value: "finance_mode", label: "Finanzas" },
  { value: "business_center", label: "Negocios" },
  { value: "savings", label: "Ahorro" },
  { value: "account_balance", label: "Banca" },
  { value: "insights", label: "Analítica" },
  { value: "translate", label: "Idiomas" },
  { value: "language", label: "Globo" },
  { value: "palette", label: "Arte" },
  { value: "category", label: "Categoría" },

  // Pago / agenda / acción
  { value: "payments", label: "Pagos" },
  { value: "percent", label: "Porcentaje" },
  { value: "receipt_long", label: "Recibo" },
  { value: "credit_card", label: "Tarjeta" },
  { value: "calendar_month", label: "Calendario" },
  { value: "hourglass_top", label: "Espera" },
  { value: "snooze", label: "Duración" },
  { value: "tune", label: "Filtros" },
  { value: "bolt", label: "Rayo" },
  { value: "speed", label: "Velocidad" },
  { value: "draw", label: "Pizarra" },
  { value: "smart_display", label: "Video" },
  { value: "cloud_download", label: "Descarga" },
  { value: "cloud_off", label: "Sin conexión" },
  { value: "arrow_forward", label: "Flecha" },
  { value: "star", label: "Estrella" },
  { value: "search", label: "Buscar" },
  { value: "person_search", label: "Buscar persona" },
  { value: "groups", label: "Grupos" },
  { value: "forum", label: "Foro" },
  { value: "tips_and_updates", label: "Consejos" },
  { value: "location_on", label: "Ubicación" },

  // Contacto
  { value: "mail", label: "Correo" },
  { value: "call", label: "Teléfono" },
  { value: "smartphone", label: "Celular" },
];

/** Todos los valores permitidos (espejo de la whitelist del backend). */
export const LANDING_ICON_VALUES = new Set(LANDING_ICON_OPTIONS.map((o) => o.value));

/** True si el icono está en el catálogo (null/vacío = válido: sin icono). */
export function isAllowedLandingIcon(icon: string | null | undefined): boolean {
  return !icon || LANDING_ICON_VALUES.has(icon);
}
