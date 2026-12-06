# web/ — Frontend TutHoras (Next.js 16)

Aplicación web de TutHoras: landing pública, directorio de tutores, motor de
reserva, paneles de estudiante, tutor y admin, y CMS de la portada.

## Stack

- Next.js 16 (App Router) + React 19 + TypeScript 5
- Tailwind CSS 4 con tokens Material Design 3 (`base-nova`)
- Firebase Auth (Google) en el cliente; el JWT lo emite el API .NET
- Vercel Blob para subida directa de archivos

## Requisitos

- Node 22 (`web/.nvmrc`)
- API .NET corriendo en `http://localhost:5037` (`cd api && dotnet run`)

## Variables de entorno

Copia `.env.example` a `.env.local`. Lo obligatorio:

| Variable | Uso |
|----------|-----|
| `NEXT_PUBLIC_API_URL` | URL del API .NET. **Obligatoria en producción**; no puede ser localhost. |
| `NEXT_PUBLIC_SITE_URL` | Dominio canónico (metadataBase, OG, sitemap). |
| `NEXT_PUBLIC_FIREBASE_*` (4) | Configuración pública del SDK de Firebase. |
| `BLOB_READ_WRITE_TOKEN` | Firma de subidas directas a Blob (server-only). |

`npm run build` ejecuta `prebuild` → `scripts/check-env.mjs`, que falla si falta
`NEXT_PUBLIC_API_URL` o si apunta a localhost. En CI se usa `--allow-local`.

## Comandos

```bash
npm install
npm run dev          # http://localhost:3000
npm run lint         # ESLint
npx tsc --noEmit     # typecheck
npm run env:check    # valida variables de entorno
npm run build        # build de producción (con env:check previo)
```

Gate completo: `npm run lint && npx tsc --noEmit && npm run build`.

## Estructura

```
app/                  rutas (App Router) + metadata, robots, sitemap, manifest
  api/blob/upload/    emisión de tokens para subida directa a Vercel Blob
components/           componentes de UI (landing, tutores, paneles, ui/)
hooks/                hooks de datos y sesión
lib/                  cliente del API, tipos, catálogos, configuración de entorno
scripts/              utilidades de build (check-env, export-landing-defaults)
```

## Convenciones

- El cliente HTTP vive en `lib/api.ts` y devuelve `ApiResult<T>`.
- Las variables de entorno se leen **solo** desde `lib/env.ts`.
- Los catálogos (instituciones, niveles, zonas horarias) vienen de
  `GET /api/catalogs`; nunca se hardcodean.
- Las páginas interactivas se separan de su `page.tsx` para poder emitir
  metadata desde un server component.

## Despliegue

Vercel (proyecto con Root Directory = `web/`). La integración Git despliega
previews por PR y producción al mergear a `main`. Ver `docs/ops/deploy-runbook.md`.

