# Resumen — TutHoras para colegio y universidad

**Fecha:** 2026-12-01 · **Versión:** 0.16.0 · **ADR:** ADR-012

## Resultado

TutHoras deja de presentarse como una plataforma solo universitaria: el copy habla de **colegio y universidad** y un **docente de colegio ya puede registrarse** y ser filtrable en el directorio.

## Cambio de contrato

`University` → **`Institution`** en:

- `Tutor` (entidad de dominio)
- `TutorDto`, `SubmitTutorApplicationRequest`, `AdminTutorApplicationDto`, `TutorProfileDto`, `UpdateTutorProfileRequest`
- `TutorSearchCriteria` / `ITutorRepository`
- `TutorsController` → `GET /api/tutors?institution=…`
- 7 archivos de test

**Sin migración EF.** `AuraLearnDbContext` conserva `.HasColumnName("university")` y el índice `ix_tutors_university_rating`, así que la columna física y el snapshot quedan intactos. Se generó una migración para alinear el snapshot y se descartó: EF la llenaba con 24 `UpdateData` sobre `subjects` (drift de seed preexistente) que habrían reescrito filas de `tutors` en producción.

## Instituciones como fuente única

Nuevo `web/lib/data/institutions.ts`, consumido por:

- Wizard `/postular` → `<optgroup>` **Universidad** / **Colegio**
- Perfil del tutor → mismo `<optgroup>`, label «Institución de procedencia»
- Filtro del directorio → «Institución»

Lista: UCR, TEC, UNA, LEAD University, ULACIT, U Latina · **MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro**. `LEVELS` suma «Colegio (Secundaria)».

## Copy reposicionado

`metadata` (title/description/OG), hero, footer, trust strip (nueva institución **MEP**), rigor, FAQ, steps, disciplina destacada («Colegio, PAA & Admisión Universitaria»), CTA de tutores, `/postular`, paneles admin y **+1 testimonio de colegio** (Valeria Jiménez, Colegio Científico) con el grid a 4 columnas.

También se corrigió «Catedrático en {institución}» → «Docente en {institución}», que era incorrecto para un docente de secundaria.

## Validación

| Gate | Resultado |
|---|---|
| `dotnet build` | 0 errores, 0 advertencias |
| `dotnet test` | **201/201** |
| `npm run lint` | 0 errores (10 warnings preexistentes) |
| `npx tsc --noEmit` | limpio |
| `npm run build` | 22 rutas |
| Smoke `?institution=UCR` | 6 tutores, campo `institution` presente |

## Deuda registrada (no introducida aquí)

1. **Drift de seed en `subjects`**: `HasData` con collection expressions vs snapshot con `new List<string>`; hace que EF detecte cambios de modelo falsos. Alinearlo en una tarea aparte.
2. **El filtro `level` no se envía al API** — limitación previa.
3. **`.ai/ADR_LOG.md` excede su presupuesto** (215 líneas vs 80). Ya estaba en 194 antes de este cambio; consolidar el histórico en `.ai/archive/` es una tarea aparte.

## Seguimientos opcionales

- Migrar la columna `university` → `institution` si se quiere coherencia total (requiere DDL y ventana de despliegue).
- Sección dedicada de colegio en la landing (se eligió alcance mínimo).
