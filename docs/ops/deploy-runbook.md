# Runbook de despliegue — TutHoras

Checklist manual (click-ops) del despliegue real. El código y el CI ya están
cubiertos; esto es lo que vive en consolas.

Topología: **Vercel** (proyecto `web`, Next.js) + **Vercel Container Runtime**
(proyecto `api`, Dockerfile de `api/`) + **Neon** (Postgres) + **Vercel Blob**.

---

## 1. Proyecto Vercel `web`

- Root Directory: `web/` · Framework: Next.js
- Environment Variables (Production **y** Preview):

| Variable | Valor |
|----------|-------|
| `NEXT_PUBLIC_API_URL` | URL pública del proyecto `api` (sin `/` final) |
| `NEXT_PUBLIC_SITE_URL` | `https://tuthoras.study` |
| `NEXT_PUBLIC_FIREBASE_API_KEY` | Firebase Console → SDK web |
| `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN` | `tuthoras.firebaseapp.com` |
| `NEXT_PUBLIC_FIREBASE_PROJECT_ID` | `tuthoras` |
| `NEXT_PUBLIC_FIREBASE_APP_ID` | Firebase Console |
| `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET` | opcional |
| `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID` | opcional |
| `BLOB_READ_WRITE_TOKEN` | del store (conectado al proyecto) |

- Dominios: `tuthoras.study`, `www.tuthoras.study` (redirect apex → www o viceversa, decisión de producto).

## 2. Proyecto Vercel `api`

- Root Directory: `api/` · Framework Preset: **Container**
- Environment Variables:

| Variable | Valor |
|----------|-------|
| `PORT` | `8080` (**crítico**: sin él, 502) |
| `Jwt__Key` | ≥32 caracteres aleatorios |
| `Cors__Origins` | `https://tuthoras.study;https://www.tuthoras.study;https://tutorias-web.vercel.app` |
| `Sinpe__ReceptorPhone` | número real de 8 dígitos |
| `BLOB_READ_WRITE_TOKEN` | mismo token del store |
| `BLOB_STORE_ID` | `store_...` del store |
| `Firebase__ProjectId` | `tuthoras` |
| `GoogleCalendar__*` | opcional (ver plan de Meet) |

- La integración Neon inyecta `DATABASE_URL` y `PG*`. No definir `ConnectionStrings__Default` salvo override deliberado.

## 3. Neon + Blob

1. Crear el proyecto en Neon y conectar la integración a **ambos** proyectos de Vercel.
2. Crear el Blob store con acceso **Private** y conectarlo a `web` y `api`.
3. Verificar que `BLOB_STORE_ID` del store coincide con el que ve el API (el API falla al arrancar si no).

## 4. GitHub

Settings → Secrets and variables → Actions:

| Tipo | Nombre | Valor |
|------|--------|-------|
| Secret | `NEON_CONNECTION_STRING` | URL directa (sin `-pooler`) de Neon |
| Variable | `APP_API_BASE_URL` | URL pública del API |
| Variable | `SMOKE_API_URL` | URL pública del API |
| Variable | `SMOKE_WEB_URL` | URL pública del sitio |

## 5. Firebase Console

- Authorized domains: `tuthoras.study`, `www.tuthoras.study`, `tutorias-web.vercel.app` y dominios de preview que se necesiten.
- Android: registrar SHA-1 y SHA-256 del keystore de release.
- Descargar `google-services.json` y `GoogleService-Info.plist` ( **no** se versionan).

## 6. Primer despliegue

1. Merge a `main` → Vercel construye `web` y `api`; `api-ci` corre build + tests.
2. Ejecutar el job `migrate` (`workflow_dispatch` en `api-ci` si no corrió).
3. Ejecutar `smoke` (`workflow_dispatch`) o en local:
   ```bash
   SMOKE_API_URL=... SMOKE_WEB_URL=... bash scripts/smoke.sh
   ```
4. Verificar manualmente: login con Google, reserva de una sesión, subida de comprobante, panel Admin.

## 7. Backups

- Neon: confirmar que PITR está activo en el plan contratado.
- Ejecutar **una** restauración de prueba en una rama de Neon y documentar el resultado.

## 8. Verificación de cada despliegue posterior

| Check | Comando |
|-------|---------|
| Liveness | `curl -fsS $API/health/live` |
| Readiness | `curl -fsS $API/health` |
| Catálogos | `curl -fsS $API/api/catalogs` |
| Portada | `curl -fsS $WEB/ -o /dev/null -w '%{http_code}'` |
| Cabeceras | `curl -sSI $WEB/ \| grep -i strict-transport-security` |
| SEO | `curl -fsS $WEB/robots.txt`, `$WEB/sitemap.xml` |

Todo esto lo automatiza `scripts/smoke.sh` vía `.github/workflows/smoke.yml`.
