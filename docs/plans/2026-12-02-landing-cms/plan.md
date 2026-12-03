# Plan — Contenido de la landing configurable (ejecutado)

## Fase 1 — Backend

| # | Tarea | Archivos |
|---|-------|----------|
| 1 | JSON canónico con los textos actuales | `web/lib/landing/landing-defaults.json` |
| 2 | Script que embebe el JSON en C# (fuente única del seed) | `web/scripts/export-landing-defaults.mjs` → `api/AuraLearn.Application/Dto/LandingContentDefaults.generated.cs` |
| 3 | Contrato tipado por sección | `api/AuraLearn.Application/Dto/LandingContentDto.cs` |
| 4 | Listas cerradas de iconos/tonos/variantes + códigos de error | `api/AuraLearn.Application/Dto/LandingContentOptions.cs` |
| 5 | Serialización camelCase y carga de defaults | `api/AuraLearn.Application/Dto/LandingContentJson.cs` |
| 6 | Entidad singleton | `api/AuraLearn.Domain/Entities/LandingSettings.cs` |
| 7 | Puerto de persistencia | `api/AuraLearn.Application/Interfaces/ILandingContentRepository.cs` |
| 8 | Repositorio EF (upsert sobre fila única) | `api/AuraLearn.Infrastructure/Persistence/LandingContentRepository.cs` |
| 9 | Mapeo `landing_settings` + `DbSet` | `api/AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` |
| 10 | Validador (secciones, conteos, longitudes, iconos, tonos, enlaces) | `api/AuraLearn.Application/Services/LandingContentValidator.cs` |
| 11 | Caso de uso + resultado tipado | `api/AuraLearn.Application/Services/LandingContentService.cs` |
| 12 | Endpoints `GET /api/landing` (anónimo) y `PUT /api/admin/landing` (Admin) | `api/AuraLearn.Api/Controllers/LandingController.cs` |
| 13 | Registro DI | `api/AuraLearn.Api/Program.cs` |
| 14 | Migración `AddLandingSettings` + rollback manual | `api/AuraLearn.Infrastructure/Migrations/20261203015724_AddLandingSettings.cs` |
| 15 | Tests (14 escenarios) | `api/tests/AuraLearn.Tests/LandingContentServiceTests.cs` |

## Fase 2 — Datos y utilidades frontend

| # | Tarea | Archivos |
|---|-------|----------|
| 16 | Tipos espejo + claves y etiquetas de sección | `web/lib/types/landing.ts` |
| 17 | Defaults importados del JSON | `web/lib/landing/defaults.ts` |
| 18 | Tonos (clave → clases literales) | `web/lib/landing/tones.ts` |
| 19 | Catálogo de iconos permitidos | `web/lib/landing/icons.ts` |
| 20 | Cliente HTTP + mapeo de errores 422 | `web/lib/api.ts` |
| 21 | Get server-side con `revalidate: 60` y fallback | `web/lib/landing/server.ts` |
| 22 | Hook con caché de módulo (header) | `web/hooks/use-landing-content.ts` |

## Fase 3 — Render

| # | Tarea | Archivos |
|---|-------|----------|
| 23 | Componentes con props tipadas | `web/components/landing/{hero,hero-search-card,trust-strip,rigor,disciplines,mentors,steps,testimonials,tutor-cta,faq,final-cta,footer,site-header}.tsx` |
| 24 | Portada que filtra por visibilidad y respeta el orden | `web/app/page.tsx` |

## Fase 4 — Editor

| # | Tarea | Archivos |
|---|-------|----------|
| 25 | Controles reutilizables (texto, listas, ítems, tarjetas) | `web/components/admin/landing/fields.tsx` |
| 26 | Selector de iconos y claves cerradas | `web/components/admin/landing/icon-picker.tsx` |
| 27 | Editor de header/footer | `web/components/admin/landing/chrome-editor.tsx` |
| 28 | Editores: hero, instituciones, pilares | `web/components/admin/landing/section-editors-top.tsx` |
| 29 | Editores: disciplinas, tutores, pasos, testimonios | `web/components/admin/landing/section-editors-middle.tsx` |
| 30 | Editores: tutores CTA, FAQ, cierre | `web/components/admin/landing/section-editors-bottom.tsx` |
| 31 | Lista de secciones (visibilidad + orden) | `web/components/admin/landing/section-list-editor.tsx` |
| 32 | Página del editor + entrada en «Mi Panel» | `web/app/admin/landing/page.tsx`, `site-header.tsx` |

## Criterios de aceptación

- [x] Los textos de la portada se editan sin tocar código ni redeploy.
- [x] Las 10 secciones se pueden ocultar (salvo el hero) y reordenar.
- [x] Instituciones: siglas, nombre, tono e icono editables desde listas cerradas.
- [x] «Mostrar reseñas» oculta testimonios; ratings/perfil intactos.
- [x] Iconos y tonos inválidos se rechazan con 422 y código específico.
- [x] Con la BD vacía la portada rinde exactamente el copy anterior.
- [x] Un usuario no-Admin recibe 403 del API aunque fuerce la página.
