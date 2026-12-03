"use client";

/**
 * Panel admin: contenido de la página de inicio (solo rol Admin).
 *
 * Guard client-side con useAuth — la autorización real la aplica el backend con
 * [Authorize(Roles=Admin)] en PUT /api/admin/landing; esta página solo oculta
 * la vista. La landing renderiza su contenido con una caché de 60 s, así que un
 * cambio guardado aquí se ve en la portada tras esa ventana (sin redeploy).
 */

import Link from "next/link";
import { useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { SiteHeader } from "@/components/landing/site-header";
import { ChromeEditor } from "@/components/admin/landing/chrome-editor";
import { SectionListEditor } from "@/components/admin/landing/section-list-editor";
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
import { EditorCard } from "@/components/admin/landing/fields";
import { useAuth } from "@/hooks/use-auth";
import { fetchLandingContent, updateLandingContent } from "@/lib/api";
import { cloneLandingDefaults } from "@/lib/landing/defaults";
import type { LandingContent, LandingSectionKey } from "@/lib/types/landing";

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
  const [activeSection, setActiveSection] = useState<LandingSectionKey>("hero");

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
    const result = await updateLandingContent(token, content);
    setSaving(false);
    if (result.ok) {
      setContent(result.data);
      setSaved(true);
    } else {
      setSaveError(result.error);
    }
  };

  const restoreDefaults = () => {
    const defaults = cloneLandingDefaults();
    setContent((current) =>
      current ? { ...defaults, updatedAt: current.updatedAt } : defaults,
    );
    setSaved(false);
    setSaveError(null);
  };

  return (
    <>
      <SiteHeader />
      <main className="mx-auto w-full max-w-[1100px] flex-1 px-6 py-10 lg:px-12">
        <header className="mb-8 flex flex-col gap-2">
          <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-secondary-container px-3 py-1 text-label-md font-semibold text-on-secondary-container">
            <MaterialIcon name="admin_panel_settings" className="text-[16px]" />
            Panel de administración
          </span>
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            Contenido de la página de inicio
          </h1>
          <p className="text-body-md text-on-surface-variant">
            Edita los textos, las instituciones, los testimonios y el orden de las secciones de la
            portada. Los cambios se publican al guardar y se ven tras ~60 segundos.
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
          <div className="flex flex-col gap-6">
            <EditorCard
              title="Secciones y orden"
              description="Oculta secciones o cámbialas de posición. La portada respeta este orden."
            >
              <SectionListEditor
                sections={content.sections}
                onChange={(sections) => setContent({ ...content, sections })}
              />
            </EditorCard>

            <nav aria-label="Ir a la sección" className="flex flex-wrap gap-2">
              {content.sections.map((section) => (
                <button
                  key={section.key}
                  type="button"
                  onClick={() => setActiveSection(section.key)}
                  aria-pressed={activeSection === section.key}
                  className={`rounded-full px-3 py-1.5 text-label-md font-semibold transition-colors ${
                    activeSection === section.key
                      ? "bg-primary text-on-primary"
                      : "bg-surface-container-low text-on-surface-variant hover:bg-surface-container-high"
                  }`}
                >
                  {section.key}
                </button>
              ))}
            </nav>

            {renderEditor(content, setContent, activeSection)}

            <EditorCard title="Encabezado y pie de página">
              <ChromeEditor
                chrome={content.chrome}
                onChange={(chrome) => setContent({ ...content, chrome })}
              />
            </EditorCard>

            {saveError ? (
              <p role="alert" className="rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
                {saveError}
              </p>
            ) : null}
            {saved ? (
              <p className="rounded-lg bg-primary-container p-3 text-label-md text-on-primary-container">
                ¡Contenido guardado! La portada lo mostrará en menos de un minuto.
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
        ) : null}
      </main>
    </>
  );
}

/** Editor de la sección seleccionada en la navegación lateral superior. */
function renderEditor(
  content: LandingContent,
  setContent: (content: LandingContent) => void,
  active: LandingSectionKey,
) {
  switch (active) {
    case "hero":
      return <HeroEditor hero={content.hero} onChange={(hero) => setContent({ ...content, hero })} />;
    case "trust":
      return (
        <TrustStripEditor
          trust={content.trustStrip}
          onChange={(trustStrip) => setContent({ ...content, trustStrip })}
        />
      );
    case "rigor":
      return <RigorEditor rigor={content.rigor} onChange={(rigor) => setContent({ ...content, rigor })} />;
    case "disciplines":
      return (
        <DisciplinesEditor
          disciplines={content.disciplines}
          onChange={(disciplines) => setContent({ ...content, disciplines })}
        />
      );
    case "mentors":
      return (
        <MentorsEditor
          mentors={content.mentors}
          onChange={(mentors) => setContent({ ...content, mentors })}
        />
      );
    case "steps":
      return <StepsEditor steps={content.steps} onChange={(steps) => setContent({ ...content, steps })} />;
    case "testimonials":
      return (
        <TestimonialsEditor
          testimonials={content.testimonials}
          onChange={(testimonials) => setContent({ ...content, testimonials })}
        />
      );
    case "tutorCta":
      return (
        <TutorCtaEditor
          tutorCta={content.tutorCta}
          onChange={(tutorCta) => setContent({ ...content, tutorCta })}
        />
      );
    case "faq":
      return <FaqEditor faq={content.faq} onChange={(faq) => setContent({ ...content, faq })} />;
    case "finalCta":
      return (
        <FinalCtaEditor
          finalCta={content.finalCta}
          onChange={(finalCta) => setContent({ ...content, finalCta })}
        />
      );
    default:
      return null;
  }
}
