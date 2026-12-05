# Plan — Editor de contenido con menú lateral y textos de `/postular`

## Fase 1 — Contrato backend

| # | Tarea | Archivos |
|---|-------|----------|
| 1 | `LandingPostularDto` + `LandingPostularPerkDto` y campo `Postular` en el documento | `api/AuraLearn.Application/Dto/LandingContentDto.cs` |
| 2 | Relleno del nodo ausente (`WithBlanks`) en lectura y escritura | `api/AuraLearn.Application/Services/LandingContentService.cs` |
| 3 | `ValidatePostular` (1-6 ventajas) + iconos y textos del nodo | `api/AuraLearn.Application/Services/LandingContentValidator.cs` |

## Fase 2 — Seed y contrato web

| # | Tarea | Archivos |
|---|-------|----------|
| 4 | Nodo `postular` con los textos actuales de la página | `web/lib/landing/landing-defaults.json` |
| 5 | Regenerar seed embebido | `node web/scripts/export-landing-defaults.mjs` → `LandingContentDefaults.generated.cs` |
| 6 | Tipos `LandingPostular`/`LandingPostularPerk` y campo en `LandingContent` | `web/lib/types/landing.ts` |
| 7 | `normalizeLandingContent()` para documentos sin el nodo | `web/lib/landing/defaults.ts`, `web/lib/api.ts`, `web/lib/landing/server.ts` |

## Fase 3 — Página pública

| # | Tarea | Archivos |
|---|-------|----------|
| 8 | Server component `async` con `getLandingContent()`; **elimina** el bloque de ingresos; pinta badge/título/párrafo/ventajas del CMS; pasa `chrome` al header | `web/app/postular/page.tsx` |

## Fase 4 — Editor admin en dos columnas

| # | Tarea | Archivos |
|---|-------|----------|
| 9 | Menú lateral controlado: 10 secciones (número, flechas, visibilidad) + 2 bloques globales | `web/components/admin/landing/content-sidebar.tsx` |
| 10 | Editor del nodo postular (3 textos + `ItemList` de ventajas con `IconPicker`) | `web/components/admin/landing/postular-editor.tsx` |
| 11 | Layout `lg:grid-cols-[300px_minmax(0,1fr)]`, `activeEntry` de 12 valores, `ChromeEditor` solo bajo su entrada, fuera píldoras y tarjeta «Secciones y orden» | `web/app/admin/landing/page.tsx` |
| 12 | Eliminado (su lógica se absorbe en el sidebar) | `web/components/admin/landing/section-list-editor.tsx` |

## Fase 5 — Verificación

| # | Tarea | Archivos |
|---|-------|----------|
| 13 | 4 tests nuevos: seed con postular, backfill de documento antiguo, 0 ventajas, icono inválido | `api/tests/AuraLearn.Tests/LandingContentServiceTests.cs` |
| 14 | Gates: `dotnet build/test`, `npm run lint`, `npx tsc --noEmit`, `npm run build`, smoke `GET /api/landing` | — |
| 15 | Cierre: este plan, ADR-016 ampliada, `.ai/`, versión 0.26.0 | `.ai/`, `web/package.json` |
