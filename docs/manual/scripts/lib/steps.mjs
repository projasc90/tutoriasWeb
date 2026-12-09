/**
 * Inventario de capturas del manual de usuario.
 *
 * Fuente única de verdad: qué se captura, en qué orden, con qué sesión y con qué
 * tratamiento. `capture.mjs` solo ejecuta esta lista y `build-pdf.mjs` usa los
 * mismos `id` para comprobar que el Markdown no referencia imágenes inexistentes.
 *
 * Tipos de paso:
 *  - `viewport`: captura solo la ventana visible. Obligatorio en las anclas de la
 *    portada (`#buscador`, `#como-funciona`…): a página completa la sección queda
 *    enterrada en una imagen de miles de píxeles y no se lee.
 *  - `full`: captura la página completa. En vistas muy altas (`/admin/landing`)
 *    se acota con `maxHeight`.
 */

/** Ancho de trabajo. 1440 px es el breakpoint `xl` del design system. */
export const VIEWPORT = { width: 1440, height: 900 };

/** Prefijo numérico por grupo: el manual los presenta en este orden. */
export const GROUPS = ["public", "student", "tutor", "admin"];

/** Rol de sesión que exige cada grupo (`null` = anónimo). El script pide el login
 * la primera vez y lo reutiliza del perfil persistente en adelante.
 *
 * Los valores son el rol tal cual viaja en el JWT (`Estudiante`, `Tutor`,
 * `Admin`), no el nombre del grupo: comparar contra `student` nunca acierta.
 */
export const GROUP_AUTH = {
  public: null,
  student: "Estudiante",
  tutor: "Tutor",
  admin: "Admin",
};

/** Ruta del perfil persistente de Chrome por grupo (`.auth/<grupo>`). */
export const PROFILE_DIR = (group) => `.auth/${group}`;

/**
 * Sonda para saber si el perfil tiene sesión utilizable.
 * Se evalúa en el origen del sitio porque `localStorage` es por origen.
 * `auralearn.auth` es la clave de `web/lib/api.ts` (`AUTH_STORAGE_KEY`).
 */
export const SESSION_EXPR = `(() => {
  try {
    const raw = localStorage.getItem("auralearn.auth");
    if (!raw) return { ok: false, reason: "sin sesión" };
    const session = JSON.parse(raw);
    if (!session.token || !session.role) return { ok: false, reason: "sesión incompleta" };
    if (session.tokenExpiresAt && session.tokenExpiresAt < Date.now()) {
      return { ok: false, reason: "sesión expirada" };
    }
    return { ok: true, role: session.role, name: session.fullName ?? "" };
  } catch {
    return { ok: false, reason: "sesión ilegible" };
  }
})()`;

/** Filtro que se aplica en el directorio para ilustrar el buscador. */
export const DIRECTORY_SEARCH = "Cálculo";

/**
 * Pasos del manual.
 *
 * Campos:
 *  - `id`        nombre del PNG (sin numeración: la añade el script por orden)
 *  - `title`     leyenda de la captura, la usa el PDF como pie de figura
 *  - `path`      ruta relativa al sitio (puede llevar ancla)
 *  - `kind`      `full` | `viewport`
 *  - `redact`    difuminar correos/teléfonos/cédulas antes de la captura
 *  - `scrollTo`  selector a centrar (implícito en `kind: "viewport"` con ancla)
 *  - `action`    nombre de una acción de `scripts/lib/actions.mjs`
 *  - `maxHeight` tope en px para `kind: "full"`
 *  - `optional`  si falla, se anota en `imagenes/MISSING.md` y se continúa
 */
