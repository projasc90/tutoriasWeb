"use client";

/**
 * Editor de la página /ayuda: titular, introducción, preguntas frecuentes y el
 * bloque final de contacto.
 *
 * Las preguntas reutilizan el par pregunta/respuesta de la portada
 * (`LandingFaqItem`), así que el formulario es el mismo patrón del `FaqEditor`.
 * Los dos botones del cierre («Buscar tutores», «Leer los términos») son UI
 * fija de la página y no se editan: apuntan a rutas internas que no cambian.
 */

import { EditorCard, ItemList, TextField } from "./fields";
import type { LandingHelp } from "@/lib/types/landing";

export function HelpEditor({
  help,
  onChange,
}: {
  help: LandingHelp;
  onChange: (help: LandingHelp) => void;
}) {
  return (
    <EditorCard
      title="Preguntas frecuentes (/ayuda)"
      description="Contenido de la página de ayuda. Las respuestas son texto plano."
    >
      <TextField
        label="Titular"
        value={help.title}
        maxLength={200}
        onChange={(title) => onChange({ ...help, title })}
      />
      <TextField
        label="Introducción"
        value={help.intro}
        maxLength={900}
        multiline
        onChange={(intro) => onChange({ ...help, intro })}
      />

      <ItemList
        title="Preguntas"
        items={help.items}
        onChange={(items) => onChange({ ...help, items })}
        createItem={() => ({ question: "", answer: "" })}
        max={30}
        addLabel="Añadir pregunta"
        renderItem={(item, update) => (
          <div className="flex flex-col gap-3">
            <TextField
              label="Pregunta"
              value={item.question}
              maxLength={200}
              onChange={(question) => update({ question })}
            />
            <TextField
              label="Respuesta"
              value={item.answer}
              maxLength={900}
              multiline
              onChange={(answer) => update({ answer })}
            />
          </div>
        )}
      />

      <TextField
        label="Título del bloque de contacto"
        value={help.contactTitle}
        maxLength={200}
        onChange={(contactTitle) => onChange({ ...help, contactTitle })}
      />
      <TextField
        label="Texto del bloque de contacto"
        value={help.contactDescription}
        maxLength={900}
        multiline
        onChange={(contactDescription) => onChange({ ...help, contactDescription })}
      />
    </EditorCard>
  );
}
