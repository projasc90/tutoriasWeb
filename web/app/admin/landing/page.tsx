"use client";

/**
 * Panel admin: contenido editable del sitio (solo rol Admin).
 *
 * Un único documento (`landing_settings`) alimenta la portada y la columna de
 * contexto de /postular. El editor se organiza en dos columnas: a la izquierda
 * el menú de bloques (secciones de la portada —con su orden y visibilidad— más
 * los bloques globales), a la derecha el formulario del bloque seleccionado.
 *
 * Guard client-side con useAuth — la autorización real la aplica el backend con
 * [Authorize(Roles=Admin)] en PUT /api/admin/landing; esta página solo oculta
 * la vista. La portada y /postular renderizan con una caché de 60 s, así que un
 * cambio guardado aquí se ve tras esa ventana (sin redeploy).
 */

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { ChromeEditor } from "@/components/admin/landing/chrome-editor";
import { ContentSidebar } from "@/components/admin/landing/content-sidebar";
import { HelpEditor } from "@/components/admin/landing/help-editor";
import { LegalPageEditor } from "@/components/admin/landing/legal-page-editor";
import { PostularEditor } from "@/components/admin/landing/postular-editor";
import {
  HeroEditor,
  RigorEditor,
  TrustStripEditor,
} from "@/components/admin/landing/section-editors-top";
import {
  DisciplinesEditor,
  MentorsEditor,
  StepsEditor,
  TestimonialsEditor,
} from "@/components/admin/landing/section-editors-middle";
import {
  FaqEditor,
  FinalCtaEditor,
  TutorCtaEditor,
} from "@/components/admin/landing/section-editors-bottom";
import type { ContentEntryKey } from "@/components/admin/landing/content-sidebar";
import { useAuth } from "@/hooks/use-auth";
import { invalidateLandingContentCache } from "@/hooks/use-landing-content";
import { fetchLandingContent, updateLandingContent } from "@/lib/api";
import { cloneLandingDefaults } from "@/lib/landing/defaults";
import type { ApiFieldError } from "@/lib/api";
import type { LandingContent } from "@/lib/types/landing";

