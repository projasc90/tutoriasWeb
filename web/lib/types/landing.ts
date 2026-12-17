/**
 * Contrato del contenido de la página de inicio (espejo de
 * `AuraLearn.Application/Dto/LandingContentDto.cs`).
 *
 * El backend guarda el documento completo en `landing_settings` y lo sirve en
 * `GET /api/landing`; el Admin lo reemplaza con `PUT /api/admin/landing`.
 * El JSON canónico de los textos por defecto está en
 * `web/lib/landing/landing-defaults.json`.
 */

/** Una sección de la landing: clave estable + visibilidad (el orden es el índice). */
export type LandingSectionKey =
  | "hero"
  | "trust"
  | "rigor"
  | "disciplines"
  | "mentors"
  | "steps"
  | "testimonials"
  | "tutorCta"
  | "faq"
  | "finalCta";

export type LandingSection = { key: LandingSectionKey; enabled: boolean };

/** Todas las claves en su orden por defecto (espejo de `LandingSectionKeys.All`). */
export const LANDING_SECTION_KEYS: LandingSectionKey[] = [
  "hero",
  "trust",
  "rigor",
  "disciplines",
  "mentors",
  "steps",
  "testimonials",
  "tutorCta",
  "faq",
  "finalCta",
];

/** Nombre visible de cada sección en el editor del Admin. */
export const LANDING_SECTION_LABELS: Record<LandingSectionKey, string> = {
  hero: "Portada (hero)",
  trust: "Franja de instituciones",
  rigor: "Excelencia académica",
  disciplines: "Catálogo de disciplinas",
  mentors: "Docentes destacados",
  steps: "Paso a paso",
  testimonials: "Testimonios",
  tutorCta: "Captación de tutores",
  faq: "Preguntas frecuentes",
  finalCta: "Cierre (CTA final)",
};

/** Secciones que nunca se pueden ocultar (espejo del validador del backend). */
export const LANDING_REQUIRED_SECTIONS: LandingSectionKey[] = ["hero"];

/**
 * Enlace de navegación.
 * - `href: null` → no navegable (el header lo pinta como texto).
 * - `hidden` → se conserva en el documento pero no se muestra en el sitio.
 */
export type LandingNavItem = { label: string; href: string | null; hidden?: boolean };
export type LandingLink = { label: string; href: string | null; hidden?: boolean };
export type LandingBadge = { icon: string; text: string };

export type LandingNav = {
  brandLetter: string;
  brandName: string;
  items: LandingNavItem[];
  loginLabel: string;
  panelLabel: string;
  logoutLabel: string;
};

export type LandingFooterColumn = { title: string; links: LandingLink[] };

export type LandingFooter = {
  brandLetter: string;
  brandName: string;
  description: string;
  badges: LandingBadge[];
  columns: LandingFooterColumn[];
  copyright: string;
  footnote: string;
};

export type LandingChrome = { nav: LandingNav; footer: LandingFooter };

export type LandingHeroSearch = {
  subjectLabel: string;
  subjectPlaceholder: string;
  subjectDefault: string;
  levelLabel: string;
  levelOptions: string[];
  availabilityLabel: string;
  availabilityOptions: string[];
  frequentLabel: string;
  frequentTags: string[];
  submitLabel: string;
  submitHref: string;
};

export type LandingHeroShowcase = {
  liveLabel: string;
  sessionEyebrow: string;
  sessionTitle: string;
  sessionInitials: string;
  instantTitle: string;
  instantSubtitle: string;
  /**
   * Imagen del recuadro: ruta de storage o URL https. `null`/vacío mantiene el
   * degradado de la portada como respaldo.
   */
  imagePath?: string | null;
  /** Muestra la píldora «En Vivo» (por defecto sí). */
  showLiveLabel?: boolean;
  /** Muestra la tarjeta inferior de la sesión (por defecto sí). */
  showSessionCard?: boolean;
  /**
   * Muestra el badge de calificación del hero (por defecto sí). El valor NO se
   * edita aquí: sale de las reseñas reales (`GET /api/landing/rating`).
   */
  showRating?: boolean;
};

export type LandingHero = {
  eyebrow: string;
  titleLead: string;
  titleHighlight: string;
  titleTail: string;
  subtitle: string;
  badges: LandingBadge[];
  search: LandingHeroSearch;
  showcase: LandingHeroShowcase;
};

/**
 * Institución de la franja. `tone` es una clave (no una clase Tailwind) que
 * `web/lib/landing/tones.ts` traduce; `icon` null = sin icono.
 */
