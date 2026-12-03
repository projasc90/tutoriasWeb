"use client";

/**
 * Editores de las secciones intermedias: catálogo de disciplinas, tutores
 * destacados, paso a paso y testimonios.
 */

import { IconPicker, KeySelect } from "./icon-picker";
import { EditorCard, ItemList, StringListField, TextField } from "./fields";
import { TESTIMONIAL_TONE_OPTIONS } from "@/lib/landing/tones";
import type {
  LandingDisciplineVariant,
  LandingDisciplines,
  LandingMentors,
  LandingSteps,
  LandingTestimonials,
} from "@/lib/types/landing";

const VARIANT_OPTIONS: readonly { value: LandingDisciplineVariant; label: string }[] = [
  { value: "default", label: "Normal" },
  { value: "featured", label: "Destacada" },
];

export function DisciplinesEditor({
  disciplines,
  onChange,
}: {
  disciplines: LandingDisciplines;
  onChange: (disciplines: LandingDisciplines) => void;
}) {
  return (
    <EditorCard title="Catálogo de disciplinas" description="Tarjetas del catálogo; una puede ir destacada.">
      <TextField label="Antetítulo" value={disciplines.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...disciplines, eyebrow })} />
      <TextField label="Título" value={disciplines.title} maxLength={200} onChange={(title) => onChange({ ...disciplines, title })} />
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField label="Enlace: texto" value={disciplines.linkLabel} maxLength={120} onChange={(linkLabel) => onChange({ ...disciplines, linkLabel })} />
        <TextField label="Enlace: destino" value={disciplines.linkHref} maxLength={300} onChange={(linkHref) => onChange({ ...disciplines, linkHref })} />
      </div>
      <ItemList
        title="Tarjetas"
        items={disciplines.cards}
        onChange={(cards) => onChange({ ...disciplines, cards })}
        createItem={() => ({
          icon: "school",
          countLabel: "",
          title: "",
          description: "",
          tags: [],
          variant: "default" as LandingDisciplineVariant,
          footerLabel: null,
          footerIcon: null,
        })}
        max={12}
        addLabel="Añadir tarjeta"
        renderItem={(card, update) => (
          <div className="flex flex-col gap-3">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Título" value={card.title} maxLength={200} onChange={(title) => update({ title })} />
              <TextField label="Etiqueta de conteo" value={card.countLabel} maxLength={120} placeholder="42 Tutores" onChange={(countLabel) => update({ countLabel })} />
            </div>
            <TextField label="Descripción" value={card.description} maxLength={900} multiline onChange={(description) => update({ description })} />
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <KeySelect
                label="Variante"
                value={card.variant}
                options={VARIANT_OPTIONS}
                onChange={(variant) => update({ variant })}
              />
              <IconPicker label="Icono" value={card.icon} allowEmpty={false} onChange={(icon) => update({ icon: icon ?? "school" })} />
            </div>
            <StringListField label="Etiquetas" values={card.tags} max={6} onChange={(tags) => update({ tags })} />
            {card.variant === "featured" ? (
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <TextField
                  label="Pie: texto (opcional)"
                  value={card.footerLabel ?? ""}
                  maxLength={120}
                  onChange={(footerLabel) => update({ footerLabel: footerLabel.trim() === "" ? null : footerLabel })}
                />
                <IconPicker label="Pie: icono" value={card.footerIcon} onChange={(footerIcon) => update({ footerIcon })} />
              </div>
            ) : null}
          </div>
        )}
      />
    </EditorCard>
  );
}

