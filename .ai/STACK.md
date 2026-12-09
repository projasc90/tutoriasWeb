---
id: stack
priority: 2
loadWhen: tocar-dependencias-o-versiones
maxLines: 80
---

# Stack — AuraLearn

> ⚠️ **No cambiar versiones sin justificación explícita** (ADR + entrada en `version-changes.md`). Las versiones provienen de archivos reales del repo.

## Frontend (`web/` — activo)

Fuente: `web/package.json` (v0.17.0) y `web/components.json`.

| Paquete | Versión | Nota |
|---------|---------|------|
| next | 16.3.6 | App Router; ver `web/AGENTS.md` (docs en `node_modules/next/dist/docs/`) |
| react / react-dom | 19.2.8 | |
| typescript | ^5 | `strict: true` (ver `web/tsconfig.json`) |
| tailwindcss | ^4 | vía `@tailwindcss/postcss`; sin `tailwind.config` (CSS-first) |
| @base-ui/react | ^1.8.0 | primitivas sobre las que se construyen los componentes `ui/` |
| shadcn | ^4.21.0 | CLI; estilo `base-nova`, baseColor `neutral`, RSC `true` |
| class-variance-authority | ^0.7.1 | variantes de botones/badges |
| lucide-react | ^1.47.0 | iconos en `components/ui` |
| @vercel/blob | 2.x | **ADR-009** — subida directa a Vercel Blob desde `web/app/api/blob/upload` (firma de tokens de cliente). Solo en el proyecto `web`; el API .NET usa la REST con `HttpClient`. |
| firebase | ^13.4.0 | **ADR-013** — Firebase Auth para el login con Google (`web/lib/firebase.ts`, init perezoso desde `NEXT_PUBLIC_FIREBASE_*`). Solo cliente; el ID token lo valida el API. || `@googleworkspace/meet-addons` | ^1.2.0 | **ADR-026/027** — SDK del add-on de Meet (`/meet/sidepanel`, `/meet/mainstage`). Solo cliente; `createAddonSession` exige el Project **Number** (`NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER`) y el parámetro `meet_sdk` que inyecta Meet. || cn | ^0.4.0 | `cn` helper (`web/lib/utils.ts` reexporta) |
| tw-animate-css | ^1.4.0 | animaciones Tailwind |
| eslint | ^9 | flat config (`web/eslint.config.mjs`) + `eslint-config-next` 16.3.6 |
| @types/node | ^20 | |

## Backend (`api/` — activo desde 2026-09-28, ADR-003)

Fuente: los `.csproj` reales de `api/`. .NET SDK **10.0.401** (target `net10.0`).

| Componente | Versión | Ubicación |
|------------|---------|-----------|
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 | `AuraLearn.Infrastructure` |
| Microsoft.EntityFrameworkCore.Design | 10.0.12 | `AuraLearn.Infrastructure` + `AuraLearn.Api` |
| FluentValidation | 12.x | `AuraLearn.Application` |
| FluentValidation.DependencyInjectionExtensions | 12.x | `AuraLearn.Api` |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.x | `AuraLearn.Api` |
| Microsoft.IdentityModel.Protocols.OpenIdConnect | 8.23.0 | `AuraLearn.Infrastructure` — **ADR-013**, validación del ID token de Firebase (OIDC + JWKS). Alineado con `System.IdentityModel.Tokens.Jwt` 8.23.0. |
| System.IdentityModel.Tokens.Jwt | 8.23.0 | `AuraLearn.Infrastructure` — ADR-013 (validación del ID token) y **ADR-026** (firma del JWT de service account para Realtime Database). No requiere paquete nuevo para RTDB: el cliente usa `HttpClient`. |
| Swashbuckle.AspNetCore | 10.x | `AuraLearn.Api` |
| xUnit | (template net10.0) | `tests/AuraLearn.Tests` |

- Migraciones EF en `AuraLearn.Infrastructure/Migrations/` con `dotnet ef` (tool global dotnet-ef 10.0.12).
- BD local dev: PostgreSQL en `localhost:5432`, BD `auralearn_dev`, usuario `auralearn` (credenciales solo dev en `appsettings.Development.json`, ignorado por git).
- Tooling: `dotnet ef migrations add ... --project AuraLearn.Infrastructure --startup-project AuraLearn.Api`.

## App móvil (`app/` — activa desde 2026-12-06, ADR-023)

Fuente: `app/pubspec.yaml`. Cliente **Flutter nativo** (Android + iOS) para estudiantes y tutores.

| Paquete | Versión | Uso |
|---------|---------|-----|
| flutter | 3.47.x (Dart 3.13.x) | SDK base |
| flutter_riverpod | 2.x | Estado (`Notifier`/`AsyncNotifier`) |
| go_router | 14.x | Navegación declarativa + guard por rol |
| dio | 5.x | Cliente HTTP (interceptor Bearer) |
| freezed / json_serializable | 2.x / 6.x | Modelos inmutables + codegen |
| flutter_secure_storage | 9.x | Persistencia del JWT |
| firebase_core / firebase_auth / google_sign_in | 3.x / 5.x / 6.x | **ADR-013** — login Google → `POST /api/auth/google` |
| file_picker | 10.x | Comprobante y foto de perfil (multipart). La serie 8.x compila contra API 34 y rompe `assembleRelease`. |
| url_launcher | 6.x | Abrir el enlace de Google Meet |
| intl / flutter_localizations | — | Formato CRC y fecha `America/Costa_Rica` (locale `es_CR`) |

- **Sin Flutter Web** en fase 1: no hay CORS ni subida a Vercel Blob; los archivos van por endpoints multipart.
- **Android:** `compileSdk = 36` en `app/android/app/build.gradle.kts` (los plugins lo exigen).
- URL del API por `--dart-define=API_BASE_URL=…` (Android emulador: `http://10.0.2.2:5037`).
- `google-services.json` / `GoogleService-Info.plist` **fuera de git**.

## Infraestructura

- **Frontend:** Vercel (Next.js nativo; `web/vercel.json`; env `NEXT_PUBLIC_API_URL`, `NEXT_PUBLIC_SITE_URL`).
- **Backend:** contenedor Docker (`api/Dockerfile` multi-stage, usuario no-root, entrypoint con migraciones opt-in) desplegado en **Vercel Container Runtime** (ADR-009). Requiere `PORT=8080` en el proyecto de Vercel.
- **BD en la nube:** **Neon** (Postgres gestionado, connection string pooled por variable de entorno). Local: Postgres 16 en `docker-compose.yml` (puerto 5433) o Postgres dev existente (5432).
- **CI/CD:** GitHub Actions — `.github/workflows/api-ci.yml` (build+tests en PR; build+tests+job `migrate` one-shot contra Neon en `main`; el deploy del contenedor lo hace Vercel desde Git — ADR-009), `.github/workflows/web-ci.yml` (gate lint/tsc/build; deploy nativo de Vercel) y `.github/workflows/app-ci.yml` (formato + analyze + tests de Flutter).
- **Dev OS:** macOS · **Prod OS:** Linux (contenedores).

## Scripts reales (`web/package.json`)

```
npm run dev      # next dev
npm run build    # next build
npm run start    # next start
npm run lint     # eslint
```

No existe script dedicado `type-check`: usar `npx tsc --noEmit` desde `web/`.

## Iconografía y tipografía

- Material Symbols Outlined (Google Fonts) cargado en `web/components/material-icon.tsx` desde el root layout.
- Fuente: Plus Jakarta Sans (`next/font/google`), pesos 400/600/700/800.
