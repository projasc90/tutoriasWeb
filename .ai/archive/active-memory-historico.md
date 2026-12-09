# ACTIVE_MEMORY — historial de entradas

> Entradas retiradas de `.ai/ACTIVE_MEMORY.md` al superar el máximo de 5. Solo
> índice compacto; el detalle vive en `.ai/version-changes.md` (recientes) y
> `.ai/archive/version-changes-historico.md` (≤ v0.22.1).

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.28.0 | Menú con visibilidad, rutas sugeridas e imagen del hero | `2026-12-05-landing-nav-hero-image/` |
| 0.27.0 | Monedero del tutor, orden de sesiones y cards con borde | `2026-12-04-session-order-wallet/` |
| 0.22.1 | CORS multi-origen (`www` es origen distinto; preflight en el edge) | ADR-009 · `2026-12-03-cors-multiorigen/` |
| 0.22.0 | Foto de Google en `users.photo_url` + `UserMenu` + rejilla de sesiones | ADR-018 · `2026-12-03-header-auth-sessions-grid/` |
| 0.21.0 | Google Meet por reserva (cuenta de plataforma, al confirmar pago) | ADR-017 · `2026-12-02-google-meet-sessions/` |
| 0.20.0 | Landing CMS en `landing_settings` + editor `/admin/landing` | ADR-016 · `2026-12-02-landing-cms/` |
| 0.19.0 | Reseñas post-sesión; `tutors.rating` derivado | ADR-015 · `2026-12-01-tutor-reviews/` |
| 0.18.0 | Mono-moneda ₡ + SINPE único método | ADR-014 · `2026-12-01-mono-moneda-sinpe/` |
| 0.17.0 | Login solo con Google (Firebase) | ADR-013 · `2026-12-01-firebase-google-auth/` |
| 0.16.0 | Colegio y universidad en el perfil del tutor | ADR-012 |
| 0.15.0 | Rebrand a TutHoras | ADR-011 |
| 0.14.x | Rol desde el panel, fix JWT sin audiencia | ADR-010 · ERR-BE-011 |
| 0.13.x | API en Vercel Container + Blob | ADR-009 |
| 0.9.0 | Panel del tutor | ADR-005/006 |

---

# Rotado 2026-12-06 (versiones 0.26.x–0.31.0)

## Anterior — Cierre de configuración (0.30.0 / app 0.1.1 / ADR-024)

**Periodo:** 2026-12-06 · `docs/plans/2026-12-06-config-closeout/`

### Qué motivó el cambio
El producto funcionaba pero la configuración fallaba en silencio en tres puntos
de dinero/datos: sin `BLOB_READ_WRITE_TOKEN` en producción la API arrancaba y
escribía comprobantes en disco efímero; sin `Sinpe__ReceptorPhone` publicaba
`88888888`; sin `Cors__Origins` solo avisaba. En el web, 5 `?? "localhost:5037"`
hacían que un deploy sin `NEXT_PUBLIC_API_URL` mostrara "No se pudo conectar".