export type LandingInstitution = {
  acronym: string;
  name: string;
  tone: string;
  icon: string | null;
};

export type LandingTrustStrip = {
  eyebrow: string;
  title: string;
  institutions: LandingInstitution[];
};

export type LandingPillar = {
  icon: string;
  title: string;
  badge: string | null;
  description: string;
  footerLabel: string;
  footerIcon: string;
};

export type LandingRigor = {
  eyebrow: string;
  title: string;
  subtitle: string;
  pillars: LandingPillar[];
};

export type LandingDisciplineVariant = "default" | "featured";

export type LandingDisciplineCard = {
  icon: string;
  countLabel: string;
  title: string;
  description: string;
  tags: string[];
  variant: LandingDisciplineVariant;
  footerLabel: string | null;
  footerIcon: string | null;
};

export type LandingDisciplines = {
  eyebrow: string;
  title: string;
  linkLabel: string;
  linkHref: string;
  cards: LandingDisciplineCard[];
};

export type LandingMentors = {
  eyebrow: string;
  title: string;
  countTemplate: string;
  fallbackCountLabel: string;
  emptyText: string;
  errorText: string;
  errorCtaLabel: string;
  cardCtaLabel: string;
  nextSlotLabel: string;
  nextSlotFallback: string;
};

export type LandingStep = {
  title: string;
  description: string;
  icon: string;
  footnote: string;
};

export type LandingSteps = {
  eyebrow: string;
  title: string;
  subtitle: string;
  items: LandingStep[];
};

export type LandingTestimonial = {
  quote: string;
  name: string;
  context: string;
  initials: string;
  tone: string;
};

export type LandingTestimonials = {
  eyebrow: string;
  title: string;
  subtitle: string;
  items: LandingTestimonial[];
};

export type LandingTutorCta = {
  badge: string;
  title: string;
  description: string;
  pros: string[];
  primaryLabel: string;
  primaryHref: string;
  secondaryLabel: string;
  secondaryHref: string | null;
  statLabel: string;
  statValue: string;
  statNote: string;
  approvalTitle: string;
  approvalNote: string;
};

export type LandingFaqItem = { question: string; answer: string };

export type LandingFaq = {
  eyebrow: string;
  title: string;
  items: LandingFaqItem[];
};

export type LandingFinalCta = {
  title: string;
  description: string;
  primaryLabel: string;
  primaryHref: string;
  secondaryLabel: string;
  secondaryHref: string | null;
};

/** Ventaja de la página /postular: icono de la whitelist + texto. */
export type LandingPostularPerk = { icon: string; text: string };

/**
 * Columna de contexto de /postular. Comparte documento con la portada para
 * reutilizar el endpoint y el validador, aunque se renderice en otra ruta.
 */
export type LandingPostular = {
  badge: string;
  title: string;
  description: string;
  perks: LandingPostularPerk[];
};

/** Viñeta «Etiqueta: texto» de una sección legal. */
export type LandingLegalBullet = { label: string; text: string };

/**
 * Sección de una página legal. El número lo genera el render, así que reordenar
 * o insertar secciones no obliga a renumerar los encabezados.
 */
export type LandingLegalSection = {
  heading: string;
  paragraphs: string[];
  /** Lista con etiqueta en negrita; ausente o vacía = sin lista. */
  bullets?: LandingLegalBullet[] | null;
};

/**
 * Una página legal. `updatedAt` lo sella el servidor y solo cambia cuando el
 * contenido de ESA página cambia (ISO UTC; "" si nunca se editó).
 */
export type LandingLegalPage = {
  title: string;
  sections: LandingLegalSection[];
  updatedAt: string;
};

/** Las dos páginas legales: /terminos y /privacidad. */
export type LandingLegal = { terms: LandingLegalPage; privacy: LandingLegalPage };

/** Página /ayuda: introducción, preguntas y bloque de contacto. */
export type LandingHelp = {
  title: string;
  intro: string;
  items: LandingFaqItem[];
  contactTitle: string;
  contactDescription: string;
};

/** Documento completo servido por GET /api/landing. */
export type LandingContent = {
  chrome: LandingChrome;
  sections: LandingSection[];
  hero: LandingHero;
  trustStrip: LandingTrustStrip;
  rigor: LandingRigor;
  disciplines: LandingDisciplines;
  mentors: LandingMentors;
  steps: LandingSteps;
  testimonials: LandingTestimonials;
  tutorCta: LandingTutorCta;
  faq: LandingFaq;
  finalCta: LandingFinalCta;
  postular: LandingPostular;
  legal: LandingLegal;
  help: LandingHelp;
  updatedAt: string;
};
