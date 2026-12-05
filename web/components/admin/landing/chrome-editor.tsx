"use client";

/**
 * Editor del chrome de la portada: menú del header y pie de página.
 */

import { IconPicker } from "./icon-picker";
import { EditorCard, HrefField, ItemList, TextField, ToggleField } from "./fields";
import type { LandingChrome, LandingLink, LandingNavItem } from "@/lib/types/landing";

export function ChromeEditor({
  chrome,
  onChange,
}: {
  chrome: LandingChrome;
  onChange: (chrome: LandingChrome) => void;
}) {
  const setNav = (patch: Partial<LandingChrome["nav"]>) =>
    onChange({ ...chrome, nav: { ...chrome.nav, ...patch } });

  const setFooter = (patch: Partial<LandingChrome["footer"]>) =>
    onChange({ ...chrome, footer: { ...chrome.footer, ...patch } });

  return (
    <div className="flex flex-col gap-4">
      <EditorCard title="Encabezado" description="Marca, menú y etiquetas de sesión.">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Monograma de la marca" value={chrome.nav.brandLetter} maxLength={2} onChange={(brandLetter) => setNav({ brandLetter })} />
          <TextField label="Nombre de la marca" value={chrome.nav.brandName} maxLength={120} onChange={(brandName) => setNav({ brandName })} />
          <TextField label="Botón de inicio de sesión" value={chrome.nav.loginLabel} maxLength={120} onChange={(loginLabel) => setNav({ loginLabel })} />
          <TextField label="Etiqueta del menú de panel" value={chrome.nav.panelLabel} maxLength={120} onChange={(panelLabel) => setNav({ panelLabel })} />
          <TextField label="Botón de cerrar sesión" value={chrome.nav.logoutLabel} maxLength={120} onChange={(logoutLabel) => setNav({ logoutLabel })} />
        </div>

        <ItemList
          title="Enlaces del menú"
          items={chrome.nav.items}
          onChange={(items) => setNav({ items })}
          createItem={() => ({ label: "", href: "/tutores", hidden: false })}
          max={8}
          addLabel="Añadir enlace"
          renderItem={(item, update) => (
            <NavItemFields item={item} update={update} />
          )}
        />
      </EditorCard>

      <EditorCard title="Pie de página" description="Marca, distintivos, columnas y cierre.">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <TextField label="Monograma" value={chrome.footer.brandLetter} maxLength={2} onChange={(brandLetter) => setFooter({ brandLetter })} />
          <TextField label="Nombre de la marca" value={chrome.footer.brandName} maxLength={120} onChange={(brandName) => setFooter({ brandName })} />
        </div>
        <TextField label="Descripción" value={chrome.footer.description} maxLength={900} multiline onChange={(description) => setFooter({ description })} />
        <TextField
          label="Línea de copyright"
          value={chrome.footer.copyright}
          maxLength={120}
          onChange={(copyright) => setFooter({ copyright })}
          hint="Usa {year} para insertar el año actual automáticamente."
        />
        <TextField label="Nota final" value={chrome.footer.footnote} maxLength={120} onChange={(footnote) => setFooter({ footnote })} />

        <ItemList
          title="Distintivos"
          items={chrome.footer.badges}
          onChange={(badges) => setFooter({ badges })}
          createItem={() => ({ icon: "star", text: "" })}
          max={4}
          addLabel="Añadir distintivo"
          renderItem={(badge, update) => (
            <div className="flex flex-col gap-3">
              <TextField label="Texto" value={badge.text} maxLength={120} onChange={(text) => update({ text })} />
              <IconPicker value={badge.icon} allowEmpty={false} onChange={(icon) => update({ icon: icon ?? "star" })} />
            </div>
          )}
        />

        <ItemList
          title="Columnas"
          items={chrome.footer.columns}
          onChange={(columns) => setFooter({ columns })}
          createItem={() => ({ title: "", links: [] })}
          max={6}
          addLabel="Añadir columna"
          renderItem={(column, update) => (
            <div className="flex flex-col gap-3">
              <TextField label="Título de la columna" value={column.title} maxLength={120} onChange={(title) => update({ title })} />
              <ItemList
                title="Enlaces"
                items={column.links}
                onChange={(links) => update({ links })}
                createItem={() => ({ label: "", href: null, hidden: false })}
                max={8}
                addLabel="Añadir enlace"
                renderItem={(link, updateLink) => (
                  <FooterLinkFields link={link} update={updateLink} />
                )}
              />
            </div>
          )}
        />
      </EditorCard>
    </div>
  );
}

/** Texto + destino + visibilidad de un enlace del menú. */
function NavItemFields({
  item,
  update,
}: {
  item: LandingNavItem;
  update: (patch: Partial<LandingNavItem>) => void;
}) {
  const hidden = item.hidden ?? false;

  return (
    <div className="flex flex-col gap-3">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <TextField label="Texto" value={item.label} maxLength={120} onChange={(label) => update({ label })} />
        <HrefField label="Destino" value={item.href} onChange={(href) => update({ href })} />
      </div>
      <ToggleField
        label="Visible en el sitio"
        description="Apagado: el enlace se conserva aquí pero no se muestra en el menú."
        checked={!hidden}
        onChange={(visible) => update({ hidden: !visible })}
      />
    </div>
  );
}

/** Texto + destino + visibilidad de un enlace del pie. */
function FooterLinkFields({
  link,
  update,
}: {
  link: LandingLink;
  update: (patch: Partial<LandingLink>) => void;
}) {
  const hidden = link.hidden ?? false;

  return (
    <div className="flex flex-col gap-3">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <TextField label="Texto" value={link.label} maxLength={120} onChange={(label) => update({ label })} />
        <HrefField
          label="Destino"
          value={link.href}
          hint="Vacío = solo texto (sin enlace)."
          onChange={(href) => update({ href })}
        />
      </div>
      <ToggleField
        label="Visible en el sitio"
        description="Apagado: el enlace se conserva aquí pero no se muestra en el pie."
        checked={!hidden}
        onChange={(visible) => update({ hidden: !visible })}
      />
    </div>
  );
}
