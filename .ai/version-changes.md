---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.13.1) vive en `.ai/archive/version-changes-historico.md`.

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

## v0.14.0 — 2026-11-01

- **feat(admin):** cambio de rol de usuario sin acceso a la base — `PATCH /api/admin/users/{id}/role` con `{"role":"Tutor"}` (Estudiante | Tutor | Admin), `[Authorize(Roles = "Admin")]`.
  - **Backend:** `ChangeUserRoleRequest` + `AdminUserErrors` (DTO), `ChangeUserRoleResult` y `AdminUserService.ChangeRoleAsync` (Application), `IUserRepository.CountByRoleAsync` + implementación EF.
  - **Invariante de negocio:** no se puede quitar el rol Admin al **último** administrador (`USER_ROLE_LAST_ADMIN_REQUIRED`, 422) — la plataforma quedaría sin nadie que apruebe pagos, verifique tutores o edite reglas. Se valida **antes** de escribir, sin depender de un rollback.
  - **Errores:** `400` rol inválido (con `Enum.IsDefined`, porque `Enum.TryParse("99")` devuelve `true`), `404` usuario inexistente, `422 USER_ROLE_UNCHANGED` si ya tiene ese rol.
  - **Efecto del JWT:** el rol viaja en el token con 8 h; tras un cambio el afectado debe **volver a iniciar sesión**. Documentado en el endpoint y en la guía.
  - **Sin migración:** `users.role` ya existía como int.
  - **Tests:** 7 nuevos (`AdminUserRoleTests`): promoción, no encontrado, mismo rol, degradar al último Admin, degradar con otro Admin presente, no contar admins al degradar no-Admin, y mutación de la entidad antes de persistir. **189/189**.
  - **Smoke E2E contra el API real:** `200` al promover, `422 USER_ROLE_UNCHANGED`, `400` con `"Rey"` y con `"99"`, `404` usuario inexistente, `422 USER_ROLE_LAST_ADMIN_REQUIRED` con un único Admin, `401` sin token. BD local restaurada y usuarios de smoke eliminados.
  - **Docs:** `deploy-guide.md` gana la sección *Bootstrap del primer Admin* (registrar → `UPDATE users SET role = 3` → **re-login**), que sigue siendo el único paso manual.
