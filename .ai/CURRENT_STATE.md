---
id: current-state
priority: 1
loadWhen: always
maxLines: 60
---

# Estado Actual — TutHoras

**Versión backend:** solución `AuraLearn.slnx` .NET 10 · **Versión frontend:** `0.15.0` (SEMVER en `web/package.json`)

## Completado recientemente

- **Marca visible AuraLearn → TutHoras** (`docs/plans/2026-12-01-rebrand-tuthoras/`, 0.15.0, ADR-011): renombre **solo visual** en `web/` — `metadata` de `layout.tsx`/`postular`, header y footer (monograma `A` → `T`), landing, login, registro, checkout SINPE/IBAN, paneles admin/tutor/estudiante y onboarding. Los nombres legales también cambiaron (`TutHoras Costa Rica`, `TutHoras Centroamérica S.A.`, `© TutHoras, S.A.`). **Intactos por decisión:** namespaces/proyectos `AuraLearn.*`, `AuraLearn.slnx`, CI/Docker, `AUTH_STORAGE_KEY = "auralearn.auth"` (evita logout masivo), `metadataBase` (`https://auralearn.cr`) y `favicon.ico` (icono por defecto de Next). Lint 0 errores / `tsc --noEmit` limpio.

- **JWT sin audiencia → 401 en todo lo autenticado** (`docs/plans/2026-12-01-jwt-audience-fix/`, 0.14.2): con el usuario `admin` logueado, `/api/admin/users` (y cualquier ruta con `[Authorize]`) devolvía `401 Bearer error="invalid_token", error_description="The audience 'empty' is invalid"`. Causa: `builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"` — `??` **solo** cubre `null`, y una variable de entorno definida y **vacía** (`Jwt__Issuer=""`) gana sobre `appsettings.json`; el emisor recibía `""` y `JwtSecurityToken` omitía `iss`/`aud`, así que el API rechazaba sus propios tokens (el login sí devolvía 200/201). Arreglo: `Infrastructure/Configuration/JwtSettings.cs` resuelve una sola vez con `IsNullOrWhiteSpace`, valida la longitud de `Jwt:Key` al arrancar y comparte la instancia entre emisión y validación; el arranque loguea `JWT issuer` y avisa si la variable está vacía. Tests **201/201** (12 nuevos). E2E local con `Jwt__Issuer=""`: `/api/auth/me` 200 y `/api/admin/users` 200 con rol Admin. ERR-BE-011 / GOTCHA-018. **Pendiente manual:** borrar `Jwt__Issuer` vacía en Vercel, redeploy y **re-login**.

- **Cambio de rol desde el panel** (0.14.0): `PATCH /api/admin/users/{id}/role` (`{"role":"Tutor"}`) elimina la dependencia de `psql` para gestionar permisos. Invariante: no se puede quitar el rol Admin al **último** administrador (`USER_ROLE_LAST_ADMIN_REQUIRED`, 422), validada antes de escribir. `400` rol inválido / `404` usuario inexistente / `422 USER_ROLE_UNCHANGED`. El rol viaja en el JWT (8 h) → tras un cambio hay que **volver a iniciar sesión**. Tests **189/189**; smoke E2E con los 7 caminos. El **bootstrap del primer Admin** sigue siendo manual (registrar → `UPDATE users SET role = 3` → re-login), documentado en `deploy-guide.md`.

- **Arreglos del primer despliegue real** (0.13.1): (a) `42P01 relation "tutors" does not exist` — `dotnet run` sin `ASPNETCORE_ENVIRONMENT=Production` cargaba `appsettings.Development.json` y migró la BD **local**; el arranque ahora registra host/base y avisa de migraciones pendientes (ERR-BE-007, GOTCHA-016). Confirmado en el deploy: ya resuelve `desde DATABASE_URL (…neon.tech/neondb)` y detectó `12 migraciones pendientes`; el job `migrate` no había corrido porque solo se dispara con cambios en `api/**` → ahora tiene `workflow_dispatch` y el secret se inyecta como `DATABASE_URL_UNPOOLED`. (b) `libgssapi_krb5.so.2` — GSS desactivado en el resolutor (ERR-BE-008). (c) build de `web` — `next build --webpack` por el módulo virtual `@vercel/turbopack-next` del self-host de fonts (ERR-FE-005). Tests **182/182**.

