---
plan: 2026-12-13-contenido-editable
status: completed
version: 0.46.0
---

# Plan — Iconos de contacto, logout a la portada y páginas legales editables

## Fase 1 — Iconos de contacto

1. `web/lib/landing/icons.ts`: grupo `// Contacto` con `mail`, `call` y `smartphone`.
2. `api/AuraLearn.Application/Dto/LandingContentOptions.cs`: los mismos tres valores en la
   whitelist. Son dos listas manuales y las dos son obligatorias.

## Fase 2 — Logout siempre a la portada

3. `web/hooks/use-auth.tsx` → `logout`: `clearSession()`, cierre de Firebase con **tope de
   1,2 s** (`Promise.race`, para que un `signOut` colgado no impida salir) y
   `window.location.replace("/")`.
   - No se emite `setState({ status: "anonymous" })`: ese es el disparador de las 10 guardas que
     redirigen a `/login`. La navegación dura no deja carrera y el botón «atrás» no recupera la
     vista autenticada. Las guardas siguen intactas para sesión expirada/cuenta desactivada.
   - La firma `() => void` no cambia: `user-menu.tsx` no se toca.
4. Flutter fuera de alcance: la app no tiene portada y su destino anónimo es `/login`.

## Fase 3 — Términos, privacidad y ayuda en la BD

5. **Contrato** (`LandingContentDto.cs`): `LandingLegalDto`, `LandingLegalPageDto`,
   `LandingLegalSectionDto`, `LandingLegalBulletDto`, `LandingHelpDto`. En `LandingContentDto`
   entran como propiedades `{ get; init; }` (`Legal`, `Help`): no rompe construcciones
   posicionales existentes.
6. **Servicio**: `WithBlanks` rellena `Legal`/`Help` desde el seed (documento antiguo → hereda).
   `UpdateAsync` calcula una línea base (`WithBlanks(guardado ?? defaults)`) y **sella la fecha de
   cada página solo si su contenido cambió**, comparando el JSON serializado sin `UpdatedAt`.
7. **Validador**: `ValidateLegal` (2–20 secciones; cada una con ≥1 párrafo **o** ≥1 viñeta; hasta
   8 párrafos y 10 viñetas), `ValidateHelp` (1–30 preguntas) y las rutas nuevas en `Texts()`.
   Nueva constante `MaxLegalParagraph = 2000`.
8. **Seed**: el texto literal de las tres páginas pasa a `landing-defaults.json` con fecha
   `2026-12-06T06:00:00Z` (**medianoche de Costa Rica**: un `00:00Z` se leería como «5 de
   diciembre» al formatear en CR) y encabezados **sin** número (los numera el render); «Centro
   de Ayuda» del pie apunta a `/ayuda`. Se regenera `LandingContentDefaults.generated.cs`.
9. **Tests** (+6): el seed incluye los nodos con los conteos esperados; documento sin
   `legal`/`help` los hereda; editar el hero no mueve la fecha legal; editar términos solo mueve
   la de términos; párrafo de 2 001 caracteres y sección vacía son 422.

## Fase 4 — Web

10. Tipos (`LandingLegal*`, `LandingHelp`) y `normalizeLandingContent` con fallback, para que el
    web pueda desplegarse antes que el API sin romper nada.
11. `/terminos`, `/privacidad` y `/ayuda` pasan a server components que leen el documento;
    `formatLegalDate` (es-CR, sin hora, «sin fecha registrada» si es `MinValue`);
    `revalidate` **60 s** en las tres.
12. Editor: entradas «Términos y condiciones», «Política de privacidad» y «Preguntas frecuentes»
    en `content-sidebar.tsx`; `legal-page-editor.tsx` y `help-editor.tsx`. `StringListField`
    admite `multiline` y `maxLength` para editar párrafos largos.
13. Cierre: plan, `.ai/` y bump a **0.46.0**.

## Riesgos aceptados

- El texto actual se sirve **desde el seed** y se persiste en la BD al primer guardado del editor
  (mismo comportamiento que tuvo `/postular`). Con la BD vacía, el contenido es idéntico al que
  estaba en el código.
- El documento es único y no versionado: no hay historial de cambios legales (quién y cuándo).
- Los párrafos son texto plano: los enlaces en línea de la sección de contacto pasan a texto.
