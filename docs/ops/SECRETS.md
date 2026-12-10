# Secretos y variables de entorno — TutHoras

Matriz única de configuración. Si una variable no aparece aquí, no es necesaria.

Última actualización: 2026-12-06

## 1. Dónde vive cada cosa

| Entorno | Mecanismo | Notas |
|---------|-----------|-------|
| Local | `web/.env.local`, `api/.env.local` | Ignorados por git. Plantillas: `web/.env.example`, `api/.env.example`. |
| CI/CD | GitHub → Settings → Secrets and variables → Actions | `secrets.*` para valores sensibles, `vars.*` para URLs públicas. |
| Producción | Proyectos Vercel (`web` y `api`) → Settings → Environment Variables | Separadas por entorno: Production / Preview / Development. |
| Base de datos | Integración Neon ↔ Vercel | Inyecta `DATABASE_URL`, `PG*` en el proyecto `api`. |
| Archivos | Vercel Blob store conectado a ambos proyectos | Inyecta `BLOB_READ_WRITE_TOKEN`, `BLOB_STORE_ID`. |

## 2. Frontend (`web/`) — proyecto Vercel `web`

| Variable | Entornos | Secreta | Notas |
|----------|----------|---------|-------|
| `NEXT_PUBLIC_API_URL` | Todos | No | **Obligatoria**. Falla el build si falta o apunta a localhost. |
| `NEXT_PUBLIC_SITE_URL` | Todos | No | Canonical/OG/sitemap. Prod: `https://tuthoras.study`. |
| `NEXT_PUBLIC_FIREBASE_API_KEY` | Todos | No (pública) | SDK de Firebase. |
| `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN` | Todos | No (pública) | |
| `NEXT_PUBLIC_FIREBASE_PROJECT_ID` | Todos | No (pública) | Debe coincidir con `Firebase__ProjectId` del API. |
| `NEXT_PUBLIC_FIREBASE_APP_ID` | Todos | No (pública) | |
| `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET` | Todos | No | Opcional. |
| `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID` | Todos | No | Opcional. |
| `BLOB_READ_WRITE_TOKEN` | Todos | **Sí** | Firma de subidas directas. Sin él, `/api/blob/upload` responde 501. |
| `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER` | Todos | No (pública) | Add-on de Google Meet. Es el **Project Number** (numérico), no el id `tuthoras`. Opcional: sin ella el sitio funciona y `/meet/*` muestra un aviso. |

## 3. Backend (`api/`) — proyecto Vercel `api`

| Variable | Obligatoria | Fallo si falta | Notas |
|----------|-------------|----------------|-------|
| `PORT` | **Sí** | 502 en todas las rutas | `8080` (Vercel Container). |
| `Jwt__Key` | **Sí** | Aborta el arranque | ≥32 caracteres. Rotarla invalida sesiones (8 h). |
| `Jwt__Issuer` | No | — | Default `AuraLearn.Api`. Vacía = warning. |
| `Cors__Origins` | **Sí** (prod) | Aborta el arranque | Separadas por `;`. Sincronizar con `api/vercel.json` y Firebase Authorized domains. |
| `Sinpe__ReceptorPhone` | **Sí** (prod) | Aborta el arranque | 8 dígitos. En Development cae a `88888888`. |
| `BLOB_READ_WRITE_TOKEN` | **Sí** (prod) | Aborta el arranque | Antes degradaba a disco efímero en silencio. |
| `BLOB_STORE_ID` | Recomendada | Aborta si el par es incoherente | Se deriva del token si falta. |
| `DATABASE_URL` / `PG*` | **Sí** | Aborta el arranque | Inyectadas por la integración Neon. |
| `Firebase__ProjectId` | **Sí** | Aborta el arranque | `tuthoras`. |
| `GoogleCalendar__ClientId` / `__ClientSecret` / `__RefreshToken` | No | Aborta si es parcial | Sin las tres: reservas sin enlace Meet. |
| `Firebase__ServiceAccountJson` | No | — | **Pizarra (RTDB).** JSON completo de la service account en una línea. Sin él el endpoint de salas responde 503 y el resto del producto sigue igual (a diferencia de las variables de arriba, **no** aborta el arranque: la pizarra es aditiva). Da escritura sobre toda la base: rotarla si se filtra. |
| `Firebase__DatabaseUrl` | No | — | Opcional. Si falta se deriva `https://{project_id}-default-rtdb.firebaseio.com`. Debe ser `https`. |
| `CRON_SECRET` | No | Purga apagada (404) | **Mantenimiento de la pizarra.** Vercel Cron llama a `POST /api/whiteboard/maintenance/purge` cada día a las 04:00 UTC y envía `Authorization: Bearer $CRON_SECRET` por su cuenta. Sin esta variable el endpoint responde **404** (apagado, no abierto): un despliegue sin el secreto no expone un borrado masivo. Solo borra salas con `expiresAt` vencido. |
| `Storage__Provider` | No | — | Solo `Local` en dev con volumen persistente. |
| `ApplyMigrations` | No | — | Solo en el job `migrate`. **Nunca** en el servicio. |

