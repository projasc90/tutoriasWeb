---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.13.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.16.0 — 2026-12-01

- **feat:** la plataforma pasa de «solo universidades» a **colegio y universidad** (ADR-012).
  - **Contrato (breaking):** `University` → `Institution` en `Tutor`, `TutorDto`, `TutorApplicationDto`, `TutorProfileDto`, `ITutorRepository.TutorSearchCriteria`, servicios y `TutorsController` (`GET /api/tutors?institution=…`). Los 3 DTOs y el JSON del catálogo ahora exponen `institution`.
  - **Sin migración EF:** `AuraLearnDbContext` conserva `.HasColumnName("university")` y el índice `ix_tutors_university_rating`, así que la columna física y el snapshot quedan intactos. Se generó y descartó una migración no-op: EF la llenaba con 24 `UpdateData` sobre `subjects` (drift de seed **preexistente**, ver nota).
  - **Frontend:** nueva fuente única `web/lib/data/institutions.ts` (6 universidades + 5 colegios: MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro) consumida por wizard (`<optgroup>`), perfil del tutor y filtro del directorio. `LEVELS` suma «Colegio (Secundaria)».
  - **Copy:** metadata, hero, footer, trust strip (nuevo MEP), rigor, FAQ, steps, disciplina destacada (PAA + colegio), CTA de tutores, `/postular`, paneles admin y **+1 testimonio de colegio** (grid a 4 columnas).
  - **Tests:** backend **201/201**; `dotnet build` 0 warnings. Frontend: `lint` 0 errores, `tsc --noEmit` limpio, `build` 22 rutas. Smoke real contra Postgres: `?institution=UCR` → 6 tutores y campo `institution` en el JSON.
  - **Nota (deuda preexistente, NO introducida aquí):** `has-pending-model-changes` reporta drift porque `AuraLearnDbContext.HasData` usa collection expressions (`[...]`) y el snapshot guarda `new List<string> { … }`; EF lo interpreta como cambio de seed en `subjects`. Sin impacto en runtime.

## v0.15.0 — 2026-12-01

- **feat(web):** cambio de marca visible de **AuraLearn → TutHoras** (ADR-011).
  - **Alcance:** solo capa de presentación de `web/` — `metadata` de `app/layout.tsx` y `app/postular`, header (`SiteHeader`/`Logo`), footer, hero-CTA, login, registro, checkout (SINPE/IBAN), paneles admin/tutor/estudiante, onboarding y comentarios de tokens (`globals.css`, `lib/api.ts`). Monograma del logo `A` → `T`.
  - **Nombres legales incluidos:** `TutHoras Costa Rica`, `TutHoras Centroamérica S.A.`, `© TutHoras, S.A.`
  - **Sin cambios:** namespaces `AuraLearn.*`, `AuraLearn.slnx`, carpetas, CI/Docker, `AUTH_STORAGE_KEY = "auralearn.auth"` (renombrarla forzaría logout masivo), `metadataBase` (`https://auralearn.cr`) y `favicon.ico`.
  - **Tests:** `npm run lint` (0 errores, 10 warnings preexistentes) + `npx tsc --noEmit` limpio.

## v0.14.2 — 2026-12-01

- **fix(api):** el API rechazaba sus propios tokens (401 en todas las rutas autenticadas).
  - **Síntoma:** con `admin` logueado, `GET /api/admin/users?page=1&pageSize=20` → `401` con `www-authenticate: Bearer error="invalid_token", error_description="The audience 'empty' is invalid"`. Login y registro respondían `200`/`201`.
  - **Causa:** `builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"`. `??` solo cubre `null`; una variable de entorno **definida y vacía** (`Jwt__Issuer=""`) gana sobre `appsettings.json` y devuelve `""`. El emisor recibía `""` y `JwtSecurityToken` omite `iss`/`aud` cuando el valor es nulo o vacío, así que el token salía sin audiencia y el validador (que exige una) lo rechazaba.
  - **Arreglo:** nuevo `AuraLearn.Infrastructure/Configuration/JwtSettings.cs` — resuelve con `IsNullOrWhiteSpace` (issuer vacío → default), valida `Jwt:Key` (≥16 B, recomendado 32) **al arrancar** y expone `CreateValidationParameters()`. `JwtTokenService` recibe `JwtSettings` en lugar de dos strings y `Program.cs` comparte la misma instancia entre emisión y validación. El arranque registra `[auralearn] JWT issuer <valor>` y avisa si la variable está vacía.
  - **Sin migración ni cambio de contrato.** Los tokens emitidos antes del arreglo no tienen `aud`: hay que volver a iniciar sesión tras el redeploy.
  - **Tests:** 12 nuevos (`JwtSettingsTests`): issuer vacío/en blanco, clave ausente/corta, y el invariante emisión↔validación (token recién emitido validado con los parámetros del API, token sin `aud` rechazado, token con otra clave rechazado). **201/201**.
  - **Verificado E2E:** con `Jwt__Issuer=""` a propósito → `/api/auth/me` `200` (payload con `iss`/`aud`) y `GET /api/admin/users` `200` con rol Admin. ERR-BE-011 / GOTCHA-018.
  - **Pendiente manual:** borrar (o dar valor a) `Jwt__Issuer` en Vercel, verificar `Jwt__Key` y **redeploy**.

## v0.14.1 — 2026-12-01

- **fix(api):** CORS del API desplegado en Vercel bloqueaba las llamadas autenticadas del panel admin.
  - **Síntoma:** `Request header field authorization is not allowed by Access-Control-Allow-Headers in preflight response` desde `https://tutorias-web.vercel.app`.
  - **Causa:** Vercel responde los `OPTIONS` en el **edge** y no los reenvía al contenedor, así que el `AllowAnyHeader()` de `Program.cs` no aplica en producción; `api/vercel.json` es la única fuente de verdad.
  - **Arreglo:** `source` `/api/(.*)` → `/(.*)` (incluye fotos y documentos) y `Authorization` en `Access-Control-Allow-Headers`; `Access-Control-Max-Age: 86400`. `ACAO` sigue con origen exacto (con `Allow-Credentials: true`, `*` es inválido).
  - **Verificado en el deploy:** preflight `204` con `Authorization` permitido, un solo `Access-Control-Allow-Origin` y origen ajeno sin `ACAO`. ERR-BE-010.
  - **Docs:** `deploy-guide.md` paso 3.4 exige actualizar dominio en **dos** sitios (`Cors__Origins` y `vercel.json`).
