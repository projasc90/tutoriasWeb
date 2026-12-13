"use client";

/**
 * Editor de una página legal (/terminos o /privacidad).
 *
 * Una sección = encabezado + párrafos + viñetas opcionales. El número que ve el
 * visitante («1.», «2.»…) lo genera el render a partir del orden, así que aquí
 * solo se escribe el texto: reordenar o insertar secciones no obliga a
 * renumerar nada a mano.
 *
 * La fecha de «Última actualización» no se edita: la sella el servidor y solo
 * avanza cuando el contenido de ESTA página cambia (guardar la portada no
 * reescribe la fecha de los términos). Aquí solo se muestra la vigente.
 */

import { EditorCard, ItemList, StringListField, TextField } from "./fields";
import { formatLegalDate } from "@/lib/landing/legal";
import type { LandingLegalBullet, LandingLegalPage } from "@/lib/types/landing";

/** Espejo de LandingContentValidator (MaxLegalParagraph). */
const MAX_LEGAL_PARAGRAPH = 2000;

export function LegalPageEditor({
  title,
  description,
  page,
  onChange,
}: {
  title: string;
  description: string;
  page: LandingLegalPage;
  onChange: (page: LandingLegalPage) => void;
}) {
  return (
    <EditorCard title={title} description={description}>
      <TextField
        label="Titular de la página"
        value={page.title}
        maxLength={200}
        onChange={(value) => onChange({ ...page, title: value })}
      />

      <p className="rounded-lg bg-surface-container-low p-3 text-label-sm text-on-surface-variant">
        Fecha publicada: <strong>{formatLegalDate(page.updatedAt)}</strong>. La pone el servidor y
        solo cambia cuando se modifica esta página.
      </p>

      <ItemList
        title="Secciones"
        items={page.sections}
        onChange={(sections) => onChange({ ...page, sections })}
        createItem={() => ({ heading: "", paragraphs: [""], bullets: null })}
        max={20}
        addLabel="Añadir sección"
        renderItem={(section, update, index) => (
          <div className="flex flex-col gap-3">
            <TextField
              label={`Encabezado ${index + 1}`}
              value={section.heading}
              maxLength={200}
              onChange={(heading) => update({ heading })}
            />

            <StringListField
              label="Párrafos"
              values={section.paragraphs}
              onChange={(paragraphs) => update({ paragraphs })}
              max={8}
              multiline
              maxLength={MAX_LEGAL_PARAGRAPH}
            />

            <ItemList<LandingLegalBullet>
              title="Viñetas (etiqueta en negrita)"
              items={section.bullets ?? []}
              onChange={(bullets) => update({ bullets: bullets.length > 0 ? bullets : null })}
              createItem={() => ({ label: "", text: "" })}
              max={10}
              addLabel="Añadir viñeta"
              renderItem={(bullet, updateBullet) => (
                <div className="flex flex-col gap-3">
                  <TextField
                    label="Etiqueta"
                    value={bullet.label}
                    maxLength={120}
                    onChange={(label) => updateBullet({ label })}
                  />
                  <TextField
                    label="Texto"
                    value={bullet.text}
                    maxLength={MAX_LEGAL_PARAGRAPH}
                    multiline
                    onChange={(text) => updateBullet({ text })}
                  />
                </div>
              )}
            />
          </div>
        )}
      />
    </EditorCard>
  );
}