## 4. GitHub Actions

| Nombre | Tipo | Usado por | Valor |
|--------|------|-----------|-------|
| `NEON_CONNECTION_STRING` | Secret | `api-ci.yml` (job `migrate`) | URL **directa** (unpooled) de Neon. Acepta también `DATABASE_URL_UNPOOLED`. |
| `APP_API_BASE_URL` | Variable | `app-ci.yml` | URL pública del API para el `--dart-define`. El job falla si está vacía. |
| `SMOKE_API_URL` | Variable | `smoke.yml` | URL pública del API. |
| `SMOKE_WEB_URL` | Variable | `smoke.yml` | URL pública del sitio. |
| `GITHUB_TOKEN` | Automático | `security.yml` (gitleaks) | Lo provee GitHub. |

## 5. Consolas externas (click-ops)

| Sistema | Qué configurar |
|---------|----------------|
| Firebase Console | Proyecto `tuthoras`; **Authorized domains**: `tuthoras.study`, `www.tuthoras.study`, `tutoras-web.vercel.app` y los previews necesarios. |
| Firebase (Android) | SHA-1 y SHA-256 del keystore de release. |
| Google Cloud Console | OAuth consent + refresh token para `GoogleCalendar__*` (ver `docs/plans/2026-12-02-google-meet-sessions/deploy.md`). |
| Google Cloud Console | Add-on de Meet: **Workspace Marketplace SDK** + **Workspace add-ons API**, y un *HTTP deployment* con `sidePanelUrl=https://tuthoras.study/meet/sidepanel`. El manifest está en `docs/plans/2026-12-09-pizarra-meet/deploy.md`. |
| Firebase Console | **Realtime Database** creada (región `us-central1` o la del proyecto) y reglas desplegadas desde `firebase/` (`node firebase/deploy-rules.mjs`, no requiere la CLI). Service account en Configuración → Cuentas de servicio → Generar clave privada → `Firebase__ServiceAccountJson` (proyecto `api` de Vercel). |
| Neon | PITR activo; probar una restauración al menos una vez. |
| Vercel | 2 proyectos, 1 Blob store privado, integración Neon. |

## 6. Rotación

| Secreto | Efecto de rotarlo |
|---------|-------------------|
| `Jwt__Key` | Todas las sesiones se invalidan (los usuarios deben volver a entrar). |
| `Firebase__ServiceAccountJson` | La pizarra deja de poder abrir salas nuevas (503) hasta actualizar la variable; las sesiones ya cerradas no se afectan. Las reglas de RTDB no cambian. |
| `CRON_SECRET` | La purga diaria devuelve 404 y el nodo de la pizarra deja de limpiarse. No afecta a abrir ni cerrar salas. |
| `BLOB_READ_WRITE_TOKEN` | Rompe las subidas en curso; hay que redesplegar. |
| `NEON_CONNECTION_STRING` | Solo afecta al job `migrate`. |
| `GoogleCalendar__RefreshToken` | Los enlaces Meet dejan de generarse hasta re-autorizar. |
