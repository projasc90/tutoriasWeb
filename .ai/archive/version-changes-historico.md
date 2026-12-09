# Archivo — Version Changes (histórico)

> Movido desde `.ai/version-changes.md` el 2026-12-01 para respetar el límite de
> 70 líneas. No es carga automática: consultar solo al investigar una versión
> concreta.

## v0.30.0 — 2026-12-06 · app 0.1.1

- **fix(api):** configuración crítica **fail-fast** fuera de Development (ADR-024):
  Vercel Blob, `Sinpe__ReceptorPhone` (publicaba `88888888`) y `Cors__Origins`.
- **feat(api):** `ApiExceptionHandler` con `{ error, traceId }`, rate limiting
  10 req/min en `/api/auth/*`, `UseForwardedHeaders`, `RequestContextMiddleware`,
  health JSON y `Kestrel:Limits` 6 MB.
- **fix(api):** `EnableRetryOnFailure(3)` + `CommandTimeout(30)` para Neon.
  ⚠️ Rompió las transacciones manuales → corregido en v0.31.1.
- **fix(web):** `lib/env.ts` + `check-env.mjs` en `prebuild`, 5 cabeceras de
  seguridad + CSP `Report-Only`, SEO completo y `/tutores[/id]` como server
  components con metadata.
- **feat(ci):** dependabot, CodeQL + gitleaks, smoke; runbook y matriz de secretos.
- **test:** `SinpeSettingsTests` (7) → 428/428.

## v0.29.0 — 2026-12-06 · app 0.1.0

- **feat(app):** app Flutter nativa (Android + iOS) para estudiantes y tutores
  (ADR-023): Riverpod + go_router + dio, login solo Google, búsqueda, detalle,
  motor de reserva (bloques 1–4 h), checkout SINPE con polling, monedero y
  sesiones/disponibilidad/ganancias del tutor.
- **feat(api):** `GET /api/catalogs` anónimo sobre `platform_catalogs` (JSON), con
  fallback a `CatalogsJson.Defaults`; migración `AddPlatformCatalogs`.
- **feat(web):** `lib/catalogs.ts` + `use-catalogs.ts` con fallback local.
- **test:** 7 tests de catálogos (**420/420**) y 49 de Flutter.

## v0.22.1 — 2026-12-03

- **fix(cors):** el API acepta los tres orígenes del producto — `https://tuthoras.study`, `https://www.tuthoras.study` y `https://tutorias-web.vercel.app` (`docs/plans/2026-12-03-cors-multiorigen/`).
  - **Causa:** `www` es un origen distinto para CORS y `api/vercel.json` declaraba un único `Access-Control-Allow-Origin`; el preflight lo responde el **edge** de Vercel, así que `Cors__Origins` sola no cambiaba nada (ERR-BE-010 / GOTCHA-017).
  - **edge:** `api/vercel.json` pasa a **una entrada `headers` por origen** (`has` → `origin` con `eq`), ACAO exacto + `Vary: Origin`; se retira `Access-Control-Allow-Credentials` (la sesión usa `Authorization`, no cookies).
  - **backend:** nueva `Infrastructure/Configuration/CorsSettings.cs` (normaliza trim/`/` final/dedupe y falla al arrancar con un origen no absoluto `http`/`https` sin ruta); `Program.cs` loguea `[auralearn] CORS N origen(es): …` y avisa si queda vacía fuera de Development. Sin variable: `http://localhost:3000` en Development, vacío en Production.
  - **docs:** `deploy-guide.md` documenta que un dominio nuevo se sincroniza en **tres** sitios (`Cors__Origins`, `api/vercel.json`, Firebase *Authorized domains*); `infra.instructions.md`, ERR-BE-010 y GOTCHA-017 ampliados.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **308/308** (14 nuevos), `jq . api/vercel.json` válido.

## v0.22.0 — 2026-12-03