export const STEPS = [
  // ── Público ────────────────────────────────────────────────────────────────
  {
    id: "portada",
    group: "public",
    title: "Portada de TutHoras con el buscador, la propuesta de valor y los tutores destacados",
    path: "/",
    kind: "full",
  },
  {
    id: "portada-buscador",
    group: "public",
    title: "Buscador de la portada: materia y nivel académico",
    path: "/#buscador",
    kind: "viewport",
    scrollTo: "#buscador",
  },
  {
    id: "portada-como-funciona",
    group: "public",
    title: "Sección «Tu tutoría en 3 sencillos pasos»",
    path: "/#como-funciona",
    kind: "viewport",
    scrollTo: "#como-funciona",
  },
  {
    id: "portada-faq",
    group: "public",
    title: "Preguntas frecuentes de la portada",
    path: "/",
    kind: "viewport",
    scrollTo: "texto:Resolvemos tus dudas",
  },
  {
    id: "directorio",
    group: "public",
    title: "Directorio de tutores con buscador, filtros y resultados",
    path: "/tutores",
    kind: "full",
  },
  {
    id: "directorio-filtros",
    group: "public",
    title: "Directorio filtrado por texto: el resultado se reduce a las coincidencias",
    path: "/tutores",
    kind: "viewport",
    action: "searchDirectory",
  },
  {
    id: "perfil-tutor",
    group: "public",
    title: "Perfil público del tutor: credenciales, tarifa, reseñas y motor de reserva",
    path: "/tutores/{tutorId}",
    kind: "full",
    optional: true,
  },
  {
    id: "postular-paso-1",
    group: "public",
    title: "Postulación de tutor: paso 1, cuenta de Google",
    path: "/postular",
    kind: "full",
    optional: true,
  },
  {
    id: "login",
    group: "public",
    title: "Inicio de sesión: Google es el único proveedor",
    path: "/login",
    kind: "full",
  },
  {
    id: "registro",
    group: "public",
    title: "Registro: la cuenta se crea en el primer acceso con Google",
    path: "/registro",
    kind: "full",
  },
  {
    id: "ayuda",
    group: "public",
    title: "Ayuda y preguntas frecuentes",
    path: "/ayuda",
    kind: "full",
  },
  {
    id: "terminos",
    group: "public",
    title: "Términos y Condiciones",
    path: "/terminos",
    kind: "full",
  },
  {
    id: "privacidad",
    group: "public",
    title: "Política de Privacidad",
    path: "/privacidad",
    kind: "full",
  },
  {
    id: "no-encontrado",
    group: "public",
    title: "Página inexistente: el sitio ofrece volver al inicio",
    path: "/manual-ruta-que-no-existe",
    kind: "full",
  },

  // ── Estudiante ─────────────────────────────────────────────────────────────
  // `/panel` no se captura: redirige según el rol y para un estudiante aterriza
  // exactamente en `/estudiante/reservas`, así que la imagen sería idéntica.
  {
    id: "estudiante-reservas",
    group: "student",
    title: "Mis reservas: bloques de estado (por pagar, próximas, anteriores y cerradas)",
    path: "/estudiante/reservas",
    kind: "full",
  },
  {
    id: "estudiante-monedero",
    group: "student",
    title: "Monedero del estudiante: saldo acreditado por cancelaciones",
    path: "/estudiante/monedero",
    kind: "full",
  },
  {
    id: "estudiante-resena",
    group: "student",
    title: "Calificación de una sesión finalizada desde «Mis reservas»",
    path: "/estudiante/reservas",
    kind: "viewport",
    action: "openReviewDialog",
    optional: true,
  },
  {
    id: "checkout",
    group: "student",
    title: "Pago de la reserva: datos, comprobante SINPE y resumen",
    path: "/checkout/{reservationId}",
    kind: "full",
    optional: true,
  },

  // ── Tutor ──────────────────────────────────────────────────────────────────
  {
    id: "tutor-perfil",
    group: "tutor",
    title: "Perfil del tutor: datos profesionales, foto y estado de verificación",
    path: "/tutor/perfil",
    kind: "full",
  },
  {
    id: "tutor-disponibilidad",
    group: "tutor",
    title: "Disponibilidad: los horarios que publica el motor de reservas",
    path: "/tutor/disponibilidad",
    kind: "full",
  },
  {
    id: "tutor-sesiones",
    group: "tutor",
    title: "Sesiones del tutor: por cerrar, próximas e historial",
    path: "/tutor/sesiones",
    kind: "full",
  },
  {
    id: "tutor-monedero",
    group: "tutor",
    title: "Monedero del tutor: ingresos, comisión de plataforma y liquidaciones",
    path: "/tutor/monedero",
    kind: "full",
  },
  {
    id: "tutor-documentos",
    group: "tutor",
    title: "Documentos de verificación: atestados y títulos",
    path: "/tutor/documentos",
    kind: "full",
  },

  // ── Administración ────────────────────────────────────────────────────────
  {
    id: "admin-pagos",
    group: "admin",
    title: "Administración: comprobantes SINPE pendientes de revisión",
    path: "/admin/pagos",
    kind: "full",
    redact: true,
  },
  {
    id: "admin-tutores",
    group: "admin",
    title: "Administración: postulaciones de tutores por aprobar",
    path: "/admin/tutores",
    kind: "full",
    redact: true,
  },
  {
    id: "admin-usuarios",
    group: "admin",
    title: "Administración: usuarios, roles y estado de la cuenta",
    path: "/admin/usuarios",
    kind: "full",
    redact: true,
  },
  {
    id: "admin-liquidaciones",
    group: "admin",
    title: "Administración: liquidaciones por lote y comprobantes de giro",
    path: "/admin/liquidaciones",
    kind: "full",
    redact: true,
  },
  {
    id: "admin-configuracion",
    group: "admin",
    title: "Administración: reglas de reserva (ventana de pago y comisión)",
    path: "/admin/configuracion",
    kind: "full",
  },
  {
    id: "admin-landing",
    group: "admin",
    title: "Administración: editor de contenido del sitio público",
    path: "/admin/landing",
    kind: "full",
    maxHeight: 7000,
  },
];

/** Pasos del grupo indicado, en orden. */
export function stepsFor(group) {
  return STEPS.filter((step) => step.group === group);
}

/**
 * Nombre de archivo estable: `NN-slug.png`.
 *
 * La numeración es la posición del paso en `STEPS`, no la del grupo: así el
 * nombre no cambia según qué grupo se capturó, y el orden alfabético coincide
 * con el orden del manual.
 */
export function fileName(step) {
  const index = STEPS.indexOf(step);
  if (index === -1) throw new Error(`Paso desconocido: ${step.id}`);
  return `${String(index + 1).padStart(2, "0")}-${step.id}.png`;
}
