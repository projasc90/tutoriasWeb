"use client";

/**
 * Editores de las secciones superiores de la portada: hero, franja de
 * instituciones y pilares de excelencia.
 */

import { useEffect, useRef, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { IconPicker, KeySelect } from "./icon-picker";
import { EditorCard, ItemList, StringListField, TextField, ToggleField } from "./fields";
import { INSTITUTION_TONE_OPTIONS } from "@/lib/landing/tones";
import { landingHeroImageUrl, uploadLandingHeroImage } from "@/lib/api";
import type { LandingHero, LandingRigor, LandingTrustStrip } from "@/lib/types/landing";

/** Tipos aceptados por la whitelist del blob y el validador del API. */
const ACCEPTED_IMAGE_EXTENSIONS = [".jpg", ".jpeg", ".png", ".webp"];
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

export function HeroEditor({
  hero,
  onChange,
  token,
}: {
  hero: LandingHero;
  onChange: (hero: LandingHero) => void;
  /** JWT del Admin: necesario para subir la imagen del recuadro. */
  token: string;
}) {
  const setSearch = (patch: Partial<LandingHero["search"]>) =>
    onChange({ ...hero, search: { ...hero.search, ...patch } });

  const setShowcase = (patch: Partial<LandingHero["showcase"]>) =>
    onChange({ ...hero, showcase: { ...hero.showcase, ...patch } });

  const inputRef = useRef<HTMLInputElement>(null);
  const [uploading, setUploading] = useState(false);
  const [imageError, setImageError] = useState<string | null>(null);
  /**
   * Vista previa inmediata del archivo recién subido. La ruta del storage aún no
   * está en el documento guardado, así que el endpoint público devolvería 404
   * hasta guardar: sin esto el Admin creía que la subida había fallado.
   */
  const [localPreview, setLocalPreview] = useState<string | null>(null);

  // Libera el object URL anterior al reemplazarlo o al desmontar.
  useEffect(() => {
    return () => {
      if (localPreview) URL.revokeObjectURL(localPreview);
    };
  }, [localPreview]);

  const imagePath = hero.showcase.imagePath ?? null;
  // Prioridad: archivo recién subido → URL externa → endpoint que sirve la
  // imagen vigente del documento.
  const previewSrc = localPreview
    ? localPreview
    : imagePath
      ? /^https?:\/\//i.test(imagePath)
        ? imagePath
        : landingHeroImageUrl(imagePath)
      : null;

  const handleFile = async (file: File | null) => {
    setImageError(null);
    if (!file) return;

    const extension = `.${file.name.split(".").pop()?.toLowerCase() ?? ""}`;
    if (!ACCEPTED_IMAGE_EXTENSIONS.includes(extension)) {
      setImageError("Formato no permitido: usa JPEG, PNG o WebP.");
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      setImageError("La imagen supera el máximo de 5 MB.");
      return;
    }

    setUploading(true);
    const result = await uploadLandingHeroImage(token, file);
    setUploading(false);

    if (!result.ok) {
      setImageError(result.error);
      return;
    }

    setLocalPreview(URL.createObjectURL(file));
    setShowcase({ imagePath: result.data.storagePath });
    // Permite volver a elegir el mismo archivo (el input conserva el valor).
    if (inputRef.current) inputRef.current.value = "";
  };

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

      <EditorCard
        title="Recuadro del hero"
        description="Imagen y contenido de la tarjeta que acompaña al titular."
      >
        <div className="flex flex-col gap-3">
          <span className="text-label-md font-semibold text-on-surface">Imagen</span>

          {previewSrc ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={previewSrc}
              alt="Vista previa de la imagen del recuadro"
              className="h-40 w-full rounded-lg border border-outline-variant object-cover"
            />
          ) : (
            <div className="flex h-40 w-full flex-col items-center justify-center gap-1 rounded-lg border border-dashed border-outline-variant bg-surface-container-low text-on-surface-variant">
              <MaterialIcon name="image" className="text-[28px]" aria-hidden="true" />
              <span className="text-label-sm">Sin imagen: se usa el degradado de la portada.</span>
            </div>
          )}

          <div className="flex flex-wrap items-center gap-2">
            <input
              ref={inputRef}
              id="hero-image-file"
              type="file"
              accept={ACCEPTED_IMAGE_EXTENSIONS.join(",")}
              className="sr-only"
              onChange={(e) => void handleFile(e.target.files?.[0] ?? null)}
            />
            <button
              type="button"
              onClick={() => inputRef.current?.click()}
              disabled={uploading}
              className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant disabled:opacity-60"
            >
              <MaterialIcon
                name={uploading ? "progress_activity" : "upload"}
                className={`text-[18px] ${uploading ? "animate-spin" : ""}`}
              />
              {uploading ? "Subiendo…" : imagePath ? "Reemplazar imagen" : "Subir imagen"}
            </button>
            {imagePath ? (
              <button
                type="button"
                onClick={() => {
                  if (localPreview) {
                    URL.revokeObjectURL(localPreview);
                    setLocalPreview(null);
                  }
                  setShowcase({ imagePath: null });
                }}
                className="inline-flex items-center gap-1.5 rounded-lg border border-outline-variant px-4 py-2 text-label-md font-semibold text-on-surface hover:bg-surface-container-low"
              >
                <MaterialIcon name="delete" className="text-[18px]" />
                Quitar imagen
              </button>
            ) : null}
          </div>

          <p className="text-label-sm text-on-surface-variant">
            JPEG, PNG o WebP de hasta 5 MB. La imagen es pública (se ve en la portada).
          </p>
          {localPreview ? (
            <p className="text-label-sm font-semibold text-primary">
              Imagen subida. Pulsa «Guardar cambios» para publicarla en la portada.
            </p>
          ) : null}
          {imageError ? (
            <p role="alert" className="text-label-md text-error">{imageError}</p>
          ) : null}
        </div>

        <ToggleField
          label="Píldora «En Vivo»"
          description="El distintivo rojo con la etiqueta de sesión en directo."
          checked={hero.showcase.showLiveLabel ?? true}
          onChange={(showLiveLabel) => setShowcase({ showLiveLabel })}
        />
        <ToggleField
          label="Tarjeta de la sesión"
          description="El recuadro inferior con iniciales, materia y estado."
          checked={hero.showcase.showSessionCard ?? true}
          onChange={(showSessionCard) => setShowcase({ showSessionCard })}
        />
        <ToggleField
          label="Calificación real"
          description="Muestra la media de estrellas de todas las reseñas y cuántas hay. El valor se calcula solo; si aún no hay reseñas, el badge no aparece."
          checked={hero.showcase.showRating ?? true}
          onChange={(showRating) => setShowcase({ showRating })}
        />
      </EditorCard>

      <EditorCard
        title="Buscador"
        description="Al enviar, lleva a la ruta indicada con la materia y la disponibilidad elegidas. El destino por defecto es /tutores."
      >
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Etiqueta de materia" value={hero.search.subjectLabel} maxLength={120} onChange={(subjectLabel) => setSearch({ subjectLabel })} />
          <TextField label="Placeholder de materia" value={hero.search.subjectPlaceholder} maxLength={120} onChange={(subjectPlaceholder) => setSearch({ subjectPlaceholder })} />
          <TextField label="Materia por defecto" value={hero.search.subjectDefault} maxLength={120} onChange={(subjectDefault) => setSearch({ subjectDefault })} />
          <TextField label="Etiqueta de disponibilidad" value={hero.search.availabilityLabel} maxLength={120} onChange={(availabilityLabel) => setSearch({ availabilityLabel })} />
          <TextField label="Etiqueta «frecuentes»" value={hero.search.frequentLabel} maxLength={120} onChange={(frequentLabel) => setSearch({ frequentLabel })} />
          <TextField label="Texto del botón" value={hero.search.submitLabel} maxLength={120} onChange={(submitLabel) => setSearch({ submitLabel })} />
          <TextField label="Destino del botón" value={hero.search.submitHref} maxLength={300} hint="Ruta interna, p. ej. /tutores" onChange={(submitHref) => setSearch({ submitHref })} />
        </div>
        <p className="text-label-sm text-outline">
          Las opciones de disponibilidad deben usar el vocabulario del directorio:
          «Hoy», «Esta semana» o «Fines de semana» (el hero acepta «Hoy mismo» como sinónimo).
        </p>
        <StringListField label="Opciones de disponibilidad" values={hero.search.availabilityOptions} max={6} onChange={(availabilityOptions) => setSearch({ availabilityOptions })} />
        <StringListField label="Materias frecuentes" values={hero.search.frequentTags} max={8} onChange={(frequentTags) => setSearch({ frequentTags })} />
      </EditorCard>

      <EditorCard title="Tarjetas flotantes" description="Decoración del hero (no son datos reales).">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Sesión: etiqueta superior" value={hero.showcase.sessionEyebrow} maxLength={120} onChange={(sessionEyebrow) => setShowcase({ sessionEyebrow })} />
          <TextField label="Sesión: título" value={hero.showcase.sessionTitle} maxLength={120} onChange={(sessionTitle) => setShowcase({ sessionTitle })} />
          <TextField label="Sesión: iniciales" value={hero.showcase.sessionInitials} maxLength={4} onChange={(sessionInitials) => setShowcase({ sessionInitials })} />
          <TextField label="Sesión: etiqueta en vivo" value={hero.showcase.liveLabel} maxLength={120} onChange={(liveLabel) => setShowcase({ liveLabel })} />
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
