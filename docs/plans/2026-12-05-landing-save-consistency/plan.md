# Plan — Consistencia del guardado del CMS de landing

**Fecha:** 2026-12-05 · **Versión:** 0.28.0 → 0.28.1 · **Tipo:** bugfix (3 síntomas, 1 causa raíz + 3 secundarias)

## Síntomas reportados

1. «Los datos no se modifican bien: se cambian y después regresan a los textos de antes.»
2. «Se genera un error al subir la imagen del recuadro.»
3. «Se genera un error indicando problemas de los enlaces del menú a pesar de no modificarlos.»

## Causa raíz

`web/app/admin/landing/page.tsx` montaba el formulario con una **llamada de función**
(`renderEditor(content, setContent, activeEntry, token)`) en lugar de un componente. Cada editor
hijo recibía `onChange={(x) => setContent({ ...content, x })}`, cerrando sobre el `content` del
render donde se invocó el helper. Como el árbol no se recrea por identidad de componente, esos
handlers escriben sobre una **copia obsoleta** del documento:

- editar un bloque descartaba lo escrito en otro → dato que «no se guarda»;
- al cambiar de sección el formulario reaparecía con valores anteriores → «regresa a los textos de antes»;
- el `PUT` enviaba un documento mezclado, con enlaces que el usuario **nunca** tocó → 422 de enlaces.

## Causas secundarias

| # | Problema | Detalle |
|---|---|---|
| 2 | Imagen rota sin error | La subida directa devolvía la ruta sin confirmarla con `GetInfoAsync`; si el store es privado o la subida se interrumpe, la ruta no existe y el recuadro falla al servirla. |
| 3 | Error de enlaces mal atribuido | `LandingContentService.UpdateAsync` devolvía **solo `validation.Errors[0]`**, así que el primer fallo (p. ej. la imagen) se mostraba con el mensaje genérico de enlaces. |
| — | Caché que no se invalida | `fetchLandingContent` sin `no-store`, `useLandingContent` con `cached` de módulo que nadie resetea: el header y el pie seguían mostrando el contenido anterior tras guardar. |

## Pasos ejecutados

### 1. Estado del editor (causa raíz)
- `updateContent(updater)` con `setContent(prev => updater(prev))` y `useCallback`.
- `renderEditor` → componente `SectionEditor`, que aplica `onChange(prev => ({ ...prev, x }))` en
  los once casos del `switch`.
- `ContentSidebar` y `restoreDefaults` usan el mismo patrón funcional.

### 2. Errores con su campo
- `LandingContentResult` gana `Errors: IReadOnlyList<LandingFieldError>` `{ property, code, message }`.
- `UpdateAsync` proyecta **todos** los `validation.Errors`, no solo el primero.
- El controlador responde `{ error, message, errors[] }` en el 422.
- `ApiResult` de `web/lib/api.ts` gana `fieldErrors?: ApiFieldError[]`; el 422 los propaga.
- La página pinta la lista y `describeLandingField()` traduce `chrome.nav.items[2]` a
  «Menú · enlace 3».

### 3. Imagen del hero
- `LandingImageService.ConfirmAsync(adminUserId, storagePath, sizeBytes, contentType)`:
  comprueba propiedad de la ruta, existencia con `GetInfoAsync`, tamaño declarado y tipo MIME real.
- `POST /api/admin/landing/hero-image/attach` (Admin) con `ConfirmLandingImageRequest`.
- `uploadLandingHeroImage` confirma tras la subida directa y devuelve un mensaje accionable si el
  store no tiene el archivo, en lugar de persistir una ruta rota.

### 4. Caché
- `fetchLandingContent` con `cache: "no-store"` (es el GET del editor).
- `refresh()` de `useLandingContent` tras un guardado correcto.
- El ISR de 60 s de la portada se mantiene.

## Decisiones

- Se corrige **primero** el estado y después el reporte de errores: con el estado corrupto, un
  mensaje preciso señalaba el campo equivocado.
- `no-store` **solo** en el editor; la portada conserva su ventana ISR por rendimiento.
- La regla estricta de `hero.search.submitHref` no se toca: el 422 detallado permite distinguir si
  el valor viene del documento o de una edición real.

## Fuera de alcance

- Reparación automática de documentos ya guardados con enlaces inválidos.
- Borrado del blob anterior al reemplazar la imagen.
- Test de integración de la página (requiere introducir un runner en `web/`).
