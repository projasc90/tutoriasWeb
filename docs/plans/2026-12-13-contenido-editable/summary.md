---
plan: 2026-12-13-contenido-editable
status: completed
version: 0.46.0
---

# Resumen — Iconos de contacto, logout a la portada y páginas legales editables

## Entregado

1. **Iconos de contacto** (`mail`, `call`, `smartphone`) disponibles en todos los selectores de
   iconos del CMS.
2. **Logout siempre a la portada**: cierre de sesión limpio + `location.replace("/")` para
   cualquier rol, sin que las guardas de rol puedan desviar a `/login`.
3. **Términos, privacidad y ayuda editables desde `/admin/landing`**, con el texto actual ya en
   el seed (idéntico al que estaba en el código) y persistido en `landing_settings` al primer
   guardado. La fecha de cada página legal la sella el servidor y **solo avanza cuando esa
   página cambia**.

## Modelo de contenido

| Nodo | Forma | Render |
|---|---|---|
| `legal.terms` / `legal.privacy` | `{ title, updatedAt, sections[{ heading, paragraphs[], bullets[] }] }` | `/terminos`, `/privacidad`, secciones numeradas por el render |
| `help` | `{ title, intro, items[{ question, answer }], contactTitle, contactDescription }` | `/ayuda`, acordeón + bloque de contacto |

`updatedAt` por página, no global: editar el hero no reescribe la fecha de los términos.

## Decisiones clave

- **Sin tabla nueva**: se reutiliza el documento del CMS (precedente `postular`), con
  `WithBlanks` como compatibilidad hacia atrás.
- **Comparación serializada** para decidir si una página cambió: usa las mismas opciones con las
  que se persiste, así comparación y almacenamiento no pueden divergir.
- **`revalidate` 60 s** en las tres páginas: antes 3600 y el Admin no veía su cambio.
- **Sin `setState(anonymous)` en el logout**: la navegación dura evita la carrera con las guardas
  y no deja la página autenticada en el historial del navegador.

## Archivos tocados

- **Domain/Application**: `LandingContentDto` (nodos nuevos), `LandingContentService`
  (`WithBlanks`, sellado de fechas), `LandingContentValidator` (legal/help + `MaxLegalParagraph`),
  `LandingContentOptions` (iconos), `LandingContentDefaults.generated.cs` (regenerado).
- **Web**: `app/terminos`, `app/privacidad`, `app/ayuda`, `lib/landing/legal.ts` (nuevo),
  `lib/types/landing.ts`, `lib/landing/defaults.ts`, `lib/landing/icons.ts`,
  `hooks/use-auth.tsx`, `components/admin/landing/{content-sidebar,fields,legal-page-editor,help-editor}`,
  `app/admin/landing/page.tsx`, `landing-defaults.json`, `package.json`.
- **Tests**: `LandingContentServiceTests` (+6).

## Deuda asumida

- Sin historial de versiones del texto legal (el documento único guarda solo el estado vigente).
- Los párrafos son texto plano: no admite negritas ni enlaces en línea.
- La app Flutter no consume estos textos (no tiene páginas legales propias).
