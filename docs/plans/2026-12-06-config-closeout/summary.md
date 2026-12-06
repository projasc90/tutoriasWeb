# Summary — Cierre de configuración

**Fecha:** 2026-12-06 · **ADR-024** · `web` 0.30.0 · `app` 0.1.1

## Qué se hizo

### Backend (`api/`)
- **Fail-fast en producción** para tres configuraciones que antes degradaban en
  silencio: credenciales de Vercel Blob (caía a disco efímero), `Sinpe__ReceptorPhone`
  (publicaba `88888888`) y `Cors__Origins` (solo avisaba). Verificado con arranque
  real: los tres abortan con mensaje accionable.
- **`ApiExceptionHandler`** global que devuelve `{ error, traceId }` — se conserva
  el contrato que ya consumen `web/lib/api.ts` y la app Flutter, en lugar de
  adoptar `ProblemDetails`.
- **Rate limiting** (ventana fija, 10 req/min por IP) en `register`, `login` y
  `google`, con respuesta 429 `{ error: "RATE_LIMITED" }`. Verificado en runtime:
  la petición 11 recibe 429.
- **`UseForwardedHeaders`** para que la IP y el esquema lleguen del edge de Vercel
  (prerrequisito del rate limiting).
- **`RequestContextMiddleware`**: `X-Request-Id` por petición (respeta el entrante
  si es seguro), scope estructurado y logging JSON en producción.
- `[RequestSizeLimit]` + `IFormFile?` en los dos endpoints multipart que no lo
  tenían (comprobante de reserva y de giro); `Kestrel:Limits` a 6 MB.
- EF Core con `EnableRetryOnFailure(3)` + `CommandTimeout(30)` (Neon se suspende).
- `/health` y `/health/live` con writer JSON (`status`, `checks`, `requestId`).
- `SinpeSettings` nuevo con 7 tests; `api/.env.example`, `appsettings.Example.json`, `global.json`.

### Web (`web/`)
- **`lib/env.ts` + `scripts/check-env.mjs`**: los 5 fallbacks a `localhost:5037`
  desaparecen. El build falla si `NEXT_PUBLIC_API_URL` falta o apunta a localhost.
- **`next.config.ts`**: 5 cabeceras de seguridad (HSTS, nosniff, Referrer-Policy,
  Permissions-Policy, X-Frame-Options), CSP en `Report-Only`, `poweredByHeader:false`,
  `images.remotePatterns`.
- **Metadata real**: `metadataBase` desde `NEXT_PUBLIC_SITE_URL` (adiós
  `auralearn.cr`), OG con imagen, canonical, twitter, `viewport` con `themeColor`.
- **Archivos de convención nuevos**: `robots.ts`, `sitemap.ts` (incluye perfiles
  de tutor), `manifest.ts`, `icon.tsx`, `apple-icon.tsx`, `opengraph-image.tsx`.
- **`/tutores` y `/tutores/[id]`** pasan a server components con metadata propia;
  la vista interactiva vive en `components/tutores/tutores-directory.tsx` y
  `components/tutor/tutor-detail-view.tsx`. El perfil inexistente ahora da 404.
- **`error.tsx`, `global-error.tsx`, `not-found.tsx`, `loading.tsx`**.
- El route handler de Blob distingue 401/403 (sesión inválida) de 502 (API mal
  configurada) en lugar de devolver «No autenticado» en ambos casos.
- `engines.node`, `.nvmrc`, `.env.example` corregido, `README.md` real.

### CI/CD e infra
- `dependabot.yml` (nuget, npm, pub, gradle, actions).
- `security.yml`: CodeQL (C# + TS) + gitleaks con historial completo.
- `smoke.yml` + `scripts/smoke.sh`: health, catálogos, portada, SEO y cabeceras.
- `web-ci` ejecuta `env:check`; `app-ci` falla si `APP_API_BASE_URL` está vacía.
- Corregidos `README.md`, `.ai/STACK.md`, `docker-compose.yml` (Railway → Vercel,
  healthcheck del api, `restart`, `Sinpe__ReceptorPhone`).
- `docs/ops/SECRETS.md` y `docs/ops/deploy-runbook.md`.

### App Flutter
- `AppConfig` lanza en `kReleaseMode` si falta `API_BASE_URL`, en vez de apuntar
  en silencio a `10.0.2.2:5037`.

## Por qué importa

Tres de estos fallos eran de dinero o de datos: pagos a un número falso, pérdida
de comprobantes y documentos al reciclar la instancia, y sesiones bloqueadas sin
explicación. El resto es lo que hace que el primer despliegue real no se
convierta en una sesión de depuración a ciegas.

## Deuda registrada

1. Guard de rutas server-side: requiere migrar el JWT a cookie `httpOnly` (ADR futuro).
2. Sentry / OpenTelemetry (requiere ADR de librería).
3. CSP estricta: pasar de `Report-Only` cuando el reporte quede limpio.
4. `AddDbContextPool`: evaluar con prueba de carga.
5. Editor de catálogos en `/admin/configuracion` (pendiente previo, no tocado aquí).