export function MentorsEditor({
  mentors,
  onChange,
}: {
  mentors: LandingMentors;
  onChange: (mentors: LandingMentors) => void;
}) {
  return (
    <EditorCard title="Docentes destacados" description="Textos de la sección; los tutores salen del catálogo real.">
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <TextField label="Antetítulo" value={mentors.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...mentors, eyebrow })} />
        <TextField label="Título" value={mentors.title} maxLength={200} onChange={(title) => onChange({ ...mentors, title })} />
        <TextField
          label="Plantilla de conteo"
          value={mentors.countTemplate}
          maxLength={120}
          hint="Usa {count} para el total de tutores."
          onChange={(countTemplate) => onChange({ ...mentors, countTemplate })}
        />
        <TextField label="Conteo alternativo" value={mentors.fallbackCountLabel} maxLength={120} onChange={(fallbackCountLabel) => onChange({ ...mentors, fallbackCountLabel })} />
        <TextField label="Texto sin tutores" value={mentors.emptyText} maxLength={120} onChange={(emptyText) => onChange({ ...mentors, emptyText })} />
        <TextField label="Texto de error" value={mentors.errorText} maxLength={120} onChange={(errorText) => onChange({ ...mentors, errorText })} />
        <TextField label="Botón de error" value={mentors.errorCtaLabel} maxLength={120} onChange={(errorCtaLabel) => onChange({ ...mentors, errorCtaLabel })} />
        <TextField label="Botón de la tarjeta" value={mentors.cardCtaLabel} maxLength={120} onChange={(cardCtaLabel) => onChange({ ...mentors, cardCtaLabel })} />
        <TextField label="Etiqueta de próximo cupo" value={mentors.nextSlotLabel} maxLength={120} onChange={(nextSlotLabel) => onChange({ ...mentors, nextSlotLabel })} />
        <TextField label="Sin cupo disponible" value={mentors.nextSlotFallback} maxLength={120} onChange={(nextSlotFallback) => onChange({ ...mentors, nextSlotFallback })} />
      </div>
    </EditorCard>
  );
}

export function StepsEditor({
  steps,
  onChange,
}: {
  steps: LandingSteps;
  onChange: (steps: LandingSteps) => void;
}) {
  return (
    <EditorCard title="Paso a paso" description="El número de cada paso se calcula automáticamente.">
      <TextField label="Antetítulo" value={steps.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...steps, eyebrow })} />
      <TextField label="Título" value={steps.title} maxLength={200} onChange={(title) => onChange({ ...steps, title })} />
      <TextField label="Subtítulo" value={steps.subtitle} maxLength={900} multiline onChange={(subtitle) => onChange({ ...steps, subtitle })} />
      <ItemList
        title="Pasos"
        items={steps.items}
        onChange={(items) => onChange({ ...steps, items })}
        createItem={() => ({ title: "", description: "", icon: "tune", footnote: "" })}
        max={6}
        addLabel="Añadir paso"
        renderItem={(step, update) => (
          <div className="flex flex-col gap-3">
            <TextField label="Título" value={step.title} maxLength={200} onChange={(title) => update({ title })} />
            <TextField label="Descripción" value={step.description} maxLength={900} multiline onChange={(description) => update({ description })} />
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Pie de tarjeta" value={step.footnote} maxLength={120} onChange={(footnote) => update({ footnote })} />
              <IconPicker label="Icono" value={step.icon} allowEmpty={false} onChange={(icon) => update({ icon: icon ?? "tune" })} />
            </div>
          </div>
        )}
      />
    </EditorCard>
  );
}

export function TestimonialsEditor({
  testimonials,
  onChange,
}: {
  testimonials: LandingTestimonials;
  onChange: (testimonials: LandingTestimonials) => void;
}) {
  return (
    <EditorCard
      title="Testimonios"
      description="Se ocultan con el interruptor de la sección. Si no hay testimonios, la sección no se muestra."
    >
      <TextField label="Antetítulo" value={testimonials.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...testimonials, eyebrow })} />
      <TextField label="Título" value={testimonials.title} maxLength={200} onChange={(title) => onChange({ ...testimonials, title })} />
      <TextField label="Subtítulo" value={testimonials.subtitle} maxLength={900} multiline onChange={(subtitle) => onChange({ ...testimonials, subtitle })} />
      <ItemList
        title="Testimonios"
        items={testimonials.items}
        onChange={(items) => onChange({ ...testimonials, items })}
        createItem={() => ({ quote: "", name: "", context: "", initials: "", tone: "primaryFixed" })}
        max={12}
        addLabel="Añadir testimonio"
        renderItem={(item, update) => (
          <div className="flex flex-col gap-3">
            <TextField label="Cita" value={item.quote} maxLength={900} multiline onChange={(quote) => update({ quote })} />
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Nombre" value={item.name} maxLength={120} onChange={(name) => update({ name })} />
              <TextField label="Contexto" value={item.context} maxLength={120} onChange={(context) => update({ context })} />
              <TextField label="Iniciales" value={item.initials} maxLength={4} onChange={(initials) => update({ initials })} />
              <KeySelect label="Color del avatar" value={item.tone} options={TESTIMONIAL_TONE_OPTIONS} onChange={(tone) => update({ tone })} />
            </div>
          </div>
        )}
      />
    </EditorCard>
  );
}
