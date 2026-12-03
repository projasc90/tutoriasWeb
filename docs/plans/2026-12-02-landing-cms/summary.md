# Resumen — Contenido de la landing configurable desde el panel

**Versión:** 0.20.0 · **ADR:** ADR-016 · **Tests:** 267/267 · **Riesgo materializado:** bajo

## Qué cambió

Toda la portada —menú del header, titular y buscador, franja de instituciones,
pilares, catálogo de disciplinas, tutores destacados, pasos, testimonios, bloque
de captación de tutores, FAQ, CTA final y footer— pasó de constantes en código a
un **documento JSON editable** que el Admin guarda en la fila única
`landing_settings`.

**Backend**
- `LandingSettings` (singleton `…0002`) + migración `AddLandingSettings` (crea
  `landing_settings`, rollback manual documentado).
- `LandingContentDto` con una propiedad por sección y `Sections[]`, donde el
  índice es el orden de render.
- `LandingContentValidator`: exige las 10 secciones sin repetir, hero obligatorio,
  conteos por lista, longitudes máximas, iconos y tonos contra listas cerradas y
  enlaces solo internos/anclas.
- `LandingContentService` + `LandingContentRepository` (upsert con auditoría).
- `LandingController`: `GET /api/landing` (anónimo) y `PUT /api/admin/landing`
  (`Roles=Admin`), con 422 y códigos `LANDING_CONTENT_*`.
- `LandingContentDefaults.SeedJson` generado desde el JSON canónico del frontend
  por `web/scripts/export-landing-defaults.mjs`; getter con fallback y `null-safety`.
- 14 tests nuevos (defaults, JSON corrupto, auditoría, 8 validaciones, seed válido,
  round-trip).

**Frontend**
- `web/lib/types/landing.ts`, `landing/defaults.ts` (desde el JSON),
  `landing/tones.ts` (clave → clases literales), `landing/icons.ts` (catálogo),
  `landing/server.ts` (fetch con `revalidate: 60` + fallback).
- `fetchLandingContent`/`updateLandingContent` en `lib/api.ts` con mapeo de cada
  código de error a un mensaje accionable.
- 13 componentes de `components/landing/` convertidos a props tipadas; la tarjeta
  del buscador se extrajo a `hero-search-card.tsx` (`"use client"`) porque el
  resto del hero ya no necesita cliente.
- `app/page.tsx` async: filtra por `enabled` y renderiza en el orden de
  `Sections` con un mapa `key → componente`.
- Editor `/admin/landing`: lista de secciones (visibilidad + flechas), navegación
  por sección y 10 editores, con `aria-pressed`, contadores de longitud y
  «Restaurar textos actuales». Entrada «Contenido de inicio» en «Mi Panel».
- `SiteHeader` acepta `chrome` opcional; fuera de la portada lo lee del hook con
  caché de módulo (defaults de inmediato, sin layout shift).

## Qué no cambió

- Catálogo `web/lib/data/institutions.ts` del wizard y del filtro de `/tutores`
  (los datos históricos de tutores siguen siendo válidos).
- Ratings y reseñas reales de tutores (`/tutores`, `/tutores/[id]`, checkout).
- Reglas de reserva (`/admin/configuracion`) y el resto de paneles.
- `metadata` del layout (título/descripción SEO siguen en código).

## Deuda y próximos pasos

1. **Drift del snapshot EF** previo: `has-pending-model-changes` sigue avisando.
   Requiere un plan aparte que regenere el snapshot base y elimine los `UpdateData`
   no-op de `AddReviews`/`AddLandingSettings`.
2. **Contrato duplicado** (`landing.ts` ↔ `LandingContentDto.cs`): añadir un campo
   exige tocar ambos; los tests de seed/round-trip lo detectan en el backend, pero
   no hay test de contrato entre capas.
3. **Logos de instituciones**: hoy son siglas + icono Material. Subir imágenes a
   Vercel Blob queda como mejora futura (ya existe `/api/blob/upload`).
4. **Testimonios**: siguen siendo manuales; generar la sección desde reseñas
   reales con rating ≥ 4 es candidato natural una vez haya volumen.
5. **SEO**: mover título/descripción del layout al documento configurable
   requeriría `generateMetadata` con el mismo fetch.