export default function AdminLandingPage() {
  const { state: authState } = useAuth();
  const isAdmin = authState.status === "authenticated" && authState.session.role === "Admin";
  const token = authState.status === "authenticated" ? authState.session.token : "";

  const [content, setContent] = useState<LandingContent | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<ApiFieldError[]>([]);
  const [activeEntry, setActiveEntry] = useState<ContentEntryKey>("hero");

  /**
   * Actualización funcional del documento. Imprescindible: los editores aplican
   * cambios parciales y deben partir **siempre** del estado más reciente; con
   * un `setContent({ ...content, x })` sobre la copia capturada por el closure, editar un bloque
   * descartaba lo escrito en otro y hacía reaparecer textos anteriores.
   */
  const updateContent = useCallback(
    (updater: (previous: LandingContent) => LandingContent) => {
      setContent((previous) => (previous ? updater(previous) : previous));
    },
    [],
  );

  useEffect(() => {
    if (!isAdmin) return;
    let cancelled = false;

    void (async () => {
      setLoading(true);
      const result = await fetchLandingContent();
      if (cancelled) return;
      if (result.ok) {
        setContent(result.data);
        setLoadError(null);
      } else {
        setLoadError(result.error);
      }
      setLoading(false);
    })();

    return () => {
      cancelled = true;
    };
  }, [isAdmin]);

  const save = async () => {
    if (!content) return;
    setSaving(true);
    setSaved(false);
    setSaveError(null);
    setFieldErrors([]);
    const result = await updateLandingContent(token, content);
    setSaving(false);
    if (result.ok) {
      setContent(result.data);
      setSaved(true);
      // El header y el pie de todas las páginas leen de una caché de módulo:
      // hay que invalidarla al guardar o seguirían mostrando el menú anterior.
      invalidateLandingContentCache();
    } else {
      setSaveError(result.error);
      setFieldErrors(result.fieldErrors ?? []);
    }
  };

  const restoreDefaults = () => {
    const defaults = cloneLandingDefaults();
    setContent((current) =>
      current ? { ...defaults, updatedAt: current.updatedAt } : defaults,
    );
    setSaved(false);
    setSaveError(null);
    setFieldErrors([]);
  };

  return (
    <>
      <main className="mx-auto w-full max-w-7xl flex-1 px-6 py-10 lg:px-12">
        <header className="mb-8 flex flex-col gap-2">
          <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-secondary-container px-3 py-1 text-label-md font-semibold text-on-secondary-container">
            <MaterialIcon name="admin_panel_settings" className="text-[16px]" />
            Panel de administración
          </span>
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            Contenido del sitio
          </h1>
          <p className="text-body-md text-on-surface-variant">
            Edita la portada, la página de postulación, los textos legales, las preguntas
            frecuentes y el menú con el pie de página. Los cambios se publican al guardar y se ven
            tras ~60 segundos.
          </p>
        </header>

        {!isAdmin && authState.status !== "loading" ? (
          <div className="flex flex-col items-center justify-center rounded-xl border border-error/30 bg-error-container/20 py-20 text-center">
            <div className="mb-4 grid h-16 w-16 place-items-center rounded-full bg-error-container">
              <MaterialIcon name="lock" className="text-[28px] text-on-error-container" />
            </div>
            <h2 className="mb-2 text-title-md font-bold text-on-surface">Acceso restringido</h2>
            <p className="mb-6 max-w-xs text-body-md text-on-surface-variant">
              Este panel es solo para administradores. Inicia sesión con una cuenta Admin.
            </p>
            <Link
              href="/login"
              className="rounded-lg bg-primary px-6 py-2.5 text-label-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant"
            >
              Iniciar sesión
            </Link>
          </div>
        ) : loading && !content ? (
          <div className="flex items-center gap-3 rounded-xl bg-surface-container-lowest p-8 shadow-sm">
            <MaterialIcon name="progress_activity" className="animate-spin text-[24px] text-primary" />
            <p className="text-body-lg text-on-surface-variant">Cargando contenido…</p>
          </div>
        ) : loadError && !content ? (
          <div className="flex flex-col items-center gap-4 rounded-xl bg-surface-container-lowest p-12 text-center shadow-sm">
            <MaterialIcon name="error" className="text-[40px] text-error" />
            <p className="text-body-lg text-error">{loadError}</p>
          </div>
        ) : content ? (
          <div className="grid grid-cols-1 gap-6 lg:grid-cols-[300px_minmax(0,1fr)]">
            <ContentSidebar
              sections={content.sections}
              activeEntry={activeEntry}
              onSelect={setActiveEntry}
              onSectionsChange={(sections) => updateContent((previous) => ({ ...previous, sections }))}
            />

            <div className="flex min-w-0 flex-col gap-6">
              <SectionEditor
                content={content}
                onChange={updateContent}
                active={activeEntry}
                token={token}
              />

              {saveError ? (
                <div role="alert" className="rounded-lg bg-error-container p-3 text-on-error-container">
                  <p className="text-label-md font-semibold">{saveError}</p>
                  {fieldErrors.length > 0 ? (
                    <ul className="mt-2 flex flex-col gap-1">
                      {fieldErrors.map((fieldError) => (
                        <li key={`${fieldError.property}-${fieldError.code}`} className="text-label-sm">
                          <code className="rounded bg-on-error-container/10 px-1.5 py-0.5 font-numeric">
                            {describeLandingField(fieldError.property)}
                          </code>{" "}
                          {fieldError.message}
                        </li>
                      ))}
                    </ul>
                  ) : null}
                </div>
              ) : null}
              {saved ? (
                <p className="rounded-lg bg-primary-container p-3 text-label-md text-on-primary-container">
                  ¡Contenido guardado! El sitio lo mostrará en menos de un minuto.
                </p>
              ) : null}

              <div className="sticky bottom-4 flex flex-wrap items-center justify-between gap-3 rounded-xl bg-surface-container-lowest p-4 shadow-lg ring-1 ring-outline-variant">
                <p className="text-label-md text-on-surface-variant">
                  {content.updatedAt
                    ? `Última actualización: ${new Date(content.updatedAt).toLocaleString("es-CR")}`
                    : "Aún sin guardar cambios."}
                </p>
                <div className="flex flex-wrap items-center gap-2">
                  <button
                    type="button"
                    onClick={restoreDefaults}
                    className="inline-flex items-center gap-1.5 rounded-lg px-4 py-2.5 text-label-md font-semibold text-on-surface-variant hover:bg-surface-container-high"
                  >
                    <MaterialIcon name="restart_alt" className="text-[18px]" />
                    Restaurar textos actuales
                  </button>
                  <button
                    type="button"
                    onClick={() => void save()}
                    disabled={saving}
                    className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-5 py-2.5 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant disabled:opacity-60"
                  >
                    <MaterialIcon name={saving ? "progress_activity" : "save"} className={`text-[18px] ${saving ? "animate-spin" : ""}`} />
                    {saving ? "Guardando…" : "Guardar cambios"}
                  </button>
                </div>
              </div>
            </div>
          </div>
        ) : null}
      </main>
    </>
  );
}

/**
 * Traduce la ruta del contrato (`chrome.nav.items[2]`) a algo que el Admin
 * reconozca («Menú y pie · enlace 3 del menú»), para que el error señale el
 * campo real en vez de un bloque genérico.
 */
