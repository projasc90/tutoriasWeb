"use client";

/**
 * Editores de las secciones superiores de la portada: hero, franja de
 * instituciones y pilares de excelencia.
 */

import { IconPicker, KeySelect } from "./icon-picker";
import { EditorCard, ItemList, StringListField, TextField } from "./fields";
import { INSTITUTION_TONE_OPTIONS } from "@/lib/landing/tones";
import type { LandingHero, LandingRigor, LandingTrustStrip } from "@/lib/types/landing";

export function HeroEditor({
  hero,
  onChange,
}: {
  hero: LandingHero;
  onChange: (hero: LandingHero) => void;
}) {
  const setSearch = (patch: Partial<LandingHero["search"]>) =>
    onChange({ ...hero, search: { ...hero.search, ...patch } });

  const setShowcase = (patch: Partial<LandingHero["showcase"]>) =>
    onChange({ ...hero, showcase: { ...hero.showcase, ...patch } });

  return (
    <div className="flex flex-col gap-4">
      <EditorCard title="Titular y subtítulo">
        <TextField label="Antetítulo" value={hero.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...hero, eyebrow })} />
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Título (parte 1)" value={hero.titleLead} maxLength={200} onChange={(titleLead) => onChange({ ...hero, titleLead })} />
          <TextField label="Título (resaltado)" value={hero.titleHighlight} maxLength={120} onChange={(titleHighlight) => onChange({ ...hero, titleHighlight })} />
        </div>
        <TextField label="Título (cierre)" value={hero.titleTail} maxLength={120} onChange={(titleTail) => onChange({ ...hero, titleTail })} hint="Va después del resaltado; puede ser solo «.»" />
        <TextField label="Subtítulo" value={hero.subtitle} maxLength={900} multiline onChange={(subtitle) => onChange({ ...hero, subtitle })} />
        <ItemList
          title="Distintivos"
          items={hero.badges}
          onChange={(badges) => onChange({ ...hero, badges })}
          createItem={() => ({ icon: "check_circle", text: "" })}
          max={4}
          addLabel="Añadir distintivo"
          renderItem={(badge, update) => (
            <div className="flex flex-col gap-3">
              <TextField label="Texto" value={badge.text} maxLength={120} onChange={(text) => update({ text })} />
              <IconPicker value={badge.icon} allowEmpty={false} onChange={(icon) => update({ icon: icon ?? "check_circle" })} />
            </div>
          )}
        />
      </EditorCard>

      <EditorCard title="Buscador" description="Solo presentación: la búsqueda real vive en /tutores.">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Etiqueta de materia" value={hero.search.subjectLabel} maxLength={120} onChange={(subjectLabel) => setSearch({ subjectLabel })} />
          <TextField label="Placeholder de materia" value={hero.search.subjectPlaceholder} maxLength={120} onChange={(subjectPlaceholder) => setSearch({ subjectPlaceholder })} />
          <TextField label="Materia por defecto" value={hero.search.subjectDefault} maxLength={120} onChange={(subjectDefault) => setSearch({ subjectDefault })} />
          <TextField label="Etiqueta de nivel" value={hero.search.levelLabel} maxLength={120} onChange={(levelLabel) => setSearch({ levelLabel })} />
          <TextField label="Etiqueta de disponibilidad" value={hero.search.availabilityLabel} maxLength={120} onChange={(availabilityLabel) => setSearch({ availabilityLabel })} />
          <TextField label="Etiqueta «frecuentes»" value={hero.search.frequentLabel} maxLength={120} onChange={(frequentLabel) => setSearch({ frequentLabel })} />
          <TextField label="Texto del botón" value={hero.search.submitLabel} maxLength={120} onChange={(submitLabel) => setSearch({ submitLabel })} />
          <TextField label="Destino del botón" value={hero.search.submitHref} maxLength={300} hint="Ruta interna, p. ej. /tutores" onChange={(submitHref) => setSearch({ submitHref })} />
        </div>
        <StringListField label="Opciones de nivel académico" values={hero.search.levelOptions} max={8} onChange={(levelOptions) => setSearch({ levelOptions })} />
        <StringListField label="Opciones de disponibilidad" values={hero.search.availabilityOptions} max={6} onChange={(availabilityOptions) => setSearch({ availabilityOptions })} />
        <StringListField label="Materias frecuentes" values={hero.search.frequentTags} max={8} onChange={(frequentTags) => setSearch({ frequentTags })} />
      </EditorCard>

      <EditorCard title="Tarjetas flotantes" description="Decoración del hero (no son datos reales).">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Sesión: etiqueta superior" value={hero.showcase.sessionEyebrow} maxLength={120} onChange={(sessionEyebrow) => setShowcase({ sessionEyebrow })} />
          <TextField label="Sesión: título" value={hero.showcase.sessionTitle} maxLength={120} onChange={(sessionTitle) => setShowcase({ sessionTitle })} />
          <TextField label="Sesión: iniciales" value={hero.showcase.sessionInitials} maxLength={4} onChange={(sessionInitials) => setShowcase({ sessionInitials })} />
          <TextField label="Sesión: etiqueta en vivo" value={hero.showcase.liveLabel} maxLength={120} onChange={(liveLabel) => setShowcase({ liveLabel })} />
          <TextField label="Calificación" value={hero.showcase.ratingValue} maxLength={120} onChange={(ratingValue) => setShowcase({ ratingValue })} />
          <TextField label="Nota de la calificación" value={hero.showcase.ratingCaption} maxLength={120} onChange={(ratingCaption) => setShowcase({ ratingCaption })} />
          <TextField label="Tarjeta rápida: título" value={hero.showcase.instantTitle} maxLength={120} onChange={(instantTitle) => setShowcase({ instantTitle })} />
          <TextField label="Tarjeta rápida: subtítulo" value={hero.showcase.instantSubtitle} maxLength={120} onChange={(instantSubtitle) => setShowcase({ instantSubtitle })} />
        </div>
      </EditorCard>
    </div>
  );
}

