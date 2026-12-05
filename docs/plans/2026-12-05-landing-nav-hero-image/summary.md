# Summary — Menú con visibilidad, rutas sugeridas e imagen del hero

**Fecha:** 2026-12-05 · **Versión:** 0.28.0 · **Estado:** completado

## Qué se pidió

1. Las opciones de menú se pueden ocultar o no si se desea.
2. El editor debe sugerir las rutas o secciones internas ya existentes (el Admin no las conoce),
   pero también permitir agregar una URL.
3. En el hero debe poder agregarse una imagen al recuadro que muestra la opción «En Vivo».
4. Esa información «En Vivo» se puede ocultar o no, igual que la info de en medio del recuadro.

## Qué se hizo

### Visibilidad de enlaces
`LandingNavItemDto` y `LandingLinkDto` ganan `Hidden` (opcional, `null` → `false`). Ocultar
**conserva** el enlace en el documento, así que volver a mostrarlo no obliga a reescribir texto ni
a reordenar. El editor pinta un interruptor por enlace, tanto en el menú como dentro de cada
columna del pie, y el sitio público filtra los ocultos en `SiteHeader.visibleNavItems` y en
`FooterColumn` (antes del filtro por rol, para que un `Tutor` siga sin ver `/postular`).

### Rutas sugeridas y URLs externas
Nuevo `web/lib/landing/routes.ts` con los destinos reales agrupados en «Plataforma», «Cuenta» y
«Secciones de la portada». Se excluyen deliberadamente `/admin/*`, `/tutor/*`, `/estudiante/*`,
`/panel`, `/checkout/*` y `/mis-tutorias`: exigen sesión y rol, y enlazarlas desde el menú público
llevaría a un redirect de login.

El nuevo primitivo `HrefField` combina un `<select>` con `optgroup` y una opción «Otra ruta o
URL…» que abre el texto libre (`/tutores`, `#disciplinas` o `https://…`). Si el valor guardado no
coincide con ninguna sugerencia, el campo se abre directamente en modo libre.

En el validador se separaron dos reglas que antes eran una sola:
- `EnsureHrefs` (estricto, sin cambios): solo `/ruta` o `#ancla`. Sigue aplicándose a
  `hero.search.submitHref`, cuyo test es el guardarraíl de que la portada no enlaza fuera.
- `EnsureHrefsAllowExternal` (nuevo): además acepta `http://` y `https://`, y rechaza
  `javascript:`, `data:`, `mailto:` y las protocol-relative (`//host`, open redirect).

### Imagen del recuadro del hero
El recuadro deja de ser un degradado fijo. Nuevo campo `hero.showcase.imagePath` con tres caminos:
1. **Subida directa a Blob** con la categoría `landing` (nueva en `app/api/blob/upload/route.ts`,
   `image/jpeg|png|webp`). El pathname cuelga del id del Admin, así que el gate existente ya impide
   escribir en rutas ajenas.
2. **Respaldo multipart** `POST /api/admin/landing/hero-image` (Admin), para dev local sin Blob.
3. **URL externa** pegada a mano.

`GET /api/landing/hero-image` (anónimo, cache 300 s) sirve la imagen vigente y devuelve 404 cuando
no hay imagen o cuando es una URL externa (en ese caso el hero carga el origen remoto). Sin imagen
se mantiene el degradado actual, así que no hay regresión visual.

### Interruptores del recuadro
Dos nuevos booleanos: `showLiveLabel` (píldora «En Vivo») y `showSessionCard` (tarjeta inferior con
iniciales, materia y estado). Con la tarjeta apagada, la píldora flota sola en la esquina inferior
derecha. Las tarjetas flotantes de calificación y confirmación instantánea siguen siempre visibles.

## Archivos

**Nuevos**
- `api/AuraLearn.Application/Services/LandingImageService.cs`
- `api/tests/AuraLearn.Tests/LandingImageServiceTests.cs`
- `web/lib/landing/routes.ts`
- `docs/plans/2026-12-05-landing-nav-hero-image/` (context, plan, verification, summary)

**Modificados**
- `api/AuraLearn.Application/Dto/LandingContentDto.cs`
- `api/AuraLearn.Application/Services/LandingContentService.cs`
- `api/AuraLearn.Application/Services/LandingContentValidator.cs`
- `api/AuraLearn.Application/Interfaces/IFileStorage.cs`
- `api/AuraLearn.Infrastructure/Persistence/{Local,VercelBlob}FileStorage.cs`
- `api/AuraLearn.Api/Controllers/LandingController.cs`, `Program.cs`
- `api/tests/AuraLearn.Tests/LandingContentServiceTests.cs`
- `web/app/api/blob/upload/route.ts`
- `web/lib/types/landing.ts`, `web/lib/landing/defaults.ts`, `web/lib/api.ts`
- `web/components/admin/landing/fields.tsx`, `chrome-editor.tsx`, `section-editors-top.tsx`
- `web/app/admin/landing/page.tsx`
- `web/components/landing/{site-header,footer,hero}.tsx`
- `web/package.json` (0.27.0 → 0.28.0)
- `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`, `.ai/version-changes.md`, `.ai/PROJECT_MAP.md`

## Resultado del gate

`dotnet build` 0 advertencias · `dotnet test` **398/398** (20 nuevos) · `npm run lint` 0 errores
(8 warnings previos) · `tsc --noEmit` limpio · `npm run build` OK con 26 rutas.

Se corrigió además un problema de seguridad detectado durante la implementación: el endpoint
anónimo de la imagen habría servido cualquier ruta del storage que el documento indicara, lo que
permitía publicar un comprobante o un documento de verificación ajeno. Ahora solo abre rutas con
formato `{ownerId:N}/landing/{archivo}`, con tests que lo fijan.

## Deuda

- Al reemplazar la imagen no se borra el blob anterior: quedan huérfanos en el store.
- El guardado del documento no comprueba que el blob exista (`GetInfoAsync`); una ruta inexistente
  se detecta como 404 al servir, no al guardar.
- Verificación visual manual pendiente: subida real, toggles, enlaces ocultos y menú con y sin
  sesión de tutor.