- **Variables del proveedor reutilizadas** (`docs/plans/2026-11-01-env-vars-reuse/`, 0.13.1, ADR-010): el API ya no necesita variables propias. `DatabaseConnectionString` resuelve `ConnectionStrings__Default` → `DATABASE_URL` → `POSTGRES_URL` → `PG*` y **normaliza las URIs `postgresql://` de Neon a `keyword=value`** (Npgsql no acepta URIs: la guía anterior era incorrecta). Las migraciones prefieren `DATABASE_URL_UNPOOLED`/`POSTGRES_URL_NON_POOLING`. `VercelBlobConfiguration` reutiliza `BLOB_READ_WRITE_TOKEN` + `BLOB_STORE_ID` (mismos nombres que `web/`), normaliza el prefijo `store_` y **falla al arrancar** si el store no coincide con el del token (antes la factory perezosa de DI solo fallaba en la primera subida). Tests **181/181**; `dotnet build` 0 warnings (EF alineado a 10.0.12, `Microsoft.Identity.Core` 10.0.12 sustituye al paquete legacy con advisories).

- **API en Vercel Container + Vercel Blob** (`docs/plans/2026-10-30-vercel-container/`, 0.13.0, ADR-009): la API .NET se despliega como **contenedor en Vercel** (Root `api`, Framework Preset `Container`) y los archivos viven en **Vercel Blob** (store privado). Supersede ADR-007 (disco) y ADR-008 (Railway). Claves: `PORT=8080` obligatorio (Vercel enruta a 80 → sin esto 502); `VercelBlobFileStorage` habla la REST de Blob v13 con `HttpClient`; **subida directa** desde el navegador (`web/app/api/blob/upload` emite tokens) + `POST .../attach` valida metadatos reales y propiedad del pathname — evita el **límite de 4.5 MB** (nuestros documentos son 5 MB). Migraciones fuera del contenedor (job `migrate` en CI). Tests **158/158**; lint/tsc/build verdes (22 rutas).

- **Contenedores + despliegue** (0.12.1, ADR-008 — **superado**): `api/Dockerfile` multi-stage, compose local, CI/CD a Railway. Imagen y `entrypoint.sh` siguen vigentes; topología en Vercel (ADR-009). **Menú** (0.12.2): `NAV_ITEMS` separa `href`/`hash` (`/#seccion` fuera de `/`) y `scroll-mt-24` en anclas.

- **Panel estudiante + login en reserva + admin de estudiantes** (`2026-10-16-student-panel/`, 0.12.0): panel en `/estudiante/{reservas,monedero}`, login con `?redirect=` anti open-redirect, reservas solo rol Estudiante, `/admin/estudiantes`, landing con API real. Tests 149/149.

- **Foto de perfil + X en franjas** (`2026-10-11-tutor-photo-ui/`, 0.10.0): `tutors.photo_path`, `TutorPhotoService`, `POST me/photo` + `GET {id}/photo` público, `ProfilePhotoCard`, X en franjas. Tests 121/121.
- **Portal del tutor fase 2** (`2026-10-11-tutor-portal-phase2/`, 0.9.0): títulos acumulables (máx 5), post-aprobación agrega títulos/certs (ID bloqueada 409), materias normalizadas, `/tutor/documentos`.
- **Reglas de reserva del Admin** (0.11.0) · **Sección del tutor completa** (0.7.0) · **Cierre de reservas** (0.6.0) · **Motor de slots + SINPE** (0.5.0) · **Panel admin** (0.4.2) · **Onboarding tutor** (0.4.0) · **Auth TDD** (0.3.0) · **Backend .NET 10** (ADR-003) · conexión frontend · mocks extraídos · gobernanza (ADR-001/002).

## Pendientes inmediatos

- **P1 del análisis de gaps** (`docs/plans/2026-10-11-tutor-portal-phase2/gaps-analysis.md`): canal de sesión (link videollamada/sala), pizarra digital realtime, notificaciones email, vista de ganancias del tutor (`TutorPayout` existe, sin UI).
- Efecto real de `slotDurationMinutes` (ADR: granularidad de franjas + índices + UI); caché de reglas; FAQ landing estática (marketing).
- Catálogo maestro de materias en BD; re-verificación de docs post-aprobación; "completar documentos" desde "en revisión" (deuda 0.8.0).
- Eliminar usuarios Admin de prueba `admin.test@auralearn.dev` y `admin-smoke-2@test.dev` (creados para smokes).
- Historial de movimientos del monedero (`GET /api/wallet/movements`) — fuera de alcance en 0.12.0 por decisión del usuario.
- **Despliegue real pendiente (manual del usuario):** crear los dos proyectos Vercel (`web`, `api` con Root `api` + preset `Container`), crear el Blob store privado, conectar la integración de Neon al proyecto `api` (inyecta `DATABASE_URL*`/`PG*`) y al de Blob (`BLOB_STORE_ID`), definir variables (`PORT=8080`, `Jwt__Key`, `CORS__Origins`; **borrar** cualquier `ConnectionStrings__Default` antigua), crear el secret `NEON_CONNECTION_STRING` **o** `DATABASE_URL_UNPOOLED` (URL directa) y correr el job `migrate`. Neon sigue **sin esquema** (12 migraciones pendientes): es lo único que falta para que `/api/tutors` deje de dar 42P01. Guía en `docs/plans/2026-10-30-vercel-container/deploy-guide.md`.
- Migrar `IFileStorage` a object storage (S3/R2/Blob) si se necesita durabilidad multi-instancia (volumen Railway es local al servicio).
- Firma digital SINPE real (requiere API del banco; ADR-004 manual vigente).
- Test de concurrencia contra Postgres real (Testcontainers sin configurar) para débito y doble-booking.
- Refresh tokens + rate limiting en login; ADR cookies httpOnly vs localStorage.
- Pizarra digital realtime; notificaciones email; dashboard "Resumen" del panel tutor; reseñas reales; Playwright E2E permanente; Docker/compose; portal público `portal/`.