export function TrustStripEditor({
  trust,
  onChange,
}: {
  trust: LandingTrustStrip;
  onChange: (trust: LandingTrustStrip) => void;
}) {
  return (
    <EditorCard
      title="Franja de instituciones"
      description="Siglas, nombre, color e icono de cada institución. El salto de línea del nombre se reemplaza con «\n»."
    >
      <TextField label="Antetítulo" value={trust.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...trust, eyebrow })} />
      <TextField label="Título" value={trust.title} maxLength={200} onChange={(title) => onChange({ ...trust, title })} />
      <ItemList
        title="Instituciones"
        items={trust.institutions}
        onChange={(institutions) => onChange({ ...trust, institutions })}
        createItem={() => ({ acronym: "", name: "", tone: "primary", icon: null })}
        max={12}
        addLabel="Añadir institución"
        renderItem={(inst, update) => (
          <div className="flex flex-col gap-3">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Siglas" value={inst.acronym} maxLength={120} onChange={(acronym) => update({ acronym })} />
              <TextField label="Nombre" value={inst.name} maxLength={120} multiline onChange={(name) => update({ name })} />
            </div>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <KeySelect label="Color" value={inst.tone} options={INSTITUTION_TONE_OPTIONS} onChange={(tone) => update({ tone })} />
              <IconPicker label="Icono (opcional)" value={inst.icon} onChange={(icon) => update({ icon })} />
            </div>
          </div>
        )}
      />
    </EditorCard>
  );
}

export function RigorEditor({
  rigor,
  onChange,
}: {
  rigor: LandingRigor;
  onChange: (rigor: LandingRigor) => void;
}) {
  return (
    <EditorCard title="Excelencia académica" description="Pilares con icono, insignia opcional y pie de tarjeta.">
      <TextField label="Antetítulo" value={rigor.eyebrow} maxLength={120} onChange={(eyebrow) => onChange({ ...rigor, eyebrow })} />
      <TextField label="Título" value={rigor.title} maxLength={200} onChange={(title) => onChange({ ...rigor, title })} />
      <TextField label="Subtítulo" value={rigor.subtitle} maxLength={900} multiline onChange={(subtitle) => onChange({ ...rigor, subtitle })} />
      <ItemList
        title="Pilares"
        items={rigor.pillars}
        onChange={(pillars) => onChange({ ...rigor, pillars })}
        createItem={() => ({
          icon: "verified",
          title: "",
          badge: null,
          description: "",
          footerLabel: "",
          footerIcon: "check_circle",
        })}
        max={8}
        addLabel="Añadir pilar"
        renderItem={(pillar, update) => (
          <div className="flex flex-col gap-3">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Título" value={pillar.title} maxLength={200} onChange={(title) => update({ title })} />
              <TextField
                label="Insignia (opcional)"
                value={pillar.badge ?? ""}
                maxLength={120}
                onChange={(badge) => update({ badge: badge.trim() === "" ? null : badge })}
              />
            </div>
            <TextField label="Descripción" value={pillar.description} maxLength={900} multiline onChange={(description) => update({ description })} />
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <TextField label="Pie: texto" value={pillar.footerLabel} maxLength={120} onChange={(footerLabel) => update({ footerLabel })} />
              <IconPicker label="Pie: icono" value={pillar.footerIcon} allowEmpty={false} onChange={(footerIcon) => update({ footerIcon: footerIcon ?? "check_circle" })} />
            </div>
            <IconPicker label="Icono principal" value={pillar.icon} allowEmpty={false} onChange={(icon) => update({ icon: icon ?? "verified" })} />
          </div>
        )}
      />
    </EditorCard>
  );
}
