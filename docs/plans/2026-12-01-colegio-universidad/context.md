# Contexto — TutHoras para colegio y universidad

**Fecha:** 2026-12-01 · **Versión:** 0.16.0 · **ADR:** ADR-012

## Solicitud

> «Además la plataforma servirá para estudiantes de colegios, no solo de universidades.»

## Estado encontrado

La plataforma se presentaba como **exclusivamente universitaria**:

| Superficie | Evidencia |
|---|---|
| Metadata SEO | `title` «Tutorías universitarias verificadas»; `description` limitada a UCR/TEC/UNA/LEAD |
| Hero | Badge «tutorías universitarias verificadas UCR · TEC · UNA»; «docentes universitarios» |
| Trust strip | 5 instituciones, todas universitarias o IB |
| Disciplinas | Tarjeta destacada «Preparación PAA & Admisión UCR / TEC» |
| FAQ | «valida el título en el registro universitario de la UCR, TEC o UNA» |
| Rigor | «universidades reconocidas» |
| Testimonios | 3 casos: TEC, UCR, IB — ninguno de colegio |
| Postular | «tu título se verifica contra el registro universitario»; «docente universitario» |
| Wizard/perfil | Select cerrado `["UCR","TEC","UNA","LEAD","ULACIT","U Latina","Otra"]` |
| Backend | `University` en entidad, 3 DTOs, criterio de búsqueda y query param |
| Perfil público | «Catedrático en {university}» — incorrecto para un docente de secundaria |

## Restricciones detectadas

1. **La columna física es `university`** (`varchar(100)`) con el índice `ix_tutors_university_rating`. Renombrar el contrato no obliga a tocar la BD porque `AuraLearnDbContext` usa `.HasColumnName("university")`.
2. **La lista de instituciones estaba triplicada** (`step-profile.tsx`, `profile-form.tsx`, `lib/data/tutors.ts`). Agregar colegios en tres sitios garantizaba divergencia.
3. **Drift de seed preexistente:** `HasData` usa collection expressions (`[...]`) y el snapshot guarda `new List<string> { … }`, así que EF detecta un cambio de seed en `subjects`. Cualquier migración nueva se llena con 24 `UpdateData` que reescriben filas sembradas de `tutors`.
4. **El filtro `level` no se envía al API** (solo pinta radios). Limitación previa, no se aborda aquí.

## Decisiones confirmadas con el usuario

| Tema | Decisión |
|------|----------|
| Posicionamiento | Colegio y universidad |
| Selector del tutor | Agregar colegios (MEP, Colegio Científico, Escuela Americana… + «Otro») |
| Profundidad | Mínima: ajustar copy + 1 testimonio de colegio |
| Backend | Renombrar `University` → `Institution` (cambio de contrato) |
