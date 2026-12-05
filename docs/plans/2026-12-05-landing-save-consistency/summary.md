# Summary — Consistencia del guardado del CMS de landing

**Fecha:** 2026-12-05 · **Versión:** 0.28.1 · **Estado:** completado

## Qué se reportó

1. Los datos no se guardan bien: se cambian y después regresan a los textos anteriores.
2. Se genera un error al subir la imagen del recuadro.
3. Se genera un error de enlaces del menú a pesar de no modificarlos.

## Diagnóstico

Los tres síntomas compartían **una causa raíz**: el editor montaba el formulario con una llamada a
función (`renderEditor(content, setContent, active)`) y cada editor hijo cerraba sobre el `content`
capturado en ese render. Al escribir, el documento se reconstruía desde una copia obsoleta, de modo
que un bloque pisaba a otro, reaparecían textos viejos y el `PUT` enviaba un documento mezclado con
enlaces que el usuario nunca tocó.

Sobre esa base había tres problemas que amplificaban el efecto:

- El 422 devolvía solo `validation.Errors[0]`, así que el fallo de la imagen se reportaba con el
  mensaje genérico de enlaces.
- La subida directa al Blob devolvía la ruta sin comprobarla con `GetInfoAsync`.
- Tres cachés en serie (`fetch` sin `no-store`, `cached` de módulo en `useLandingContent`, ISR 60 s)
  sin invalidación tras guardar.

## Qué se hizo

### Estado del editor
`updateContent(updater)` con `setContent(prev => updater(prev))`, `renderEditor` convertido en el
componente `SectionEditor`, y los once casos del `switch` aplicando
`onChange(previous => ({ ...previous, x }))`. `ContentSidebar` y `restoreDefaults` siguen la misma
forma funcional.

### Errores que dicen qué campo falla
`LandingContentResult` gana `Errors` (`{ property, code, message }`) y `UpdateAsync` proyecta
**todos** los errores de FluentValidation. El controlador los devuelve como `errors[]` en el 422.
En el cliente, `ApiResult` gana `fieldErrors?`, y la página pinta la lista traduciendo
`chrome.nav.items[2]` a «Menú · enlace 3» con `describeLandingField()`.

### Imagen del hero
`LandingImageService.ConfirmAsync` valida propiedad de la ruta, existencia real, tamaño declarado y
tipo MIME con `GetInfoAsync`. Nuevo `POST /api/admin/landing/hero-image/attach`; el cliente lo llama
tras la subida directa y, si falla, devuelve un mensaje accionable en lugar de dejar una ruta rota
en el documento.

### Caché
`no-store` en el GET del editor y `refresh()` del hook compartido tras un guardado correcto. El ISR
de 60 s se mantiene solo para la portada.

## Archivos

**Nuevos**
- `api/AuraLearn.Application/Dto/LandingContentDto.cs` → `ConfirmLandingImageRequest` (dentro del archivo existente)
- `docs/plans/2026-12-05-landing-save-consistency/` (plan, verification, summary)

**Modificados**
- `web/app/admin/landing/page.tsx` — causa raíz, `fieldErrors`, `describeLandingField`, `refresh()`
- `web/lib/api.ts` — `ApiFieldError`, `fieldErrors` en el 422, `confirmLandingHeroImage`, `no-store`
- `api/AuraLearn.Application/Services/LandingContentService.cs` — `LandingFieldError` y todos los errores
- `api/AuraLearn.Application/Services/LandingImageService.cs` — `ConfirmAsync`
- `api/AuraLearn.Api/Controllers/LandingController.cs` — `errors[]` y endpoint `attach`
- `api/tests/AuraLearn.Tests/{LandingImageServiceTests,LandingContentServiceTests}.cs` — 7 tests nuevos
- `.ai/TASK_PATTERNS.md` — GOTCHA-040/041/042
- `.ai/CURRENT_STATE.md`, `.ai/version-changes.md`, `.ai/ACTIVE_MEMORY.md`

## Resultado del gate

`dotnet build` 0 advertencias · `dotnet test` **405/405** · `npm run lint` 0 errores · `tsc` limpio ·
`npm run build` OK con 26 rutas.

## Deuda

- El estado del editor no tiene test automático: `web/` carece de runner (introducir Vitest/Testing
  Library es un ADR aparte). La verificación del fix es manual.
- Si un documento ya guardado contiene enlaces inválidos, no se repara automáticamente: el 422
  detallado ahora indica exactamente cuál es.
- Al reemplazar la imagen el blob anterior queda huérfano en el store.
