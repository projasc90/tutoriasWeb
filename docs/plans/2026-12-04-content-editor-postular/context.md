# Contexto — Editor de contenido con menú lateral y textos de `/postular`

**Fecha:** 2026-12-04 · **Versión de partida:** 0.25.0 · **Riesgo:** medio (contrato público compartido, una sola ruta pública afectada, sin migración)

## Solicitud

> «De la página postular quitar la información de ingresos promedio, eso no se requiere ahí,
> pero también se debe personalizar los textos de esa página, los del lado izquierdo, desde el
> menú de contenido del admin.
>
> Además, en la modificación de contenido se modifica el menú desde cada sección para que
> aparezca distinto según la sección de menú que se seleccione; la configuración del menú y pie
> de página debe ser global, una sección solo para eso dentro del menú de contenido del panel.
>
> Si es posible acomodar en ese menú de contenido del panel las secciones y orden al lado
> izquierdo en un bloque más pequeño y a la derecha la parte de modificación de la sección, pero
> que se muestre según se selecciona del menú de secciones y orden y no de los botones que al
> final son los mismos de las secciones.»

## Estado encontrado

| Área | Hallazgo |
|------|----------|
| CMS | `web/app/admin/landing/page.tsx` (285 líneas). Las secciones se elegían con **píldoras** (`content.sections.map`) y el formulario se resolvía con un `switch` sobre `activeSection`; el orden/visibilidad vivía en una tarjeta aparte («Secciones y orden», `SectionListEditor`), **duplicando** el listado de secciones en pantalla. |
| Menú y pie | Ya existentes y globales (`chrome.nav` + `chrome.footer`), pero se renderizaban **siempre al final** de la página, en una tarjeta propia, junto a todas las demás secciones. |
| `/postular` | `web/app/postular/page.tsx` (86 líneas, server component): insignia, H1, párrafo y ventajas **hardcodeados**; el bloque «Ingresos promedio estimados — ₡380,000» también en código. Único consumo del CMS: `<SiteHeader />` sin props (leía por hook cliente). |
| CMS de texto | Fila única `landing_settings` (documento JSON camelCase, ADR-016) con `GET /api/landing` + `PUT /api/admin/landing` y `LandingContentValidator` como única puerta de escritura. |

## Decisiones acordadas con el usuario

| # | Decisión |
|---|----------|
| 1 | **Extender el documento existente** con un nodo `postular` en vez de crear tabla/endpoint nuevos: cero migraciones, mismo validador y mismo botón de guardar. |
| 2 | Editables de `/postular`: **insignia, titular, párrafo y lista de ventajas** (icono + texto, reordenable). El bloque de ingresos promedios **se elimina** de la página. |
| 3 | Menú izquierdo: **una sola lista plana de 12 entradas** — 10 secciones con orden y visibilidad + divisor + «Página Postular» y «Menú y pie de página». |
| 4 | «Menú y pie de página»: **una sola entrada** con dos tarjetas (Encabezado + Pie), como ya estaban. |
| 5 | **No** se añade encabezado sobre el `<OnboardingWizard />`; **no** se unifican `finalCta` y `postular`; **no** hay vista previa en esta iteración. |

## Restricciones aplicadas

- `LandingContentDto` es posicional: el nodo nuevo se inserta **antes de `UpdatedAt`** para no reordenar argumentos.
- Un documento guardado antes del cambio **no tiene** `postular`: el servicio lo rellena con los defaults (no `null` al editor ni a la página).
- Los iconos de las ventajas se eligen de la whitelist existente (`IconPicker`), nunca texto libre.
- Seed único: `web/lib/landing/landing-defaults.json` → `node web/scripts/export-landing-defaults.mjs` → `LandingContentDefaults.generated.cs`.
