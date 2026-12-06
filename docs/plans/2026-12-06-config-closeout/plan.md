# Plan — Cierre de configuración

## Bloque A — Backend (`api/`)

| # | Cambio | Archivo |
|---|--------|---------|
| A1 | Exception handler global con `{ error, traceId }` | `AuraLearn.Api/Errors/ApiExceptionHandler.cs` (nuevo), `Program.cs` |
| A2 | Rate limiting: política `auth` (10 req/min por IP) + `[EnableRateLimiting]` | `Program.cs`, `AuthController.cs` |
| A3 | `UseForwardedHeaders` (IP/esquema reales detrás del edge) | `Program.cs` |
| A4 | Blob **fail-fast** fuera de Development | `Program.cs` |
| A5 | `SinpeSettings` con fail-fast; elimina el `?? "88888888"` | `SinpeSettings.cs` (nuevo), `Program.cs` |
| A6 | `[RequestSizeLimit]` + `IFormFile?` en comprobante de reserva y giro; `Kestrel:Limits` | `ReservationsController.cs`, `AdminPayoutsController.cs`, `appsettings.json` |
| A7 | `EnableRetryOnFailure(3)` + `CommandTimeout(30)` | `Program.cs` |
| A8 | CORS **fail-fast** fuera de Development | `Program.cs` |
| A9 | `/health` y `/health/live` con writer JSON + headers mínimos | `Program.cs` |
| A10 | `api/.env.example`, `appsettings.Example.json`, `global.json` | nuevos |
| A11 | `SinpeSettingsTests` (7 casos) | `api/tests/AuraLearn.Tests/SinpeSettingsTests.cs` |

## Bloque B — Web (`web/`)

| # | Cambio | Archivo |
|---|--------|---------|
| B1 | `next.config.ts`: 5 headers, `poweredByHeader:false`, `remotePatterns` | `web/next.config.ts` |
| B2 | `lib/env.ts` + `scripts/check-env.mjs` (`prebuild`); sustituye los 5 fallbacks | `lib/env.ts`, `scripts/check-env.mjs`, `lib/api.ts`, `hooks/use-catalogs.ts`, `lib/landing/server.ts`, `components/landing/hero.tsx`, `app/api/blob/upload/route.ts` |
| B3 | `metadataBase` por `NEXT_PUBLIC_SITE_URL` + OG completo + `viewport` | `app/layout.tsx` |
| B4 | `robots.ts`, `sitemap.ts`, `manifest.ts`, `icon.tsx`, `apple-icon.tsx`, `opengraph-image.tsx` | nuevos |
| B5 | `/tutores` y `/tutores/[id]` → server component con metadata; vista cliente extraída | `app/tutores/page.tsx`, `app/tutores/[id]/page.tsx`, `components/tutores/tutores-directory.tsx`, `components/tutor/tutor-detail-view.tsx` |
| B6 | `error.tsx`, `global-error.tsx`, `not-found.tsx`, `loading.tsx` | nuevos |
| B7 | `engines.node`, `.nvmrc`, README real, `.env.example` corregido | `package.json`, `README.md`, `.env.example` |
| B8 | `authenticate()` del route handler: 401/403 → `null`, resto → 502 con causa | `app/api/blob/upload/route.ts` |

## Bloque C — Observabilidad

| # | Cambio | Archivo |
|---|--------|---------|
| C1 | `RequestContextMiddleware` (X-Request-Id + scope estructurado) + logging JSON en prod | `Middleware/RequestContextMiddleware.cs` (nuevo), `Program.cs` |
| C2 | Errores de render reportados con `digest` | `app/error.tsx`, `app/global-error.tsx` |

## Bloque D — CI/CD e infra

| # | Cambio | Archivo |
|---|--------|---------|
| D1 | Dependabot (nuget, npm, pub, gradle, actions) | `.github/dependabot.yml` (nuevo) |
| D2 | CodeQL (C# + TS) + gitleaks | `.github/workflows/security.yml` (nuevo) |
| D3 | `env:check` en `web-ci`; fallo si `APP_API_BASE_URL` vacía en `app-ci` | workflows |
| D4 | Smoke post-deploy | `scripts/smoke.sh`, `.github/workflows/smoke.yml` (nuevos) |
| D5 | README raíz, `STACK.md`, `docker-compose.yml` corregidos | varios |
| D6 | Matriz de secretos y runbook | `docs/ops/SECRETS.md`, `docs/ops/deploy-runbook.md` |

## Bloque E — Flutter

| # | Cambio | Archivo |
|---|--------|---------|
| E1 | `AppConfig` falla en release sin `API_BASE_URL` | `app/lib/core/config/app_config.dart` |

## Orden ejecutado

A3 → A2 → A1 → A4/A5/A6/A7/A8/A9 → A10/A11 → B2 → B1/B3/B4/B5 → B6/B7/B8 → C1 → D1-D6 → E1 → cierre de contexto.