## Contexto rápido de arquitectura

- **Flujo de reserva:** `/tutores/[id]` (público; sin sesión → CTA `/login?redirect=...&slot=` con retorno y preselección) → slots (ensure-ahead con horizonte de `booking_rules`) → `useReservation.create` (solo rol Estudiante) → `/checkout/{id}` (SINPE con ventana de `booking_rules`, polling 3 s) → comprobante → `/admin/pagos` → approve/reject → `Confirmed` → tutor completa tras `EndAt` (liquidación `TutorPayout`); cancelar ≥ anticipación de `booking_rules` acredita `CancellationCredit`.
- **Reglas de reserva:** `booking_rules` fila única (id `00000000-...-0001`), 4 reglas nullable; el Admin las edita en `/admin/configuracion`; fallback `BookingRulesDefaults` en Application; el tutor las ve en `/tutor/disponibilidad` (solo lectura).
- **Ciclo de vida del tutor:** `/postular` (wizard 5 pasos) → `PendingReview` + docs → admin decide en `/admin/tutores` (gate 409) → approve promueve rol + `Verified` → tutor edita `/tutor/perfil` y `/tutor/disponibilidad`; rechazo → motivo + re-postulación.
- **Documentos:** PII — solo Admin descarga; tutor ve metadatos; identificación única (upsert) y bloqueada tras `Verified` (409); archivos nunca en BD ni repo; materias normalizadas (`SubjectNormalizer`).
- **Exclusividad del slot:** índice único parcial `(slot_id) WHERE status IN (1,2)`; expiración perezosa (`TryExpireIfDueAsync`).
- **Disponibilidad:** franjas en `tutor_availability` (zona del tutor, recurrentes/ancla, excepciones); sin reglas → default CR 08-20 con comida 12-13.
- **Tiempo:** UTC en BD (`timestamptz`); `America/Costa_Rica` solo en generación y presentación (`lib/time.ts`). Alinear rangos por fecha local CR (GOTCHA-005).
- **Roles y auth:** JWT claims `sub/email/role/name`, exp 8 h; `[Authorize(Roles=…)]`; el rol del JWT se fija al login (promoción exige re-login). El menú del header usa el rol de la sesión (`useAuth`).
- **Backend (`api/`):** `Api` → `Application` → `Domain`; `Infrastructure` (DbContext Npgsql, repos, migraciones con rollback manual, `Configuration/` con los resolutores de conexión y de Blob). BD dev `auralearn_dev` (Postgres local 5432) / prod **Neon**: la cadena sale de `ConnectionStrings__Default` o de las variables de la integración (`DATABASE_URL`, `PG*`), normalizada por `DatabaseConnectionString`. Contenedor: `api/Dockerfile` + `entrypoint.sh` (`PORT` dinámico; `ASPNETCORE_URLS` es la única fuente de binding). **Archivos:** `IFileStorage` con dos implementaciones — `LocalFileStorage` (dev, `~/.auralearn/uploads/documents`) y `VercelBlobFileStorage` (prod, REST v13, store privado); se elige por `Storage:Provider` o por la presencia de `BLOB_READ_WRITE_TOKEN`/`BLOB_STORE_ID`.
- **Frontend (`web/`):** Next.js 16.3.6 App Router + React 19 + TS 5 + Tailwind 4 + base-nova. 22 rutas. Tokens MD3 en `globals.css`; fuente Plus Jakarta Sans. Panel estudiante en `/estudiante/*` (layout + `StudentSubnav`); `/mis-tutorias` es redirect de compatibilidad; landing Mentors consume `GET /api/tutors` (client, runtime). **Subidas:** `app/api/blob/upload` emite tokens de Vercel Blob (verifica JWT contra el API); el navegador sube directo y el .NET confirma con `.../attach`.
- **Límite duro:** Vercel Functions rechaza cuerpos > **4.5 MB**. No implementar subidas multipart contra el API para archivos grandes.
