"use client";

/**
 * Editores de las secciones finales: captación de tutores, FAQ y cierre.
 */

import { EditorCard, ItemList, StringListField, TextField } from "./fields";
import type { LandingFaq, LandingFinalCta, LandingTutorCta } from "@/lib/types/landing";

export function TutorCtaEditor({
  tutorCta,
  onChange,
}: {
  tutorCta: LandingTutorCta;
  onChange: (tutorCta: LandingTutorCta) => void;
}) {
  return (
    <EditorCard title="Captación de tutores" description="Bloque oscuro con CTA y estadísticas.">
      <TextField label="Insignia" value={tutorCta.badge} maxLength={120} onChange={(badge) => onChange({ ...tutorCta, badge })} />
      <TextField label="Título" value={tutorCta.title} maxLength={200} multiline onChange={(title) => onChange({ ...tutorCta, title })} />
      <TextField label="Descripción" value={tutorCta.description} maxLength={900} multiline onChange={(description) => onChange({ ...tutorCta, description })} />
      <StringListField label="Ventajas" values={tutorCta.pros} max={6} onChange={(pros) => onChange({ ...tutorCta, pros })} />
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField label="Botón principal: texto" value={tutorCta.primaryLabel} maxLength={120} onChange={(primaryLabel) => onChange({ ...tutorCta, primaryLabel })} />
        <TextField label="Botón principal: destino" value={tutorCta.primaryHref} maxLength={300} onChange={(primaryHref) => onChange({ ...tutorCta, primaryHref })} />
        <TextField label="Botón secundario: texto" value={tutorCta.secondaryLabel} maxLength={120} onChange={(secondaryLabel) => onChange({ ...tutorCta, secondaryLabel })} />
        <TextField
          label="Botón secundario: destino"
          value={tutorCta.secondaryHref ?? ""}
          maxLength={300}
          hint="Vacío = se muestra como texto (sin enlace)."
          onChange={(secondaryHref) => onChange({ ...tutorCta, secondaryHref: secondaryHref.trim() === "" ? null : secondaryHref })}
        />
      </div>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <TextField label="Estadística: etiqueta" value={tutorCta.statLabel} maxLength={120} onChange={(statLabel) => onChange({ ...tutorCta, statLabel })} />
        <TextField label="Estadística: valor" value={tutorCta.statValue} maxLength={120} onChange={(statValue) => onChange({ ...tutorCta, statValue })} />
        <TextField label="Estadística: nota" value={tutorCta.statNote} maxLength={120} onChange={(statNote) => onChange({ ...tutorCta, statNote })} />
      </div>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField label="Aprobación: título" value={tutorCta.approvalTitle} maxLength={120} onChange={(approvalTitle) => onChange({ ...tutorCta, approvalTitle })} />
        <TextField label="Aprobación: nota" value={tutorCta.approvalNote} maxLength={120} onChange={(approvalNote) => onChange({ ...tutorCta, approvalNote })} />
      </div>
    </EditorCard>
  );
}

export function FaqEditor({
  faq,
  onChange,
}: {
  faq: LandingFaq;
  onChange: (faq: LandingFaq) => void;
}) {
  return (
    <EditorCard title="Preguntas frecuentes" description="El orden del listado es el orden del acordeón.">
      <TextField label="Antetítulo" value={faq.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...faq, eyebrow })} />
      <TextField label="Título" value={faq.title} maxLength={200} onChange={(title) => onChange({ ...faq, title })} />
      <ItemList
        title="Preguntas"
        items={faq.items}
        onChange={(items) => onChange({ ...faq, items })}
        createItem={() => ({ question: "", answer: "" })}
        max={12}
        addLabel="Añadir pregunta"
        renderItem={(item, update) => (
          <div className="flex flex-col gap-3">
            <TextField label="Pregunta" value={item.question} maxLength={200} onChange={(question) => update({ question })} />
            <TextField label="Respuesta" value={item.answer} maxLength={900} multiline onChange={(answer) => update({ answer })} />
          </div>
        )}
      />
    </EditorCard>
  );
}

export function FinalCtaEditor({
  finalCta,
  onChange,
}: {
  finalCta: LandingFinalCta;
  onChange: (finalCta: LandingFinalCta) => void;
}) {
  return (
    <EditorCard title="Cierre" description="CTA final de la portada.">
      <TextField label="Título" value={finalCta.title} maxLength={200} onChange={(title) => onChange({ ...finalCta, title })} />
      <TextField label="Descripción" value={finalCta.description} maxLength={900} multiline onChange={(description) => onChange({ ...finalCta, description })} />
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField label="Botón principal: texto" value={finalCta.primaryLabel} maxLength={120} onChange={(primaryLabel) => onChange({ ...finalCta, primaryLabel })} />
        <TextField label="Botón principal: destino" value={finalCta.primaryHref} maxLength={300} onChange={(primaryHref) => onChange({ ...finalCta, primaryHref })} />
        <TextField label="Botón secundario: texto" value={finalCta.secondaryLabel} maxLength={120} onChange={(secondaryLabel) => onChange({ ...finalCta, secondaryLabel })} />
        <TextField
          label="Botón secundario: destino"
          value={finalCta.secondaryHref ?? ""}
          maxLength={300}
          hint="Vacío = se muestra como texto (sin enlace)."
          onChange={(secondaryHref) => onChange({ ...finalCta, secondaryHref: secondaryHref.trim() === "" ? null : secondaryHref })}
        />
      </div>
    </EditorCard>
  );
}
