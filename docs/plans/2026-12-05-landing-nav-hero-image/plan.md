# Plan — Menú con visibilidad, rutas sugeridas e imagen del hero

**Fecha:** 2026-12-05 · **Versión:** 0.27.0 → 0.28.0 · **Tipo:** cambio mediano (contrato + editor + landing)

## Objetivo

1. Poder ocultar cualquier enlace del menú o del pie sin perderlo.
2. Que el editor proponga los destinos reales del sitio en lugar de exigir que el Admin los
   escriba de memoria, sin cerrar la puerta a URLs externas.
3. Dar al recuadro del hero una imagen propia y dos interruptores para la información que
   muestra.

## Estrategia de compatibilidad

Los tres records afectados ganan **parámetros opcionales al final**:

```csharp
public record LandingNavItemDto(string Label, string? Href, bool? Hidden = null);
public record LandingLinkDto(string Label, string? Href, bool? Hidden = null);
public record LandingHeroShowcaseDto(
    /* 8 strings existentes */,
    string? ImagePath = null,
    bool? ShowLiveLabel = null,
    bool? ShowSessionCard = null);
```

Y `LandingContentService.WithBlanks` resuelve los nulos (`false`, `true`, `true`) en lectura y en
escritura. Consecuencias:

- El seed JSON **no se toca** y no hay que regenerar `LandingContentDefaults.generated.cs`.
- Los tests existentes compilan sin cambios (usan los constructores posicionales antiguos).
- Un documento guardado antes de este cambio llega al editor ya normalizado.

## Pasos ejecutados

### Backend
1. `LandingContentDto.cs`: los tres records con los parámetros opcionales documentados.
2. `LandingContentService.WithBlanks`: nuevo `NormalizeChrome` (Hidden → false en menú y en cada
   columna del pie) y `NormalizeHero` (toggles → true, `Showcase` nulo hereda los defaults).
3. `LandingContentValidator`: `EnsureHrefsAllowExternal` + `IsAllowedNavHref` para menú y pie;
   `EnsureHrefs` intacto para `submitHref`; `EnsureLandingImage` valida `imagePath`.
4. `IFileStorage.SaveLandingImageAsync` + implementación en `LocalFileStorage` y
   `VercelBlobFileStorage` (categoría `landing`).
5. `LandingImageService` (nuevo): subida validada (JPEG/PNG/WebP ≤ 5 MB) y lectura de la imagen
   vigente. **Solo abre rutas `{ownerId:N}/landing/{archivo}`**.
6. `LandingController`: `GET /api/landing/hero-image` (anónimo, cache 300 s) y
   `POST /api/admin/landing/hero-image` (Admin, multipart, respaldo de la subida directa).
7. `Program.cs`: registro de `LandingImageService`.

### Frontend
8. `web/app/api/blob/upload/route.ts`: categoría `landing` con `image/jpeg|png|webp`.
9. `web/lib/types/landing.ts`: `hidden` en ítems de nav y pie; `imagePath`, `showLiveLabel` y
   `showSessionCard` en el showcase.
10. `web/lib/landing/defaults.ts`: `normalizeLandingContent` completa los campos nuevos.
11. `web/lib/landing/routes.ts` (nuevo): rutas públicas y anclas agrupadas + helpers
    (`isSuggestedRoute`, `isExternalHref`, `isHomeAnchor`).
12. `web/components/admin/landing/fields.tsx`: `HrefField` (select agrupado + «Otra ruta o URL…»)
    y `ToggleField` (`role="switch"`).
13. `chrome-editor.tsx`: `NavItemFields` y `FooterLinkFields` con `HrefField` + `ToggleField`.
14. `section-editors-top.tsx`: tarjeta «Recuadro del hero» con vista previa, subida, quitar imagen
    y los dos interruptores. `HeroEditor` recibe `token`.
15. `web/lib/api.ts`: `landingHeroImageUrl()` y `uploadLandingHeroImage()` (directa a Blob con
    respaldo multipart); mensaje de `INVALID_HREF` actualizado.
16. `site-header.tsx` y `footer.tsx`: descartan los enlaces `hidden` antes del filtro por rol.
17. `hero.tsx`: `<img>` si hay `imagePath` (degradado si no), píldora y tarjeta condicionadas por
    los toggles; sin tarjeta la píldora flota en la esquina.

## Decisiones de diseño

- **Ocultar, no borrar**: `hidden` mantiene el ítem en el documento; el Admin puede revertirlo sin
  reescribir texto ni reordenar.
- **Dos reglas de enlace**: el buscador del hero sigue estricto porque su test es el guardarraíl
  de que la portada no enlaza fuera; la navegación sí puede apuntar a redes o al blog.
- **Sugerencias sin rutas con guard**: `/admin/*`, `/tutor/*` y `/estudiante/*` exigen sesión y
  rol; ofrecerlas en el menú público llevaría a un redirect de login.
- **`<img>` y no `next/image`**: el repo no tiene `remotePatterns` y el origen es dinámico
  (Blob o URL externa); se sigue el patrón de `mentors.tsx`.
- **Endpoint con filtro de categoría**: es anónimo, así que no puede servir rutas arbitrarias del
  store.

## Fuera de alcance

- Borrado del blob anterior al reemplazar la imagen (deuda: huérfanos en el store).
- Mover los enlaces entre menú y pie, o anidar submenús.
- Validar con `GetInfoAsync` que el blob existe en el momento de guardar el documento.