function describeLandingField(property: string): string {
  const navItem = /^chrome\.nav\.items\[(\d+)\]/.exec(property);
  if (navItem) return `Menú · enlace ${Number(navItem[1]) + 1}`;

  const footerLink = /^chrome\.footer\.columns\[(\d+)\]\.links\[(\d+)\]/.exec(property);
  if (footerLink) {
    return `Pie · columna ${Number(footerLink[1]) + 1}, enlace ${Number(footerLink[2]) + 1}`;
  }

  const known: Record<string, string> = {
    "hero.showcase.imagePath": "Hero · imagen del recuadro",
    "hero.showcase.sessionInitials": "Hero · iniciales de la sesión",
    "hero.search.submitHref": "Hero · destino del botón del buscador",
    "chrome.nav.items": "Menú",
    "chrome.footer.columns": "Pie de página",
  };

  return known[property] ?? property;
}

/**
 * Formulario del bloque seleccionado en el menú lateral.
 *
 * Es un **componente** (no un helper que devuelve JSX) a propósito: React debe
 * volver a crearlo en cada render para que los `onChange` de cada editor
 * capturen el `content` vigente.
 */
function SectionEditor({
  content,
  onChange,
  active,
  token,
}: {
  content: LandingContent;
  onChange: (updater: (previous: LandingContent) => LandingContent) => void;
  active: ContentEntryKey;
  token: string;
}) {
  switch (active) {
    case "hero":
      return (
        <HeroEditor
          hero={content.hero}
          onChange={(hero) => onChange((previous) => ({ ...previous, hero }))}
          token={token}
        />
      );
    case "trust":
      return (
        <TrustStripEditor
          trust={content.trustStrip}
          onChange={(trustStrip) => onChange((previous) => ({ ...previous, trustStrip }))}
        />
      );
    case "rigor":
      return (
        <RigorEditor
          rigor={content.rigor}
          onChange={(rigor) => onChange((previous) => ({ ...previous, rigor }))}
        />
      );
    case "disciplines":
      return (
        <DisciplinesEditor
          disciplines={content.disciplines}
          onChange={(disciplines) => onChange((previous) => ({ ...previous, disciplines }))}
        />
      );
    case "mentors":
      return (
        <MentorsEditor
          mentors={content.mentors}
          onChange={(mentors) => onChange((previous) => ({ ...previous, mentors }))}
        />
      );
    case "steps":
      return (
        <StepsEditor
          steps={content.steps}
          onChange={(steps) => onChange((previous) => ({ ...previous, steps }))}
        />
      );
    case "testimonials":
      return (
        <TestimonialsEditor
          testimonials={content.testimonials}
          onChange={(testimonials) => onChange((previous) => ({ ...previous, testimonials }))}
        />
      );
    case "tutorCta":
      return (
        <TutorCtaEditor
          tutorCta={content.tutorCta}
          onChange={(tutorCta) => onChange((previous) => ({ ...previous, tutorCta }))}
        />
      );
    case "faq":
      return (
        <FaqEditor
          faq={content.faq}
          onChange={(faq) => onChange((previous) => ({ ...previous, faq }))}
        />
      );
    case "finalCta":
      return (
        <FinalCtaEditor
          finalCta={content.finalCta}
          onChange={(finalCta) => onChange((previous) => ({ ...previous, finalCta }))}
        />
      );
    case "postular":
      return (
        <PostularEditor
          postular={content.postular}
          onChange={(postular) => onChange((previous) => ({ ...previous, postular }))}
        />
      );
    case "terms":
      return (
        <LegalPageEditor
          title="Términos y condiciones (/terminos)"
          description="Texto público de los términos. El número de cada sección lo genera el render."
          page={content.legal.terms}
          onChange={(terms) =>
            onChange((previous) => ({
              ...previous,
              legal: { ...previous.legal, terms },
            }))
          }
        />
      );
    case "privacy":
      return (
        <LegalPageEditor
          title="Política de privacidad (/privacidad)"
          description="Texto público de la política de privacidad. El número de cada sección lo genera el render."
          page={content.legal.privacy}
          onChange={(privacy) =>
            onChange((previous) => ({
              ...previous,
              legal: { ...previous.legal, privacy },
            }))
          }
        />
      );
    case "help":
      return (
        <HelpEditor
          help={content.help}
          onChange={(help) => onChange((previous) => ({ ...previous, help }))}
        />
      );
    case "chrome":
      return (
        <ChromeEditor
          chrome={content.chrome}
          onChange={(chrome) => onChange((previous) => ({ ...previous, chrome }))}
        />
      );
    default:
      return null;
  }
}
