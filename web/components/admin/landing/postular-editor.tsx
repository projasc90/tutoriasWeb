"use client";

/**
 * Editor de la columna de contexto de /postular: insignia, titular, párrafo y
 * ventajas. Vive en el mismo documento que la portada, así que se guarda con el
 * mismo botón; aquí solo se edita el nodo `postular`.
 *
 * Los iconos de las ventajas se eligen del catálogo permitido (`IconPicker`,
 * espejo de la whitelist del backend): si se aceptara texto libre, un nombre
 * inválido guardaría una fila que el validador del API rechaza.
 */

import { EditorCard, ItemList, TextField } from "./fields";
import { IconPicker } from "./icon-picker";
import type { LandingPostular } from "@/lib/types/landing";

export function PostularEditor({
  postular,
  onChange,
}: {
  postular: LandingPostular;
  onChange: (postular: LandingPostular) => void;
}) {
  return (
    <EditorCard
      title="Página Postular"
      description="Columna izquierda de la página de postulación. El formulario no se edita aquí."
    >
      <TextField
        label="Insignia"
        value={postular.badge}
        maxLength={120}
        onChange={(badge) => onChange({ ...postular, badge })}
      />
      <TextField
        label="Titular"
        value={postular.title}
        maxLength={200}
        multiline
        onChange={(title) => onChange({ ...postular, title })}
      />
      <TextField
        label="Párrafo introductorio"
        value={postular.description}
        maxLength={900}
        multiline
        onChange={(description) => onChange({ ...postular, description })}
      />

      <ItemList
        title="Ventajas"
        items={postular.perks}
        onChange={(perks) => onChange({ ...postular, perks })}
        createItem={() => ({ icon: "verified_user", text: "" })}
        max={6}
        addLabel="Añadir ventaja"
        renderItem={(perk, update) => (
          <div className="flex flex-col gap-3">
            <TextField
              label="Texto"
              value={perk.text}
              maxLength={120}
              onChange={(text) => update({ text })}
            />
            <IconPicker
              value={perk.icon}
              allowEmpty={false}
              onChange={(icon) => update({ icon: icon ?? "verified_user" })}
            />
          </div>
        )}
      />
    </EditorCard>
  );
}