### Hecho
- **api/**: `ApiExceptionHandler` (`{ error, traceId }`, no ProblemDetails),
  rate limiting 10 req/min por IP en `/api/auth/*` (verificado: la 11 → 429),
  `UseForwardedHeaders`, `RequestContextMiddleware` (X-Request-Id + logging JSON
  en prod), `Kestrel:Limits` 6 MB, `EnableRetryOnFailure(3)` + `CommandTimeout(30)`,
  health JSON (`/health`, `/health/live`), `SinpeSettings` fail-fast, `api/.env.example`.
- **web/**: `lib/env.ts` + `scripts/check-env.mjs` en `prebuild` (falla el build con
  localhost), `next.config.ts` con 5 headers + CSP `Report-Only` + `remotePatterns`,
  `metadataBase` desde `NEXT_PUBLIC_SITE_URL`, `robots`/`sitemap`/`manifest`/
  `icon`/`apple-icon`/`opengraph-image`, `error`/`global-error`/`not-found`/`loading`,
  `/tutores[/id]` como server components con metadata (vista cliente extraída).
- **Infra**: `dependabot.yml`, `security.yml` (CodeQL + gitleaks), `smoke.yml` +
  `scripts/smoke.sh`, `docs/ops/SECRETS.md`, `docs/ops/deploy-runbook.md`.
  `README.md`, `.ai/STACK.md` y `docker-compose.yml` corregidos (Railway → Vercel).
- **app/**: `AppConfig` lanza en `kReleaseMode` sin `API_BASE_URL`.

### Pendiente
- Despliegue real: env de Vercel en ambos proyectos + job `migrate` + `smoke.sh`.
- Revisar el reporte de CSP `Report-Only` antes de endurecerla.
- Guard server-side de rutas: requiere cookie `httpOnly` (ADR pendiente).

## Anterior — App Flutter + catálogos servidos por API (0.29.0 / app 0.1.0)

**Periodo:** 2026-12-06 · **web 0.29.0** · **app 0.1.0** · `docs/plans/2026-12-06-app-flutter/`

### Qué motivó el cambio
- El producto solo tenía cliente web. Se pidió un cliente móvil para los dos roles
  operativos (estudiante y tutor): panel por perfil, búsqueda de tutores, reservas,
  pagos y monedero.
- Los catálogos de la UI (instituciones, niveles, disponibilidades, valoraciones,
  zonas horarias, materias sugeridas, rango de precio) vivían **hardcodeados** en
  `web/lib/data/*.ts`. Duplicarlos en Dart habría creado una tercera fuente de verdad.

### Hecho
- **`GET /api/catalogs`** (anónimo): fila única `platform_catalogs` con documento JSON,
  mismo patrón que `landing_settings`. `CatalogsService` cae a `CatalogsJson.Defaults`
  si no hay fila o el JSON está corrupto. Migración `AddPlatformCatalogs` (sin HasData),
  con `// ROLLBACK MANUAL`.
- **`app/`** (Flutter 3.47 / Dart 3.13): Riverpod + go_router + dio. Feature-first,
  guarda declarativa por rol, `ApiClient` que normaliza errores (`{error}`,
  `ProblemDetails`, **403 sin body**) y re-emite el JWT ante 401 con semáforo.
- **Sin refresh token**: el JWT dura 8 h; el refresco repite `POST /api/auth/google`
  con un idToken fresco de Google (un solo vuelo concurrente).
- **Login solo Google**; si faltan los archivos de Firebase la app **arranca igual** y
  el login muestra el aviso (`initializeFirebaseSafely`).
- **Motor de reserva**: bloques 1..`maxBlockSessions` contiguos, `subject` obligatorio,
  `idempotencyKey = block-<uuid4>` **fija por intento** (se regenera al cambiar selección).
- **Checkout SINPE**: multipart a `/comprobante/file` → `/comprobante`, timer con
  `paymentWindowMinutes`, polling 3 s, vistas terminales.
- **Web**: `lib/catalogs.ts` + `hooks/use-catalogs.ts`; el sidebar del directorio lee
  del endpoint con `CATALOGS_FALLBACK` (usa IIFE async inline por GOTCHA-008).
- Gate: `dart format --set-exit-if-changed lib test` + `flutter analyze` + `flutter test`
  (49 tests) y `.github/workflows/app-ci.yml`.

### Pendiente
- Colocar `google-services.json` / `GoogleService-Info.plist` (fuera de git) y registrar
  SHA-1/SHA-256 en Firebase.
- Editor de catálogos en `/admin/configuracion` (hoy solo SQL).
- Smoke en emulador contra la API local de los 9 pasos de `verification.md`.

## Historial reciente

| Periodo | Tema | Versión |
|---------|------|---------|
| 2026-12-06 | Cierre de configuración fail-fast (ADR-024) | web 0.30.0 |
| 2026-12-06 | Filtro de disponibilidad real + páginas legales | web 0.31.0 |
| 2026-12-06 | App Flutter + catálogos por API (ADR-023) | web 0.29.0 / app 0.1.0 |
| 2026-12-05 | Menú con visibilidad, rutas sugeridas e imagen del hero (0.28.0) | web 0.28.0 |
| 2026-12-04 | Orden de sesiones + monedero del tutor (0.27.0) | web 0.27.0 |
| 2026-12-04 | Comprobante obligatorio + toasts (ADR-022) | web 0.26.0 |
| 2026-12-03 | Bloques de reserva y slots libres (ADR-021) | web 0.24.0 |
- El Admin no conocía los slugs del sitio: el «Destino» de cada enlace era un `<input>`
  de texto libre y había que escribir `/tutores` o `#disciplinas` de memoria.
- No había forma de **quitar** un enlace del menú sin borrarlo (perdías el texto y el orden).
- El recuadro del hero era un `div` con degradado: la migración al CMS perdió la foto que
  traía el diseño original, y no se podía apagar la píldora «En Vivo» ni la tarjeta de sesión.

### Hecho
- **`Hidden` por enlace** en `LandingNavItemDto`/`LandingLinkDto` (`null` → `false`). Ocultar
  conserva el ítem: el editor tiene un interruptor por enlace en menú y pie.
- **Destinos sugeridos**: `web/lib/landing/routes.ts` + `HrefField` (desplegable por grupos +
  «Otra ruta o URL…»). Solo rutas públicas: `/admin/*`, `/tutor/*` y `/estudiante/*` quedan fuera
  porque exigen sesión.
- **Validador con dos reglas**: `hero.search.submitHref` sigue siendo estricto (ruta/ancla);
  menú y pie admiten `http(s)` y rechazan `javascript:`, `data:` y `//host`.
- **Imagen del hero**: `hero.showcase.imagePath` + categoría `landing` en el blob + respaldo
  multipart + `GET /api/landing/hero-image` anónimo. **El endpoint solo sirve rutas
  `{id:N}/landing/{archivo}`** — sin ese filtro publicaría comprobantes.
- **Dos toggles**: `showLiveLabel`, `showSessionCard`; sin tarjeta la píldora flota en la esquina.

### Pendiente
- Revisión visual manual: subir imagen real, apagar toggles, ocultar enlaces y comprobar el
  menú público con y sin sesión (un `Tutor` no debe ver `/postular` aunque esté visible).
- **Deuda**: al reemplazar la imagen no se borra el blob anterior (huérfanos en el store).

## Sprint anterior — OOM en el catálogo por `TimeOnly.AddHours` (0.26.1)

**Periodo:** 2026-12-04 · **frontend 0.26.1** · **ERR-BE-014 / GOTCHA-039** · `docs/plans/2026-12-04-slot-generation-oom/`

### Qué motivó el cambio
- `GET /api/tutors` devolvía 500 y el contenedor moría con `OutOfMemoryException`. El stack
  apuntaba a `SlotGenerationService.GenerateSlots` línea 116 (`slots.Add`) dentro de
  `EnsureAheadAsync` ← `TutorService.SearchAsync`.
- No era un dato corrupto ni un pico de tráfico: la causa estaba en el propio bucle.

### Hecho
- **Causa:** `while (slotStart.AddHours(1) <= franja.EndLocal)` sobre `TimeOnly`. `AddHours`
  **envuelve** a las 24 h (`23:00.AddHours(1) == 00:00`), así que con fin 23:00 la condición
  nunca era falsa. `AvailabilityService` acepta 19:00–23:00 → un horario nocturno normal
  tumbaba el proceso con una petición anónima.
- **Generación** por minutos enteros del día (máx. 23/día; desbordamiento imposible) y fin
  `StartAt.AddHours(1)` en UTC. `zone.IsInvalidTime` omite los cupos del hueco DST (antes
  `ConvertTimeToUtc` lanzaba `ArgumentException` para tutores en Madrid/New York).
- **Purga** de `SlotRepository` delega en `IsInsideAvailability` (mismo `AddHours` defectuoso).
- **Entrada:** `EnsureAheadAsync` acota la ventana a `MaxWindowDays = 56`; `SlotsController`
  responde **400 `INVALID_RANGE`**. El endpoint es anónimo y aceptaba `?to=3000-01-01`.

### Pendiente
- Correr `api/scripts/verify-slot-oom.sql` contra Neon (aquí no había Postgres ni Docker):
  franjas con `end_local = '23:00'`, volumen por tutor y slots con `end_at <= start_at`.
- Deuda: franjas que crucen medianoche (22:00–02:00) no están soportadas por el modelo.