- **feat(auth/ui):** identidad visible en el header y paneles con sesiones en rejilla (ADR-018, `docs/plans/2026-12-03-header-auth-sessions-grid/`).
  - **db:** `users` suma `photo_url` (`varchar(500)`, nullable) con la migración `AddUserPhotoUrl` (solo la columna + rollback manual; se descartaron 24 `UpdateData` de `tutors.subjects` que propuso el scaffolder, mismo drift de ADR-012).
  - **backend:** el claim `picture` del ID token de Firebase viaja en `ExternalIdentity.PhotoUrl`, saneado en `FirebaseIdTokenValidator` (solo `http`/`https`, ≤500 chars); `AuthService` la persiste en el alta, en la vinculación por email y la refresca si cambió, **sin borrarla** cuando el token no la trae. `AuthResponse.PhotoUrl`; `GET /api/auth/me` pasa a leer de BD (devuelve `email`, `fullName` y `photoUrl` reales).
  - **frontend:** el header pierde la CTA «Reservar un Tutor» (y `chrome.nav.ctaLabel` sale de `landing-defaults.json`, del seed generado, de `LandingNavDto`, del validador, de `lib/types/landing.ts` y del editor `/admin/landing`). Sin sesión queda un botón **primario** «Iniciar sesión» visible en móvil; con sesión, `UserMenu` (avatar + nombre, rutas por rol y «Cerrar sesión» al final) con cierre por Escape/clic fuera/navegación. Nuevo `use-user-avatar` con prioridad **foto de tutor → foto de Google → iniciales** usando el `Avatar` de base-nova (antes sin uso).
  - **layout:** `/estudiante/reservas`, `/tutor/sesiones` y `/admin/pagos` pasan de lista vertical a `grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3` con tarjetas `h-full` y acciones al pie; contenedores a `max-w-7xl` alineados con los subnavs. La tarjeta de pagos reorganiza metadatos a 2 columnas y botones en fila.
  - **fix:** `ProfilePhotoCard` estaba importado pero no renderizado en `/tutor/perfil`: la foto de perfil del tutor no se podía subir desde la UI. Ahora aparece junto a la tarjeta de verificación.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **294/294** (9 nuevos), `npm run lint` 0 errores (8 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` 23 rutas.

## v0.21.0 — 2026-12-02

- **feat(sessions):** cada reserva confirmada obtiene su **reunion de Google Meet**, visible para estudiante y tutor (ADR-017, `docs/plans/2026-12-02-google-meet-sessions/`).
  - **db:** `reservations` suma `meet_link`, `meet_event_id`, `meet_created_at`, `meet_sync_error` (todas nullable); migración `AddReservationMeetLink` + rollback manual. Se descartaron las 24 `UpdateData` de `tutors.subjects` que propuso el scaffolding (drift conocido, ADR-012).
  - **backend:** puerto `IMeetingScheduler`, `GoogleCalendarSettings` (opcional; falla si está a medias), `GoogleCalendarMeetingScheduler` (refresh token cacheado, `events.insert?conferenceDataVersion=1&sendUpdates=all` con `hangoutsMeet`, polling del `entryPoint` de video, delete) y `DisabledMeetingScheduler`. `ReservationMeetCoordinator` orquesta en los **dos** caminos a `Confirmed` (monedero y approve del Admin), nunca lanza, es idempotente y persiste `meet_sync_error`. `ReservationDto` suma `MeetLink`/`MeetSyncError`; `POST /api/reservations/{id}/meet` (Admin o tutor dueño) reintenta (409 sin confirmar, 503 sin configurar).
  - **frontend:** `Reservation.meetLink`, `retryMeetLink()`, `web/lib/sessions.ts` (ventana 15 min antes / 30 después) y `components/sessions/join-session.tsx` con «Unirse a la sesión» (target `_blank`), estados «Aún no abre»/«Finalizada» y «Generar enlace» para el tutor. Integrado en `/estudiante/reservas`, `/tutor/sesiones` y la confirmación del checkout; el copy del placeholder deja de prometer algo que no ocurre.
  - **decidido:** cuenta de plataforma con refresh token (no OAuth por tutor), creación al confirmar el pago (no al reservar), fallo de Google best-effort con reintento manual, borrado del evento al cancelar y invitación por correo a tutor y estudiante.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **284/284** (18 nuevos), `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit` limpio.
  - **Pendiente manual:** Fase 0 (spike real del `conferenceData` con la cuenta organizadora) y definir `GoogleCalendar__*` en Vercel — ver `docs/plans/2026-12-02-google-meet-sessions/deploy.md`.

## v0.20.0 — 2026-12-02

- **feat(cms):** la página de inicio pasa a ser **editable desde el panel** (ADR-016, `docs/plans/2026-12-02-landing-cms/`).
  - **db:** nueva fila única `landing_settings` (`…0002`) con `content text`, `updated_at`, `updated_by_user_id`; migración `AddLandingSettings` (solo crea la tabla + rollback manual). Sin seed: el contenido por defecto vive en `LandingContentDefaults.SeedJson`.
  - **backend:** `LandingContentDto` tipado por sección + `Sections[]` (el índice es el orden); `LandingContentValidator` (10 claves sin repetir, hero obligatorio, conteos, longitudes, iconos/tonos en listas cerradas, enlaces internos); `LandingContentService`/`LandingContentRepository` con auditoría; `GET /api/landing` (anónimo) y `PUT /api/admin/landing` (Admin, 422 `LANDING_CONTENT_*`).
  - **frontend:** `web/lib/types/landing.ts`; `web/lib/landing/{defaults,tones,icons,server}.ts`; `use-landing-content` (caché de módulo); 13 componentes de `components/landing/` con props tipadas; `app/page.tsx` async con ISR de **60 s**; editor `/admin/landing` (visibilidad + reordenar, 10 secciones, «Restaurar textos actuales») y entrada «Contenido de inicio» en «Mi Panel».
  - **decidido:** iconos y tonos se guardan como **claves** (`verified`, `tertiaryFixed`) y se traducen a clases Tailwind literales (JIT; el panel no puede inyectar CSS). «Mostrar reseñas» oculta solo la sección de testimonios.
  - **scripts:** `web/scripts/export-landing-defaults.mjs` mantiene sincronizado `landing-defaults.json` ↔ `LandingContentDefaults.generated.cs`.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **267/267**, `npm run lint` 0 errores, `tsc --noEmit` limpio, `npm run build` 23 rutas, smoke API+UI verificado.

## v0.19.0 — 2026-12-01

- **feat(reviews):** el estudiante califica (1-5 estrellas + comentario) las sesiones finalizadas y esas reseñas alimentan el rating del tutor (ADR-015).
  - **Backend:** nueva entidad `Review` + migración `AddReviews` (tabla `reviews`, `ux_reviews_reservation_id` único, `ck_reviews_stars_range`, 3 FKs `Restrict`, rollback manual). `IReviewRepository`/`ReviewRepository` y `ReviewService` con la regla `Completed || Slot.EndAt + 1h`, edición 24 h, `DisplayName` («Mariana C.») calculado en servidor y recomputo idempotente de `tutors.rating`/`tutors.reviews`.
  - **API:** `ReviewsController` → `POST /api/reviews` (201/400/403/404/409/422), `PUT /api/reviews/{id}`, `GET /api/reviews/mine`, `GET /api/reviews/tutor/{id}` paginado y público.
  - **Seed:** los 12 tutores pasan de ratings ficticios (4.76-5.00 con 39-201 reseñas) a `0/0`; el catálogo los ordena después de los tutores con reseñas.
  - **Frontend:** `TutorRating`/`StarRow`, `StarRatingInput`, `ReviewDialog`, hooks `use-tutor-reviews`/`use-my-reviews`; modal «Calificar/Editar reseña» en `/estudiante/reservas` y listado real con «Ver más» en `/tutores/[id]` (elimina la reseña hardcodeada).
  - **db/docs:** ADR-015, `docs/plans/2026-12-01-tutor-reviews/`, `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **253/253**, `npm run lint` 0 errores, `tsc --noEmit` limpio, `npm run build` OK.

## v0.18.0 — 2026-12-01

- **feat(payments):** la plataforma pasa a **mono-moneda (₡ CRC) con SINPE Móvil como único método de pago** (ADR-014).
  - **Config única:** nuevo `web/lib/payments.ts` con `PLATFORM_CURRENCY`, `PLATFORM_CURRENCY_SYMBOL`, `ENABLED_PAYMENT_METHODS = ["sinpe"]`, `PAYMENT_METHOD_LABELS` y `crcToUsdReference()`. Reemplaza las **4 copias** de `Math.round(priceCrc / 520)` que había en `profile-form`, `step-subjects`, `step-review` y `onboarding-wizard`.
  - **Header:** eliminado el toggle `CRC ₡ / USD $` (era decorativo: `aria-pressed` fijo, sin estado ni conversión). `components/landing/currency-toggle.tsx` → `site-header.tsx` (el archivo siempre exportó `SiteHeader`); **13 imports** migrados. Eliminados los exports sin consumidores `IconBadge`, `MiniTrustBadge` y `StarGlyph`.
  - **Checkout:** `PaymentMethodCard` pierde el selector de 3 tabs —sin tarjeta ni IBAN, que solo mostraban «próximamente»— y queda una única tarjeta SINPE Móvil con la marca «Único método disponible».
  - **UI sin dólares:** retiradas las props `priceUsd` y los textos `~$X USD` de `tutores`, `mentors`, `application-card`, `subject-cards`, `booking-engine`, `order-summary` y las páginas que los pasaban. `booking-engine` deja de listar «Visa / Mastercard» y «Transferencia IBAN».
  - **Copy:** `rigor`, `steps`, `footer`, `tutor-cta`, `/postular`, `save-action-bar` y `availability-chrome` dejan de prometer tarjeta internacional, IBAN o USD.
  - **Contrato intacto (deuda explícita):** el API sigue exigiendo `PriceUsd` (`1..100`) en la postulación y en el perfil; el frontend lo envía derivado de `crcToUsdReference()` pero **no lo muestra en ninguna parte**. Retirarlo requiere tocar DTOs, servicios, entidad y migración (fuera de este alcance).
  - **docs:** ADR-014, `docs/plans/2026-12-01-mono-moneda-sinpe/`, README, `Instrucciones.md`, `CONTEXT_INDEX`, `PROJECT_MAP` y skill `sinpe-payments`.
  - Testing gate: `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` OK.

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

## v0.13.1 — 2026-11-01

- **fix(infra):** correcciones del **primer despliegue real** en Vercel Container.
  - **Migraciones apuntaban a la BD local (ERR-BE-007):** `dotnet run` aplica `launchSettings.json` → `Development` → `appsettings.Development.json`, cuyo `ConnectionStrings:Default` tiene prioridad sobre `DATABASE_URL_UNPOOLED`. El resultado fue `42P01: relation "tutors" does not exist` en producción con `/health` en `Healthy`. La guía ya exige `ASPNETCORE_ENVIRONMENT=Production`.
  - **Diagnóstico en el arranque:** el log ahora incluye host/base (`… desde PGHOST/PGUSER/PGDATABASE (localhost/auralearn_dev)`, nunca usuario ni contraseña) y avisa `[auralearn] AVISO: N migraciones pendientes` cuando el esquema no está al día (warn-only: si la BD no responde se calla y `/health` sigue informando).
  - **GSS desactivado (ERR-BE-008):** la imagen `aspnet:10.0` no trae `libgssapi_krb5` y Npgsql lo negociaba por defecto (`Prefer`) en cada conexión. `DatabaseConnectionString.DisableUnusedGss` lo pasa a `Disable`; si alguien pide `Require` se respeta.
  - **Build de `web` (ERR-FE-005):** `next build` fallaba con `Can't resolve '@vercel/turbopack-next/internal/font/google/font'` (módulo virtual del self-host de `next/font`). `package.json` usa `next build --webpack` hasta migrar a `next/font/local`.
  - **Migraciones reintentables (ERR-BE-007, confirmado):** el job `migrate` solo corría en `push` a `main` **con cambios en `api/**`**, así que un push que tocaba solo `web/` no lo disparaba y Neon seguía vacío (12 migraciones pendientes, detectadas por el aviso del arranque). Se añade `workflow_dispatch` (Actions → Run workflow) y el secret pasa de `ConnectionStrings__Default` a **`DATABASE_URL_UNPOOLED`**, que es semánticamente la conexión directa y hace visible el nombre real en el log. El paso valida que el secret no esté vacío (`::error::` explícito). Si el host contiene `-pooler`, el modo migraciones imprime un aviso antes de intentar el DDL.
  - **Secret aceptado con dos nombres + Environment secrets (ERR-BE-009):** el primer run manual falló con `secret vacío` porque no existía `NEON_CONNECTION_STRING`. Ahora se lee `secrets.NEON_CONNECTION_STRING || secrets.DATABASE_URL_UNPOOLED`, el job declara `environment: production` (habilita *Environment secrets*) y el guard emite `::notice::` con las tres causas típicas (pestaña *Variables*, otro repo, entorno distinto) más el enlace a Settings. Además se **aborta antes de tocar la BD** si el host contiene `-pooler.` (detección verificada con URL pooled, directa y local).

- **feat(infra):** el API reutiliza las variables que ya inyectan los proveedores; sin `ConnectionStrings__Default` ni nombres propios. ADR-010, plan `docs/plans/2026-11-01-env-vars-reuse/`.
  - **`DatabaseConnectionString`** (`Infrastructure/Configuration`): prioridad `ConnectionStrings__Default` → `DATABASE_URL` → `POSTGRES_URL` → `PGHOST`+`PGPORT`+`PGDATABASE`+`PGUSER`+`PGPASSWORD`; en modo migraciones `DATABASE_URL_UNPOOLED` → `POSTGRES_URL_NON_POOLING` → `PGHOST_UNPOOLED`+`PG*`. **Normaliza las URIs `postgresql://` de Neon a `keyword=value`** (Npgsql solo acepta ese formato: la guía anterior era incorrecta y habría fallado al arrancar). Mapea `sslmode`, `channel_binding`, `connect_timeout`, `application_name`, `options`, `search_path`; ignora `pgbouncer`/`supa`. `SslMode=Require` automático en hosts `.neon.tech`.
  - **`VercelBlobConfiguration`**: reutiliza `BLOB_READ_WRITE_TOKEN` + `BLOB_STORE_ID` (mismos que `web/.env.local`), normaliza el prefijo `store_` para la URL del blob y **falla al arrancar** si el store no coincide con el del token. Sustituye el `Split('_')[3]` de `VercelBlobFileStorage`, que devolvía `store` cuando el id del token venía con prefijo.
  - **Fail-fast:** la validación de Blob se movió antes de `builder.Build()`; la factory de `AddSingleton<IFileStorage>` es perezosa y el error aparecía en la primera subida (403 opacos). El log de arranque indica el **nombre** de la variable de conexión y el store, nunca valores.
  - **Tests:** `api/tests` referencia `AuraLearn.Infrastructure`; **20 nuevos** (181/181). EF Core alineado a 10.0.12 (elimina `MSB3277`) y `Microsoft.AspNetCore.Identity` 2.3.13 → `Microsoft.Extensions.Identity.Core` 10.0.12 (elimina NU1902/NU1903). `dotnet build` **0 warnings**.
  - **Verificado:** arranque con `PG*` y con `DATABASE_URL` (Postgres real) → `/health` `200 Healthy` y `/api/tutors` 200; store id inconsistente → aborta el arranque con mensaje claro; dev local sigue usando `ConnectionStrings:Default`.
  - **Docs:** `deploy-guide.md` (tabla de variables sin `ConnectionStrings__Default`, secret de CI con URL directa, nota de borrar la variable antigua), `infra.instructions.md`, `api/Dockerfile`, `web/.env.example`.

## v0.13.0 — 2026-10-30

- **fix(docker):** el primer build en Vercel Container fallaba con `addgroup: not found` (exit 127). `adduser`/`addgroup` son del paquete Debian `adduser`, ausente en las imágenes slim. Ahora se usa `USER app` (UID/GID 1654, incluido en las imágenes oficiales de .NET 8+, creado con `groupadd`/`useradd` en el template oficial) y `COPY --chown=app:app`; se elimina la creación manual del usuario. GOTCHA-013.

- **feat(infra):** API .NET desplegada en **Vercel Container Runtime** y archivos en **Vercel Blob** (ADR-009, supersede ADR-007/008). Plan en `docs/plans/2026-10-30-vercel-container/`.
  - **Corrección de premisa:** ADR-008 afirmaba que Vercel no soporta contenedores ni .NET. Vercel lanzó Container Runtime (imágenes OCI desde `Dockerfile`, Beta en todos los planes) y publicó guía oficial para ASP.NET Core. Railway deja de ser necesario.
  - **Puerto:** `ENV PORT=8080` en `api/Dockerfile` + variable `PORT` en el proyecto Vercel. Vercel enruta a 80 y la base ASP.NET escucha en 8080 → sin esto, **502 en todas las rutas**. `EXPOSE` no influye en el routing.
  - **Binding único:** `Program.cs` solo hace `app.Urls.Add` si `ASPNETCORE_URLS` no está definido (antes podía registrar el binding dos veces junto al `entrypoint.sh`).
  - **`VercelBlobFileStorage`** (`Infrastructure/Persistence`): implementa `IFileStorage` contra la REST API de Blob (v13) con `HttpClient`. Sin SDK oficial .NET, sin dependencias nuevas. Store **privado**: la lectura pasa por el API, así la autorización de PII sigue en .NET.
  - **`IFileStorage.GetInfoAsync`** (nuevo): metadatos reales del archivo en el store; también implementado en `LocalFileStorage` para mantener paridad dev/prod.
  - **Selección en DI:** `CreateFileStorage` usa Blob si hay `BLOB_READ_WRITE_TOKEN` o `Storage:Provider=VercelBlob`; falla al arrancar si se fuerza Blob sin token (nunca degrada a disco efímero).
  - **Subida directa (rompe el límite de 4.5 MB):** nueva ruta `web/app/api/blob/upload` con `@vercel/blob/client` que emite tokens de cliente. `onBeforeGenerateToken` verifica el JWT contra `GET /api/auth/me` y exige que el pathname cuelgue del usuario autenticado. Nuevos endpoints `POST /api/tutors/me/documents/attach` y `POST /api/tutors/me/photo/attach` que validan tamaño/tipo contra los metadatos reales del store. `uploadTutorPhoto` cae al multipart clásico si no hay store (dev local).
  - **Migraciones:** `api-deploy.yml` deja de publicar imágenes a GHCR y de desplegar a Railway; ahora es `api-ci` (build+tests en PR; build+tests+job `migrate` one-shot contra Neon en `main`). Secret `NEON_CONNECTION_STRING` reemplaza a `RAILWAY_TOKEN`/`RAILWAY_SERVICE`.
  - **Docs:** `infra.instructions.md` reescrito para la nueva topología; nueva guía `docs/plans/2026-10-30-vercel-container/deploy-guide.md`; la guía de Railway queda marcada como superada.
  - **Health checks separados:** `/health` pasó a ser *readiness* real (proceso + PostgreSQL vía `DatabaseHealthCheck` con `CanConnectAsync`) y `/health/live` es *liveness* sin dependencias. Antes `AddHealthChecks()` no registraba ningún check: respondía `Healthy` aunque Neon estuviera caído. Sin paquete nuevo (no se añadió `AspNetCore.HealthChecks.NpgSql`). Verificado local: con BD → `Healthy` 200 en ambas; con BD caída → `/health` `Unhealthy` 503 y `/health/live` sigue `Healthy` 200.
  - **Tests:** **158/158** (9 nuevos del camino `attach`: pathname propio, pathname ajeno rechazado, tamaño declarado ≠ real, content-type no permitido, blob inexistente, identificación bloqueada). Gates verdes: `dotnet build` sin warnings, `lint` 0 errores, `tsc --noEmit` limpio, `npm run build` con 22 rutas.
  - **Validación contra el store real** (la parte sin tests unitarios): contrato REST verificado con el store privado — `PUT /?pathname=` 200 con pathname exacto, `GET /?url=` 200 con `size`/`contentType`, inexistente → 404, `POST /delete` 200. Flujo E2E con `upload()` del SDK: sonda `enabled:true`; sin JWT → 400 `No autenticado`; JWT propio → 200 con `clientToken`; pathname ajeno → 400; categoría inválida → 400; **subida de 4.8 MB (5033165 B) completa** y `head()` confirma tamaño y tipo.
  - **Corrección de un supuesto:** un archivo de 6 MB **no** debe subir (tope de negocio 5 MB aplicado por `maximumSizeInBytes` del token de cliente). El rango que se desbloquea es **4.5–5 MB**, no "cualquier tamaño". Registrado como GOTCHA-012.
  - **Alineación de categorías:** la ruta de tokens esperaba `documents`/`photo`, pero el .NET genera `titulo`/`certificacion`/`identificacion`/`photo`. Corregido en `ALLOWED_CONTENT_TYPES` y en `buildBlobPathname`, para que ambos lados produzcan el mismo pathname.

## v0.12.2 — 2026-10-30

- **fix:** navegación del `SiteHeader` (menú de la landing) no routeaba correctamente.
  - **`#catalogo` frágil:** el ancla vivía en el grid de tutores de `Mentors`, que solo se renderiza con `state === "success"` y con tutores; con API caída o catálogo vacío el enlace no hacía nada. Ahora el `id` está en la `<section>` de los tres estados.
  - **`#como-funciona` mal ubicado:** estaba en la `SearchCard` del hero (arriba), no en `Steps`. Se movió a la sección de pasos; la tarjeta quedó como `id="buscador"`.
  - **Header reutilizado fuera de la portada:** `SiteHeader` se usa en todo el sitio (`/tutores`, paneles, checkout, `/postular`), donde los hash de la landing no existen. `NAV_ITEMS` separa `href` (ruta real) de `hash`, y los hash se resuelven a `/#seccion` cuando `usePathname() !== "/"`.
  - **"Buscar Tutores" y CTA "Reservar un Tutor" → `/tutores`** (directorio real) en lugar del grid de destacados; lo mismo en el CTA del hero, el CTA final y "Ver todas las 140+ materias" (`/tutores`).
  - **Navegación cliente:** `<a>` interno → `Link` en header (nav, login, CTA, `PanelMenu`), `disciplines`, `final-cta`, `tutor-cta` y footer (elimina recargas completas).
  - **`scroll-mt-24`** en las secciones ancla para que el header sticky no tape el título (verificado: top ≈ 96 px).
  - **Footer sin enlaces muertos:** los ítems con `href="#"` (que saltaban al inicio) se renderizan como texto; solo "Buscar Tutores", "Materias Populares" y "Publicar tu Perfil" navegan.
  - **Gates:** lint 0 errores (10 warnings preexistentes), `tsc --noEmit` limpio. Smoke Playwright en `:3001`: anclas (#como-funciona/#disciplinas → top 95.75), `/tutores`, `/postular`, y hash desde página interna (`/#como-funciona`) verdes.

## v0.12.1 — 2026-10-16

- **feat:** contenedores para desplegar la API + frontend en Vercel. Plan `docs/plans/2026-10-16-deploy-containers/`, ADR-008.
  - **Topología (decisión del usuario):** API .NET en contenedor → **Railway** (Vercel no soporta .NET/contenedores) · BD → **Neon** · frontend → **Vercel** · CI/CD → GitHub Actions.
  - **Backend:** `api/Dockerfile` multi-stage (SDK 10 build → aspnet 10 runtime, usuario no-root, imagen sin secretos), `api/entrypoint.sh` (PORT dinámico de Railway; migraciones opt-in `APPLY_MIGRATIONS=true` one-shot), `api/.dockerignore`; `Program.cs`: CORS por entorno (`Cors:Origins` separado por `;`, fallback localhost en dev), PORT dinámico (verificado: 200 en `/health` con `PORT=5099`), modo migraciones one-shot (`ApplyMigrations=true`).
  - **Local:** `docker-compose.yml` (api + postgres 16-alpine, healthcheck, volúmenes pgdata/documents, puerto API 8080).
  - **CI/CD:** `.github/workflows/api-deploy.yml` (PR: build+tests; main: build+tests → imagen a GHCR → migraciones one-shot → redeploy Railway; secrets `RAILWAY_TOKEN`/`RAILWAY_SERVICE`) y `.github/workflows/web-ci.yml` (lint+tsc+build; deploy nativo de Vercel).
  - **Frontend:** `web/vercel.json` (framework nextjs, install `npm ci`), `.env.example` documentado para Vercel (`NEXT_PUBLIC_API_URL`).
  - **Docs:** guía paso a paso Railway+Neon+Vercel en `deploy-guide.md`; `infra.instructions.md` actualizado a la topología real; `.ai/STACK.md` actualizado.
  - **Gates:** 149/149 tests, lint 0 errores, tsc limpio, 3 YAML válidos. **Deuda explícita:** build Docker no verificado localmente (sin Docker/brew en la Mac; Railway lo validará al conectar el repo); despliegue real pendiente (manual, pasos en `deploy-guide.md`); `IFileStorage` → object storage si se requiere durabilidad multi-instancia.

## v0.12.0 — 2026-10-16

- **feat:** panel del estudiante + login exigido al reservar (con retorno al flujo) + gestión de estudiantes en el panel Admin. Plan `docs/plans/2026-10-16-student-panel/`.
  - **Backend:** `[Authorize(Roles = "Estudiante")]` en `Create`/`SubmitComprobante`/`Cancel` (solo estudiantes reservan); `GET /api/admin/users` `[Admin]` (filtro `role`, búsqueda `query` sobre Email/FullName, paginado; 400 rol inválido) con `AdminUserDto`, `AdminUserSearchCriteria` + validador, `AdminUserService`, `IUserRepository.SearchAsync` + EF. Sin migración. DI en `Program.cs`.
  - **Frontend:** `lib/redirect.ts` (redirect interno seguro); `/login` y `/registro` con `?redirect=` de retorno; CTA "Inicia sesión para reservar" en `/tutores/[id]` (banner + Link con `&slot=` preservado, preselección al volver); **panel estudiante** `/estudiante/{reservas,monedero}` (layout + `StudentSubnav`, guard por rol); `/mis-tutorias` → redirect; `/panel` y `PanelMenu` actualizados; **`/admin/estudiantes`** (búsqueda con debounce, filtro rol, paginación); landing Mentors con `GET /api/tutors` real (client, runtime; "Ver Perfil" navega; mock archivado); nav: "Para Universidades" eliminado, Logo → `/`.
  - **Tests:** 149/149 (5 nuevos). **Gates:** verdes (21 rutas). **Smoke E2E navegador verde** (flujo completo sin login → login → retorno con slot → reserva → cancelación; admin filtra/busca).
  - **Deuda explícita:** historial de movimientos del monedero (`GET /api/wallet/movements`, fuera de alcance); claim `email` sin mapear en `/api/auth/me` (preexistente).

## v0.11.0 — 2026-10-12

- **feat:** reglas de reserva definidas por el Admin (booking rules en BD). Plan `docs/plans/2026-10-12-booking-rules/`.
  - **Backend:** entidad `BookingRules` (fila única, 4 reglas nullable + auditoría `updated_at`/`updated_by_user_id` sin FK), migración `AddBookingRules` (seed 12/60/60/14, rollback manual), `IBookingRulesRepository`/`BookingRulesRepository` (upsert), `BookingRulesService` + `UpdateBookingRulesValidator` (rangos por campo), `GET /api/booking-rules` público y `PUT /api/admin/booking-rules` `[Admin]` con errores `BOOKING_RULES_INVALID_*`.
  - **Lógica gobernada por BD:** cancelación usa la anticipación de BD (fallback 12 h), ventana de pago SINPE en `CreateAsync` (fallback 60 min), horizonte ensure-ahead en `TutorService`/`SlotsController` (fallback 14 días). `slotDurationMinutes` persistida pero sin efecto (deuda: granularidad de franjas + índices).
  - **Frontend:** `BookingRules`/`BOOKING_RULES_DEFAULTS`/`fetchBookingRules`/`updateBookingRules` en `api.ts`, hook `use-booking-rules`, tarjetas dinámicas en `/tutor/disponibilidad` (regla sin definir → no se muestra; nota "solo lectura"), **nueva página `/admin/configuracion`** + `BookingRulesForm` (vacío = sin definir), enlace en menú Admin, `mis-tutorias`/checkout leen la regla de BD (FAQ queda estática).
  - **Tests:** 144/144 (23 nuevos TDD). **Gates:** verdes (18 rutas). Smoke curl (GET 200, PUT Admin 200, PUT Estudiante 403, 422 con código) y navegador verdes.
  - **Deuda explícita:** efecto real de duración de slot (ADR futuro), caché de reglas, FAQ estática; usuario Admin de prueba `admin.test@auralearn.dev` creado para el smoke (eliminar).

## v0.10.0 — 2026-10-11

- **feat:** foto de perfil del tutor + X en franjas de disponibilidad. Plan `docs/plans/2026-10-11-tutor-photo-ui/`.
  - **Backend:** `tutors.photo_path` (migración `AddTutorPhoto` + rollback manual), `IFileStorage.SavePhotoAsync` (carpeta `{tutorId}/photo/`, nombre generado por el servidor), `TutorPhotoService` (JPEG/PNG/WebP ≤5 MB, upsert borra previo), `POST /api/tutors/me/photo` (`[Authorize]`) y `GET /api/tutors/{id}/photo` **público** (la foto no es PII de verificación); `photoUrl` en `TutorDto` y `TutorProfileResponse`.
  - **Frontend:** `ProfilePhotoCard` en `/tutor/perfil` (preview + reemplazar + invalidación de caché), foto en perfil público y tarjetas del directorio (fallback a iniciales); **X en la esquina superior derecha** de cada franja de disponibilidad (reemplaza el botón delete inline).
  - **Tests:** 121/121 (9 nuevos TDD). **Gates:** verdes (17 rutas). Smoke API y navegador verdes (upload, GET público, DTO, preview, X por geometría).
  - **Deuda explícita:** moderación de fotos (opcional), recorte de imagen (opcional); deuda histórica vigente (gaps-analysis).

## v0.9.0 — 2026-10-11

- **feat:** portal del tutor fase 2 — títulos acumulables, documentos post-aprobación y materias normalizadas. Plan `docs/plans/2026-10-11-tutor-portal-phase2/`.
  - **Backend:** migración `TutorDocumentsAccumulateTitles` (índice único parcial solo `kind=3`; Título/Certificacion acumulan máx 5 c/u, rollback manual); `TutorDocumentService` — con `Verified` se pueden AGREGAR títulos/certificaciones (sin cambiar el estado) y la identificación responde 409 `IDENTIFICATION_LOCKED`; `SubjectNormalizer` (primera letra mayúscula por palabra, conectores en minúscula) aplicado en submit y update de perfil.
  - **Frontend:** `lib/subjects.ts` (`normalizeSubject` + `suggestSubjectCorrection` con sugerencia inline "¿Quisiste decir X? [Usar]" en wizard y perfil); wizard pide 1..5 títulos acumulables; **nueva pestaña `/tutor/documentos`** (subnav + PanelMenu) con `DocumentsManager` (contadores n/5, agregar en cualquier estado, ID con candado si Verified); `lib/documents.ts` (validación compartida).
  - **Tests:** 112/112 (6 nuevos). **Gates:** `dotnet build`/`test` verdes; `lint`/`tsc`/`build` verdes (17 rutas). Smoke API y navegador verdes (normalización en BD, acumulación post-aprobación, ID bloqueada, subida desde UI 3/5).
  - **Entregable:** `gaps-analysis.md` — 16 gaps priorizados de la fase tutores (críticos: canal de sesión, pizarra realtime, notificaciones email, vista de ganancias).
  - **Deuda explícita:** catálogo maestro de materias en BD; re-verificación de docs agregados post-aprobación (decisión de producto); deuda 0.8.0 vigente.

## v0.8.0 — 2026-10-11

- **feat:** documentos de verificación del tutor + menú condicionado por rol. Plan `docs/plans/2026-10-11-tutor-documents/`.
  - **Backend:** tabla `tutor_documents` (migración `AddTutorDocuments` + rollback manual; índice único parcial `(tutor_id, kind) WHERE kind IN (1,3)`), enum `TutorDocumentKind`, puerto `IFileStorage` + `LocalFileStorage` (disco local fuera del repo; root `Storage:DocumentsRoot`, default `~/.auralearn/uploads/documents`; nombre físico generado por el servidor, sin path traversal), `ITutorDocumentRepository`, `TutorDocumentService` (PDF/JPEG/PNG ≤5 MB, upsert Titulo/Identificacion borra archivo previo, máx 5 certificaciones, `Verified` → 409 `DOCUMENTS_LOCKED`), `POST/GET /api/tutors/me/documents` (multipart) y `GET /api/admin/tutor-documents/{id}/file` (rol Admin, streaming). **Gate de aprobación:** `DecideAsync(approve)` exige los 3 kinds (tutores seed exentos) → 409 `MISSING_DOCUMENTS` con detalle; `AdminTutorApplicationDto.Documents`.
  - **Frontend:** wizard `/postular` a 5 pasos con `StepDocuments` (3 tarjetas, validación espejo, precarga en re-postulación), `useTutorDocuments` (uploads secuenciales + reintento en `Confirmation`), `StepReview` resume archivos; cola admin con sección Documentos + botón "Ver" (blob URL con Authorization); **"Conviértete en Tutor" oculto del header para Tutor y Admin** (`SiteHeader` filtra `NAV_ITEMS` por rol de sesión).
  - **Tests:** 106/106 (16 nuevos TDD: 13 de servicio + 3 de gate). **Gates:** `dotnet build`/`test` verdes; `lint`/`tsc`/`build` verdes (16 rutas). Smoke E2E API y navegador verdes (gate 409 → uploads → approve → descarga 200/403 → DOCUMENTS_LOCKED → rol promovido; wizard con archivos reales; menú condicionado).
  - **Deuda explícita:** "completar documentos" desde la fase "en revisión" (postulaciones previas a 0.8.0 → 409 al aprobar); migración a blob/S3 (puerto `IFileStorage` listo, ADR-007); ver visualmente el botón "Ver" del admin.
  - **ADR nuevo:** 007 (storage local de documentos tras `IFileStorage`).

## v0.7.0 — 2026-10-11

- **feat:** sección del tutor completa — promoción de rol, perfil editable y especialización. Plan `docs/plans/2026-10-11-tutor-profile-complete/`.
  - **Fix crítico de rol:** `TutorApplicationService.DecideAsync(approve)` promueve `users.role` a `Tutor` (nuevo `IUserRepository.UpdateAsync` + `UserRepository.UpdateAsync`); 3 tests TDD. Los endpoints `[Authorize(Roles="Tutor")]` dejan de dar 403 al tutor real; el JWT fija el rol al login → re-login necesario (copy en la UI de estado).
  - **Perfil editable:** `GET/PUT /api/tutors/me/profile` — `TutorProfileController` (`[Authorize]`; 404 sin fila de tutor), `TutorProfileService` + `UpdateTutorProfileValidator` (reglas espejo de la postulación), `TutorProfileResult<T>` tipado; `Rejected` → 409 `PROFILE_REJECTED_USE_REAPPLY`; PUT devuelve el estado canónico (200). Editables: título, especialización, universidad, bio, materias (1–8), tarifas; no editables: Rating/Reviews/Featured/estado/Nombre. 6 tests + 1 de submit con especialización.
  - **Especialización:** migración `AddTutorSpecialization` (columna nullable `tutors.specialization` varchar(100), rollback manual); fluye por `SubmitTutorApplicationRequest`, `AdminTutorApplicationDto`, `TutorDto` (mapeos en `TutorService`).
  - **Frontend:** `/tutor/perfil` (`ProfileForm` con tag-editor + barra sticky, `ProfileStatusCard` con progreso de verificación, motivo de rechazo + CTA re-postular, nota de re-login), layout `/tutor` con `TutorSubnav` (Perfil·Disponibilidad·Sesiones; `SiteHeader` retirado de sesiones/disponibilidad), `/tutor` → redirect a perfil, "Mi perfil de tutor" en `PanelMenu`, especialización en `TutorProfileHeader` y `application-card`; hook `use-tutor-profile`; `fetchTutorProfile`/`updateTutorProfile` en `lib/api.ts`; tipos en `lib/types/tutor-profile.ts`.
  - **Wizard `/postular`:** `StepProfile` pide Especialización (opcional ≤100); payload, `StepReview` y `Confirmation` (ítem "Configura tus horarios") actualizados.
  - **Fix colateral:** test flaky `GenerateSlots_con_reglas_solo_genera_dentro_de_las_franjas` era dependiente de la fecha (ventana de 8 días sin 2 jueves garantizados); ahora alinea el inicio por fecha local CR (GOTCHA-005).
  - **Tests:** 90/90 (11 nuevos). **Gates:** `dotnet build`/`test` verdes; `lint`/`tsc`/`build` verdes (16 rutas, 3 nuevas). Smoke E2E API: postular → GET/PUT perfil → approve → rol Tutor en BD → availability 200.
  - **Deuda explícita:** upload de atestados/documentos del título (diferido por decisión); catálogo maestro de materias; dashboard "Resumen" del panel; reseñas reales; refresh tokens (lag de rol mitigado con re-login + copy).

## v0.6.0 — 2026-10-01

- **feat:** cierre de deuda de reservas (plan `2026-10-01-reservations-closeout/`, 6 fases): migración regenerada con tooling + ensure-ahead cableado (ADR-005); smoke E2E API 15 escenarios → bug arreglado `TryExpireIfDueAsync` (TDD); pago con monedero ADR-006 (`TryDebitAsync` atómico FOR UPDATE, fallback SINPE); `Completed` con liquidación (`PATCH complete` + `TutorPayout` + `tutor-sessions`); disponibilidad semanal (`TutorAvailability`, honoring + purga, `GET/PUT me/availability`, `/tutor/disponibilidad`); reprogramación cancelar+crear. Tests 79/79; gates verdes (13 rutas). Detalle completo en `docs/plans/2026-10-01-reservations-closeout/`.

## v0.5.0 — 2026-09-29

- **feat:** motor de slots y reservas + pago SINPE end-to-end (reemplaza el `nextSlot` demo).
  - **Backend:** entidades `Slot`/`Reservation`/`WalletEntry` + enums; `ReservationStateMachine` (Domain) con tests por transición; `SlotGenerationService` (idempotente, UTC, zona CR via `TimeZoneInfo`); `SinpeComprobanteValidator` (monto exacto, nº confirmación único, receptor, ventana); `ReservationService` (crear idempotente, comprobante, decidir, cancelar con regla 12 h + monedero); **índice único parcial `(slot_id) WHERE status IN (1,2)`** como guardián de exclusividad; migración `AddSlotsAndReservations` con bloque ROLLBACK MANUAL. Endpoints: `GET /api/tutors/{id}/slots`, `POST /api/reservations` (idempotent), `GET /api/reservations`, `GET /api/reservations/{id}`, `POST /api/reservations/{id}/comprobante`, `PATCH /api/reservations/{id}/cancel`, `GET /api/admin/payments`, `PATCH /api/admin/payments/{reservationId}` (rol Admin, motivo ≥10 chars), `GET /api/wallet`. Config `Sinpe:ReceptorPhone` (default `88888888`).
  - **Frontend:** `nextSlotAt` reemplaza `nextSlot`; tipos `Slot`/`Reservation`/`PaymentInfo`/`AdminPayment`/`WalletBalance`/`ReservationStatus`; 10 funciones nuevas en `lib/api.ts`; 4 hooks (`use-tutor-slots`, `use-reservation` + `useReservationPoll`, `use-my-reservations`, `use-admin-payments`); helpers `lib/time.ts` (`Intl` + `America/Costa_Rica`); 4 pantallas nuevas (`/tutores/[id]`, `/checkout/[id]`, `/mis-tutorias`, `/admin/pagos`); `/tutores` actualizado con formato es-CR + Link al perfil.
  - **Tests:** 34 tests nuevos en backend (Reservas/Slots/SINPE/StateMachine/NextSlot) — suite 60/60 verde. TDD obligatorio: cada invariante = test (incluida la máquina de estados).
  - **Gates:** `dotnet build`/`dotnet test` verdes; `npm run lint`/`tsc --noEmit`/`npm run build` verdes (11 rutas generadas).
  - **Deuda explícita:** reprogramación (PATCH reschedule) excluida; CRUD de disponibilidad del tutor (el concepto está en Stitch 02, no implementado); firma digital real del comprobante sustituida por confirmación manual admin (ADR-004); expiración de `PendingPayment` perezosa (60 min, sin workers); aplicar saldo del monedero al pagar (consumir con monto negativo); estado `Completed` con liquidación al tutor; notificaciones por email.
  - **ADRs nuevos:** 004 (confirmación manual SINPE por Admin) y 005 (UTC en BD, zona CR en presentación, slots ensure-ahead). Plan `docs/plans/2026-09-29-slots-reservations/`.

## v0.4.2 — 2026-09-29

- **feat:** panel admin de aprobación de tutores: página `/admin/tutores` protegida por rol Admin (guard client-side), cola de postulaciones (`fetchAdminApplications`), rechazo con motivo obligatorio (modal) y aprobación contra `PATCH {id}/verify`, recarga automática de la cola. Smoke E2E: login admin → cola visible → rechazo validado → `Rejected` + `rejection_reason` en BD. Plan `docs/plans/2026-09-29-admin-panel/`.

## v0.4.1 — 2026-09-29

- **feat:** auth UI en el frontend conectada al backend real: páginas `/login` y `/registro` (validación client-side espejo, estados loading/error), contexto global de sesión `AuthProvider`/`useAuth` (login/register/logout, restauración con validación de expiración JWT), `fetchMe` en `lib/api.ts`, `SiteHeader` con sesión ("Hola, {nombre}" + cerrar sesión). Smoke E2E: login, registro, logout y persistencia en recarga; usuario creado desde la UI en BD. Plan `docs/plans/2026-09-28-auth-ui/`.

## v0.4.0 — 2026-09-29

- **feat:** onboarding del profesor full-stack. Frontend: wizard `/postular` de 4 pasos (cuenta → perfil académico → cursos/tarifa → revisión) + confirmación ≤48 h (`components/onboarding/`, `hooks/use-tutor-application.ts`, `lib/auth.ts`); CTAs "Postular como Docente"/"Conviértete en Tutor" enlazados. Backend: `POST /api/tutor-applications` (202), `GET /api/tutor-applications/status`, `GET /api/admin/tutor-applications` + `PATCH {id}/verify` (rol Admin, rechazo con motivo obligatorio); `Tutor.UserId` (FK cascade + unique) y `RejectionReason`; migración `AddTutorUserId` con rollback manual. 18 tests TDD (25/25); smoke E2E 19 verificaciones. Plan `docs/plans/2026-09-28-tutor-onboarding/`.

## v0.3.0 — 2026-09-28

- **feat:** autenticación en el backend (TDD obligatorio, tests first): `POST /api/auth/register` (hash PBKDF2 con PasswordHasher, rol Estudiante), `POST /api/auth/login` (JWT con claims sub/email/role/name, exp 8h), `GET /api/auth/me` (protegido). Entidad `User` con email único; migración `AddUsersTable` con rollback manual. 7 tests de auth (12/12 total). Paquetes: Microsoft.Extensions.Identity.Core, System.IdentityModel.Tokens.Jwt. Plan `docs/plans/2026-09-28-auth-endpoints/`.

## v0.2.1 — 2026-09-28

- **feat:** primera integración real frontend↔backend: el directorio `/tutores` consume `GET /api/tutors` vía nuevo `web/lib/api.ts` (cliente HTTP tipado) y `web/hooks/use-tutors.ts` (estados, AbortController, debounce). Mock `TUTORS` eliminado; tipo `Tutor` alineado al DTO real; sort client-side en `lib/filters.ts`; `LoadingGrid`/`ErrorState` nuevos; `.env.example` + `.env.local` para `NEXT_PUBLIC_API_URL`. Plan `docs/plans/2026-09-28-connect-frontend-api/`.

## v0.2.0 — 2026-09-28

- **feat:** backend .NET 10 implementado en `api/` (ADR-003): solución Clean Architecture 4 proyectos, EF Core + PostgreSQL con migración `InitialCreate` (rollback manual incluido), seed de 12 tutores, JWT configurado, `GET /api/tutors` con filtros/paginación, healthcheck `/health`, Swagger dev, CORS localhost:3000. 5 tests xUnit. Gate backend verde. BD local `auralearn_dev` creada.

## v0.1.1 — 2026-09-28

- **refactor:** extraídos los mocks de datos fuera de los componentes: `TUTORS` + constantes de filtro a `web/lib/data/tutors.ts`, `MENTORS` a `web/lib/data/mentors.ts`, tipos (`Tutor`, `FilterState`, `SortOption`, `Mentor`) a `web/lib/types/`, y lógica de filtrado/orden a funciones puras en `web/lib/filters.ts` (`applyFilters`/`applySort`). Comportamiento idéntico; plan cerrado en `docs/plans/2026-09-28-extract-mock-data/`.

## v0.1.0 — 2026-09-27

- **feat:** landing pública en `web/` con secciones (hero, trust-strip, rigor, disciplinas, mentores, pasos, testimonios, tutor-cta, FAQ, final-cta, footer) y header con toggle CRC/USD.
- **feat:** directorio `/tutores` con búsqueda, filtros (universidad, nivel, rating, precio, disponibilidad) y orden sobre datos mock.
- **feat:** sistema de diseño base-nova sobre `@base-ui/react` con tokens Material 3 en `app/globals.css` y Material Symbols.
- **docs:** sistema de memoria externa y gobernanza del agente: `.ai/`, `.github/copilot-instructions.md`, `.github/instructions/`, `.github/skills/`, `.github/agents/`, `.github/prompts/`, `.github/errors/`, `.github/templates/`, `docs/plans/`.
- **docs:** ADR-001 (gobernanza) y ADR-002 (sistema de componentes).

## Histórico previo

(vacío — este es el registro inicial)

## v0.17.0 — 2026-12-01

- **feat(auth):** login con **Google (Firebase) como único proveedor de la UI** (ADR-013).
  - **Backend:** nuevo puerto `IExternalIdentityVerifier` (`ExternalIdentity(Subject, Email, FullName)`); `FirebaseSettings` resuelve `iss`/`aud` desde `Firebase__ProjectId` y **falla al arrancar** si falta o tiene forma inválida; `FirebaseTokenVerifier` (OIDC + JWKS cacheado, **refresco único cuando el `kid` es desconocido** — rotación de llaves) y `FirebaseIdTokenValidator` (núcleo testeable: `iss`, `aud`=ProjectId, exp, **solo RS256**, `email_verified=true`).
  - **Endpoint:** `POST /api/auth/google` → `200` con `AuthResponse`, `400` sin token, `401` si no valida. El JWT propio (HS256, 8 h, claims sin cambios) se sigue emitiendo igual.
  - **Resolución de cuenta** (`AuthService.LoginWithGoogleAsync`): por `(external_provider, external_subject)` → por email (**vincula** conservando rol y contraseña) → alta automática como `Estudiante`. Vitrina de seguridad: un token de **otro** proyecto Firebase se rechaza (audiencia) y vincular por email exige `email_verified`.
  - **db:** migración `AddExternalIdentityToUsers` — `users.password_hash` pasa a **nullable** (cuentas solo-Google), nuevas columnas `external_provider`/`external_subject` y índice único parcial `ux_users_external_identity`. `Down()` + `// ROLLBACK MANUAL` (incluye el paso previo de borrar filas con `password_hash IS NULL`). Aplicada en local.
  - **fix:** `LoginAsync` responde **401** (antes habría lanzado con hash nulo) cuando la cuenta se creó solo con Google, sin revelar qué cuentas son de Google.
  - **Frontend:** `web/lib/firebase.ts` con **init perezoso** desde `NEXT_PUBLIC_FIREBASE_*` (el build prerenderiza componentes cliente sin esas variables; inicializar a nivel de módulo rompía el build); `signInWithGoogleIdToken` con `prompt: select_account`; `describeGoogleAuthError` traduce los códigos del SDK. `googleLoginUser(idToken)` en `lib/api.ts`; `loginWithGoogle()` en `useAuth` y `logout()` cierra también Firebase (si no, el popup reutilizaba la cuenta). Componente `GoogleSignInButton` reutilizable. `/login` con Google como acción principal y contraseña como opción secundaria; `/registro` Google-only (informativa, conserva la ruta por el `redirect` de reservas); el wizard `/postular` se identifica con Google y perdió sus campos de email/contraseña.
  - **Env:** `NEXT_PUBLIC_FIREBASE_*` documentadas en `web/.env.example` (valores públicos del SDK) y `Firebase:ProjectId` en `appsettings.json`.
  - **Tests:** **225/225** (9 nuevos: `AuthServiceTests` con alta/vínculo/token inválido/hash nulo; `FirebaseSettingsTests`; `FirebaseIdTokenValidatorTests` con otro proyecto, audiencia distinta, otra llave, expirado, `email_verified` false y `kid` rotado). `dotnet build` 0 warnings; lint 0 errores, `tsc` limpio, `build` 22 rutas. Smoke local: 400/401 en `/api/auth/google` y metadata OIDC resuelta.
  - **Pendiente manual:** probar el popup real; definir `Firebase__ProjectId` en Vercel y añadir el dominio de producción a los *Authorized domains* de Firebase Console.

## v0.16.0 — 2026-12-01

- **feat:** la plataforma pasa de «solo universidades» a **colegio y universidad** (ADR-012).
  - **Contrato (breaking):** `University` → `Institution` en `Tutor`, `TutorDto`, `TutorApplicationDto`, `TutorProfileDto`, `ITutorRepository.TutorSearchCriteria`, servicios y `TutorsController` (`GET /api/tutors?institution=…`). Los 3 DTOs y el JSON del catálogo ahora exponen `institution`.
  - **Sin migración EF:** `AuraLearnDbContext` conserva `.HasColumnName("university")` y el índice `ix_tutors_university_rating`, así que la columna física y el snapshot quedan intactos. Se generó y descartó una migración no-op: EF la llenaba con 24 `UpdateData` sobre `subjects` (drift de seed **preexistente**, ver nota).
  - **Frontend:** nueva fuente única `web/lib/data/institutions.ts` (6 universidades + 5 colegios: MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro) consumida por wizard (`<optgroup>`), perfil del tutor y filtro del directorio. `LEVELS` suma «Colegio (Secundaria)».
  - **Copy:** metadata, hero, footer, trust strip (nuevo MEP), rigor, FAQ, steps, disciplina destacada (PAA + colegio), CTA de tutores, `/postular`, paneles admin y **+1 testimonio de colegio** (grid a 4 columnas).
  - **Tests:** backend **201/201**; `dotnet build` 0 warnings. Frontend: `lint` 0 errores, `tsc --noEmit` limpio, `build` 22 rutas. Smoke real contra Postgres: `?institution=UCR` → 6 tutores y campo `institution` en el JSON.
  - **Nota (deuda preexistente, NO introducida aquí):** `has-pending-model-changes` reporta drift porque `AuraLearnDbContext.HasData` usa collection expressions (`[...]`) y el snapshot guarda `new List<string> { … }`; EF lo interpreta como cambio de seed en `subjects`. Sin impacto en runtime.

## v0.27.0 — 2026-12-04

- **feat(tutor):** el monedero y las liquidaciones recibidas salen de `/tutor/sesiones` y pasan a una página propia, `/tutor/monedero` (`docs/plans/2026-12-04-session-order-wallet/`). `fetchTutorEarnings` + `openPayoutComprobante(token, id, "tutor")` se mueven sin cambios de contrato; el header de sesiones deja de usar `HeaderMetric` y pasa a un **enlace con el saldo** a la página nueva. Ruta registrada en `tutor-subnav.tsx` y en `TUTOR_ITEMS` de `user-menu.tsx`.
- **feat(sesiones):** las listas de sesiones se agrupan y ordenan en el cliente con `web/lib/session-order.ts` (`groupSessions`), compartido por tutor y estudiante. Bloques: **Esperando pago** (por `expiresAt` ASC, caducan en 60 min) → **Por cerrar** (solo tutor: `Confirmed` con `endAt` pasado, `endAt` DESC) → **Próximas** (`startAt` ASC) → **Completadas / anteriores** (`endAt` DESC) → **Canceladas y expiradas** al final. Antes el tutor recibía `OrderByDescending(Slot.StartAt)` (la más lejana arriba) y el estudiante por `CreatedAt`. Los `OrderBy` del repositorio se conservan: el API no cambia.
- **refactor(ui):** los mapas de estado se centralizan en `web/lib/reservation-status.ts` (`RESERVATION_STATUS_LABEL` / `RESERVATION_STATUS_TONE`). El tutor usaba un ternario inline con **todos** los badges en gris y `Rejected` cayendo en el `else`; ahora coincide con el estudiante.
- **style(saldos):** las cards de saldo pasan de relleno a **fondo neutro con borde de color**. `EarningsCard` se extrae a `web/components/tutor/earnings-card.tsx`: `border border-outline-variant border-l-4` + acento `border-l-primary` / `border-l-success` / `border-l-on-surface-variant`, icono en badge tonal y valor con `font-numeric`; sin `shadow-*`. La card del estudiante (`/estudiante/monedero`) aplica el mismo criterio con `border-l-primary`.
- Testing gate: `npm run lint` **0 errores** (8 warnings previos), `tsc --noEmit` limpio, `npm run build` OK (**26 rutas**, `/tutor/monedero` estática). Sin cambios en `api/`: el gate backend no aplica.

## v0.26.1 — 2026-12-04

- **fix(slots):** `OutOfMemoryException` en producción al listar el catálogo (`GET /api/tutors`, anónimo). El bucle de `SlotGenerationService.GenerateSlots` era `while (slotStart.AddHours(1) <= franja.EndLocal)` sobre `TimeOnly`; `AddHours` **envuelve** a las 24 h (`23:00 + 1 h == 00:00`), así que con `EndLocal = 23:00` no terminaba nunca. `AvailabilityService` acepta esa franja (horario nocturno normal), de modo que el fallo era alcanzable desde el panel del tutor. `docs/plans/2026-12-04-slot-generation-oom/`, **ERR-BE-014**, **GOTCHA-039**.
  - **fix(gen):** recorrido de la franja en **minutos enteros** del día (`minute + 60 <= endMinute`): desbordamiento imposible por construcción (máx. 23/día). `EndAt = StartAt.AddHours(1)` en UTC en vez de convertir el fin desde la hora local — antes 23:00 producía `end < start` y los cambios de horario daban duraciones de 0/2 h.
  - **fix(dst):** `zone.IsInvalidTime` antes de `ConvertTimeToUtc`; en el salto de primavera la hora no existe y el BCL lanza `ArgumentException`, que tumbaba el catálogo de un tutor en `Europe/Madrid` o `America/New_York` con franja 02:00–04:00. La hora se omite en vez de inventar el cupo.
  - **fix(purga):** `SlotRepository` delega en el nuevo `SlotGenerationService.IsInsideAvailability`; su `localTime.AddHours(1) <= f.EndLocal` tenía el mismo defecto y nunca purgaba el slot de 23:00. El caso «horario deshabilitado» desaparece: ninguna franja `WeeklyEnabled` casa.
  - **fix(seguridad):** `EnsureAheadAsync` acota la ventana a `SlotGenerationService.MaxWindowDays` (56, espejo de `booking_rules`). El endpoint de slots es **anónimo** y aceptaba `?to=3000-01-01` → OOM sin autenticación. `SlotsController` responde **400 `INVALID_RANGE`** si `from`/`to` son incoherentes.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **378/378** (7 nuevos), incluida una regresión con timeout para que un retorno del bucle infinito falle como test y no cuelgue la suite. Frontend sin cambios funcionales.
  - **Deuda:** sin soporte de franjas que crucen medianoche (22:00–02:00) — el día tendría que vivir en el `DateTime`, no en el `TimeOnly`. Verificación SQL pendiente contra Neon: `api/scripts/verify-slot-oom.sql`.

## v0.26.0 — 2026-12-04

- **feat(cms):** el documento de contenido cubre también la página `/postular` y el editor se reorganiza en dos columnas (ADR-016 ampliado, `docs/plans/2026-12-04-content-editor-postular/`).
  - **feat(postular):** nuevo nodo `postular` (insignia, titular, párrafo y hasta 6 ventajas con icono) en `LandingContentDto`, **antes de `UpdatedAt`** (record posicional). `LandingContentService.WithBlanks()` rellena el nodo con los defaults cuando la fila guardada no lo tiene → **sin migración** y sin romper el `PUT` del editor anterior. `ValidatePostular` exige 1-6 ventajas y los iconos entran en la whitelist compartida.
  - **fix(postular):** la página deja de tener textos hardcodeados y **se elimina el bloque «Ingresos promedio estimados / ₡380.000»**. Pasa a server component `async` con `getLandingContent()` (ISR 60 s) y recibe `chrome` en el header.
  - **refactor(admin):** `/admin/landing` usa `lg:grid-cols-[300px_minmax(0,1fr)]`. Nuevo `content-sidebar.tsx` (lista plana de 12 entradas: 10 secciones con número, flechas y visibilidad + «Página Postular» y «Menú y pie de página»); se eliminan las píldoras, la tarjeta «Secciones y orden» y `section-list-editor.tsx`. El chrome solo se muestra bajo su entrada.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **371/371** (4 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK (25 rutas, `/postular` ISR).
  - **Verificado sobre datos reales:** la fila en `landing_settings` (`2026-12-02`, 13 754 bytes) **no** contenía `postular` y el `GET /api/landing` lo devuelve completo (backfill en lectura).

## v0.25.0 — 2026-12-04

- **fix(booking):** incidente `22001 value too long for type character varying(100)` en `/api/reservations/block` (ADR-022, `docs/plans/2026-12-04-booking-validation-toasts/`).
  - **Causa:** la clave de idempotencia se concatenaba con los ids de los slots y superaba el `varchar(100)` (1 sesión = **101** caracteres; la versión anterior daba 100 exactos). Segunda causa oculta: `ux_reservations_idempotency_key` era único **global** y las N reservas del bloque comparten clave.
  - **Arreglo:** `block-${crypto.randomUUID()}` (longitud fija) + `BLOCK_INVALID_IDEMPOTENCY_KEY` (422) + índice único **parcial** `WHERE booking_group_id IS NULL` (migración `MakeIdempotencyKeyPartialForGroups`).
  - **feat(checkout):** el estudiante **sube el archivo** del comprobante (obligatorio). `reservations.comprobante_storage_path|file_name|content_type|size_bytes` (migración `AddReservationSubjectAndProof`); el servicio valida metadatos reales con `GetInfoAsync` y **exige que la ruta cuelgue del estudiante** (impedía adoptar comprobantes ajenos). Nuevo `POST /api/reservations/{id}/comprobante/file` (multipart, dev) y `GET /api/admin/payments/{id}/comprobante` + botón en `/admin/pagos`. `PaymentMethodCard` pasa de dropzone muerto a `<input type="file">` real.
  - **feat(booking):** la **materia** se valida contra las del tutor y se persiste en `reservations.subject`; viaja en la reserva para que el tutor sepa qué preparar.
  - **fix(booking):** elegir un día ya **no auto-marca** la primera hora (`viewDayKey` vs `activeDayKey`); antes navegar por el calendario creaba selecciones invisibles.
  - **feat(ui):** toasts globales con `@base-ui/react/toast` (ya instalado) — `ToastProvider` en el layout raíz + `useToast()`, integrado en reserva, checkout, tutor y admin. **Conviven** con los mensajes inline.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **364/364** (11 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK, 2 migraciones aplicadas.
  - **Deuda:** mostrar el comprobante al estudiante en `/estudiante/reservas`; `WalletEntryReason` propio para las compensaciones de carrera.

## v0.24.0 — 2026-12-03

- **feat(booking):** comprobantes de liquidación para el tutor, cards rellenas, slots libres reales y bloques de sesiones continuas (ADR-021, `docs/plans/2026-12-03-booking-blocks-tutor-proofs/`).
  - **feat(tutor):** `GET /api/tutors/me/payouts/{id}/comprobante` con **verificación de propiedad** (`GetComprobanteForUserAsync`, 404 si el lote es ajeno). Sección «Liquidaciones recibidas» en `/tutor/sesiones`: los datos ya llegaban al cliente (`earnings.payouts`) y **nunca se pintaban**.
  - **fix(seguridad):** `GetComprobanteAsync` no comprobaba dueño; solo lo salvaba el `[Authorize(Roles="Admin")]` del controller.
  - **ui:** `EarningsCard` pasa a rellena con letras blancas: Pendiente `bg-primary`, Girado `bg-success`, Saldo `bg-inverse-surface`. Se añade el token **`--success` `#146c2e`** al tema (MD3 no traía verde; `tertiary` es marrón).
  - **fix(slots):** el selector ofrecía horas **ya reservadas** — la cadena de lectura nunca cruzaba con `reservations`, así que el 409 aparecía solo al enviar y el contador «N libres» mentía. Nuevo `GetUnavailableSlotIdsAsync` + `SlotAvailabilityService.GetBookableAsync` descartan `PendingPayment`/`Confirmed`. **También** se corrigió `GetNextAvailableStartAsync` (el «próximo cupo» del catálogo anunciaba horas tomadas).
  - **feat(booking blocks):** se elimina el **«Pack 4 Sesiones»** (card muerta, sin rastro en backend) y en su lugar se pueden marcar 1-4 horas **consecutivas** pagadas con un solo comprobante. Nuevo `reservations.booking_group_id` (migración `AddReservationBookingGroup` con `// ROLLBACK MANUAL`): el único de `confirmation_number` pasa a **parcial** por grupo. `POST /api/reservations/block` valida consecutividad (`EndAt[i] == StartAt[i+1]`), mismo tutor y persiste en **una transacción** (todo o nada, con compensación del monedero si hay carrera). `SubmitComprobanteAsync` valida contra el **total** y `DecideAsync` resuelve el bloque entero.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **353/353** (14 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK, migración aplicada.
  - **Deuda:** cancelar una sola sesión de un bloque no está contemplado; la compensación de una carrera usa `CancellationCredit` como motivo prestado.

## v0.23.0 — 2026-12-03

- **feat(admin/payouts):** panel Admin completo y liquidación al tutor por SINPE (ADR-019, ADR-020, `docs/plans/2026-12-03-admin-panel-payouts/`).
  - **db:** `users` suma `is_active`/`deactivated_at`/`deactivation_reason` (migración `AddUserActiveFlag`); nuevas `tutor_payout_batches`/`tutor_payout_items`, `wallet_entries.payout_batch_id` y `booking_rules.platform_commission_percent` (migración `AddTutorPayouts`). Ambas con `// ROLLBACK MANUAL`; se descartaron los 24-25 `UpdateData` de `tutors.subjects` que propone el scaffolder (drift de ADR-012).
  - **comisión:** `BookingRules.PlatformCommissionPercent` (0-50, default 10 %) editable en `/admin/configuracion`. Se aplica al completar; **sin recálculo retroactivo**.
  - **fix crítico en `CompleteAsync`:** acreditaba el 100 % en **dos `SaveChanges` sin transacción**. Ahora acredita el **neto** (`CalculateNetPayout`) y persiste estado + crédito en **una transacción** (`CompleteWithPayoutAsync`), protegido por el índice único parcial `ux_wallet_entries_tutor_payout_reservation`.
  - **liquidación:** `TutorPayoutService` calcula el total **desde el ledger** (nunca desde `PriceCrc`), valida el comprobante contra los metadatos reales del storage, verifica monto (`expectedAmountCrc` en 422) y ejecuta lote + líneas + débito en una transacción con `FOR UPDATE`. Endpoints `GET /api/admin/payouts/pending`, `GET /api/admin/payouts`, `POST /api/admin/payouts`, `POST /api/admin/payouts/comprobante`, `GET /{id}/comprobante` y `GET /api/tutors/me/payouts` (cierra el P1 de ganancias).
  - **cuentas desactivables:** login → **403 `ACCOUNT_DISABLED`**; revocación de JWT en `OnTokenValidated` con caché de 30 s (`AccountStatusCache` + `IAccountStatusInvalidator`); el tutor desactivado desaparece del catálogo y de `/tutores/{id}`; reactivable. Invariantes «no autodesactivarse» y «no dejar el último Admin activo».
  - **admin de tutores:** `GET/PUT /api/admin/tutors` con email, estado, sesiones completadas y pendiente de girar; edición de credenciales, institución, tarifa, bio y materias (email **no** editable).
  - **frontend:** menú del Admin en **dos grupos** («Administración» + «Mi panel de tutor» si tiene perfil); `app/admin/layout.tsx` + `AdminSubnav` (se retira `<SiteHeader />` de las 5 páginas); `/admin/usuarios` con editar/rol/desactivar y `/admin/estudiantes` → redirect; `/admin/liquidaciones` con tabs, selección múltiple, total reactivo y `PayoutDialog`; tarjeta de Ganancias en `/tutor/sesiones`. `Admin` aceptado en las rutas de tutor (backend y `/tutor/disponibilidad`).
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **339/339** (30 nuevos), `npm run lint` 0 errores (8 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` OK (rutas `/admin/usuarios` y `/admin/liquidaciones`).
  - **Deuda:** el comprobante **del estudiante** sigue sin subida de archivo (el dropzone del checkout es UI muerta); desactivar un tutor no cancela sus reservas futuras.

## v0.31.0 — 2026-12-06

- **fix(api):** el filtro **Disponibilidad** del directorio no filtraba nada (el
  parámetro no existía en `TutorSearchCriteria`/`TutorSearchParams`). Nuevo
  `AvailabilityWindow` traduce «Hoy»/«Esta semana»/«Fines de semana» a una ventana
  UTC en hora de Costa Rica; `TutorRepository.SearchAsync` filtra con `EXISTS` sobre
  slots libres. El controller ahora invoca `TutorSearchCriteriaValidator` (estaba en
  DI sin usarse): `pageSize>50` y `availability` inválidos → 400.
- **fix(web):** sitemap paginado de 50 en 50 (pedía `pageSize=500` y el API lo
  rechazaba), paginación real del directorio con reset al cambiar filtros, y
  `/tutores/[id]` deja de pedir el tutor dos veces.
- **refactor(web):** se elimina el filtro **Nivel académico** (el dato no existe).
- **feat(web):** `/terminos`, `/privacidad` y `/ayuda` con metadata y `revalidate`,
  enlazadas desde footer, sitemap y CMS.
- **fix(web):** copy honesto: ya no promete pizarra, bitácora PDF, grabación,
  reembolso 100 % ni WhatsApp 24/7.
- **test:** `AvailabilityWindowTests` (12 casos) → **440/440**.

## v0.31.1 — 2026-12-06

- **fix(api):** `POST /api/reservations/block` devolvía 500 `INTERNAL_ERROR`
  (`docs/plans/2026-12-06-ef-execution-strategy/`, **ERR-BE-015** / **GOTCHA-055**).
  - **Causa:** `EnableRetryOnFailure(3)` (commit `2955085`) instala
    `NpgsqlRetryingExecutionStrategy`, que **rechaza** cualquier operación EF dentro
    de un `BeginTransactionAsync()` manual: `does not support user-initiated
    transactions`. Afectaba a los **seis** sitios con transacción explícita.
  - **fix(transacciones):** nuevo `Infrastructure/Persistence/ReliableTransaction`
    (`RunAsync`, `RunOnceAsync` con `verifySucceeded`, `RunAllowingRejectionAsync`
    para constraints). Aplicado a reservas (alta de bloque, comprobante, decisión,
    completar sesión), monedero, disponibilidad y giros.
  - **fix(checkout):** el débito del bloque ocurría **antes** de persistir las
    reservas y violaba la FK `Restrict`. Ahora se cobra dentro de la transacción,
    con el `reservation_id` real (`TryAddBlockAsync(..., afterInsert)` +
    `TryDebitInCurrentTransactionAsync`); desaparece la compensación muerta.
  - **fix(contrato):** `ReservationDto.Subject` no se mapeaba (llegaba `null`).
  - **test:** primeros tests de integración del repo (`EfTransactionStrategyTests`,
    8 casos) contra PostgreSQL; servicio `postgres` en `api-ci.yml` y
    `AURALEARN_TEST_POSTGRES` en local. Sin servidor se **omiten** con motivo.
- Testing gate: `dotnet build` 0 warnings · `dotnet test` **448/448** con Postgres

## v0.32.0 — 2026-12-08

- **feat(web):** favicon e iconos de app con la marca real (antes el icono era el
  de `create-next-app`).
  - **Fuente:** `design/brand/tuthoras-icon.png` (1480²). Nuevo
    `web/scripts/generate-icons.mjs` (`npm run icons`): recorta el tile azul y
    reconstruye alpha con flood fill + cobertura fraccional + des-premultiplicado.
  - **Salidas:** `app/favicon.ico` (16/32/48), `app/icon.png` (512),
    `app/apple-icon.png` (180 a sangre) y `public/icons/*` (+ `maskable`).
    `manifest.ts` con URLs estables y `theme_color` `#3c59d5`. Se borran
    `app/icon.tsx`/`apple-icon.tsx` y `layout.tsx` deja de declarar `metadata.icons`.
- Testing gate: lint 0 errores · `tsc` limpio · `build` 35 rutas.
