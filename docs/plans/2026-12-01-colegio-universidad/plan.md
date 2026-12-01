# Plan — TutHoras para colegio y universidad

**Versión:** 0.16.0 · **ADR:** ADR-012

## Enfoque

Pasada vertical única: **contrato (API) → datos compartidos (web) → copy**. El cambio de contrato no toca la BD porque el nombre de columna está fijado explícitamente en EF.

## Fase 1 — Backend: `University` → `Institution`

| Archivo | Cambio |
|---|---|
| `AuraLearn.Domain/Entities/Tutor.cs` | Propiedad `Institution`; comentario «colegio o universidad» |
| `AuraLearn.Application/Dto/TutorDto.cs` | Campo del catálogo |
| `AuraLearn.Application/Dto/TutorApplicationDto.cs` | `SubmitTutorApplicationRequest`, `AdminTutorApplicationDto` |
| `AuraLearn.Application/Dto/TutorProfileDto.cs` | Perfil y payload de actualización |
| `AuraLearn.Application/Interfaces/ITutorRepository.cs` | `TutorSearchCriteria.Institution` |
| `AuraLearn.Application/Services/{Tutor,TutorApplication,TutorProfile}Service.cs` | Proyecciones, `RuleFor`, asignaciones |
| `AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` | `t.Institution` con **`.HasColumnName("university")`** e índice intacto; seeds con `Institution =` |
| `AuraLearn.Infrastructure/Persistence/TutorRepository.cs` | Filtro por el criterio renombrado |
| `AuraLearn.Api/Controllers/TutorsController.cs` | Query param `institution` |
| `tests/AuraLearn.Tests/*.cs` (7) | Inicializadores con nombre y aserciones |

**Sin migración ni cambio de snapshot.** Se generó una migración para alinear el snapshot y se descartó al comprobar que EF la llenaba con 24 `UpdateData` sobre `subjects` (drift preexistente) que habrían reescrito filas de `tutors`.

## Fase 2 — Frontend: institución

| Archivo | Cambio |
|---|---|
| `lib/data/institutions.ts` **(nuevo)** | Fuente única: 6 universidades + MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro; helpers `institutionsByGroup` |
| `lib/data/tutors.ts` | `INSTITUTION_OPTIONS` derivado; `LEVELS` suma «Colegio (Secundaria)» |
| `lib/types/{tutor,tutor-application,tutor-profile}.ts` | `institution` |
| `lib/api.ts` | `TutorSearchParams.institution`, query `institution=` |
| `components/onboarding/step-profile.tsx` | `<optgroup>` Universidad/Colegio; label «Institución de procedencia» |
| `components/tutor/profile/profile-form.tsx` | Mismo `<optgroup>` |
| `components/onboarding/{onboarding-wizard,step-review,step-documents,confirmation}.tsx` | Campo y copy neutros |
| `components/tutor/profile/profile-status-card.tsx`, `components/admin/reject-dialog.tsx` | «registro institucional» |
| `components/tutor/tutor-profile-header.tsx` | «Docente en …» en lugar de «Catedrático en …» |
| `components/admin/application-card.tsx` | `application.institution` |
| `app/tutores/page.tsx` | Filtro «Institución» desde la fuente única |
| `app/tutores/[id]/page.tsx`, `app/checkout/[id]/page.tsx` | `tutor.institution` |
| `app/admin/tutores/page.tsx`, `app/tutor/perfil/page.tsx` | Copy/comentario |

## Fase 3 — Copy de posicionamiento

| Archivo | Cambio |
|---|---|
| `app/layout.tsx` | `title` «Tutorías para colegio y universidad»; descripción y OG sin exclusividad universitaria |
| `components/landing/hero.tsx` | Badge y párrafo |
| `components/landing/trust-strip.tsx` | Encabezado + institución **MEP** |
| `components/landing/footer.tsx` | Blurb |
| `components/landing/rigor.tsx` | «instituciones reconocidas» |
| `components/landing/faq.tsx` | Verificación en colegio o universidad |
| `components/landing/steps.tsx` | «nivel académico e institución» |
| `components/landing/disciplines.tsx` | Tarjeta «Colegio, PAA & Admisión Universitaria» |
| `components/landing/tutor-cta.tsx` | Incluye docentes de colegio |
| `components/landing/testimonials.tsx` | **+1 testimonio de colegio**; grid a 4 columnas |
| `app/postular/page.tsx` | «registro de tu institución»; descripción |

## Fase 4 — Cierre

`ADR-012`, `version-changes` 0.16.0 (v0.14.0 archivada), `CURRENT_STATE`, `ACTIVE_MEMORY`, `GLOSSARY`, `PROJECT_MAP`, `web/package.json`.

## Verificación

`dotnet build` + `dotnet test` (201) · `npm run lint` + `tsc --noEmit` + `npm run build` · smoke `GET /api/tutors?institution=UCR`.

## Fuera de alcance

Migrar la columna `university` a `institution`; conectar `level` al API; sección dedicada de colegio en la landing; `design/stitch/**`.
