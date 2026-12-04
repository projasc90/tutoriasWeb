---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle completo; las anteriores resumen en tabla compacta.

## Sprint actual — CORS multi-origen para `tuthoras.study` (0.22.1)

**Periodo:** 2026-12-03 · **Versión:** backend .NET 10 · frontend 0.22.1 ·
**ADR-009 ampliado** · `docs/plans/2026-12-03-cors-multiorigen/`

### Hecho
- **Orígenes vigentes:** `https://tuthoras.study`, `https://www.tuthoras.study` y
  `https://tutorias-web.vercel.app`. `www` es un origen **distinto**: no basta con el apex.
- **Dos capas que deben coincidir.** *Edge (manda en producción):* `api/vercel.json` lleva
  **una entrada `headers` por origen** con `has: [{ type: "header", key: "origin",
  value: { eq: "…" } }]`, su ACAO exacto y `Vary: Origin`. *Runtime:* `CorsSettings`
  normaliza `Cors__Origins` y valida al arrancar.
- **Sin `Access-Control-Allow-Credentials`:** la sesión viaja en `Authorization` (localStorage),
  no hay cookies (`web/lib/api.ts` nunca usa `credentials: "include"`).
- **`CorsSettings.Resolve(read, isDevelopment)`:** trim, sin `/` final, dedupe `OrdinalIgnoreCase`,
  descarta vacíos; falla con un origen no absoluto `http`/`https` sin ruta ni credenciales.
  Sin variable: `http://localhost:3000` en Development, **lista vacía** en Production.
- **Diagnóstico:** `[auralearn] CORS N origen(es): …` al arrancar + `AVISO` si queda vacía
  fuera de Development (mismo patrón que `JWT issuer`).
- Tests **308/308** (14 nuevos), build 0 warnings, `jq . api/vercel.json` válido.

### Gotchas de esta tarea
- Tocar solo `Cors__Origins` **no arregla** un dominio nuevo: el preflight lo responde el edge
  y `Access-Control-Allow-Origin` admite un valor por respuesta (ERR-BE-010 / GOTCHA-017).
- Síntoma del dominio sin regla: *No 'Access-Control-Allow-Origin' header is present* — no el
  clásico *authorization is not allowed*, que es cuando falta el header en la lista.
- `has` no se evalúa en `vercel dev` (sí desplegado): validar con `curl` tras el redeploy.

### Pendiente / siguiente
- **Manual:** `Cors__Origins` en Vercel `api` + ambos dominios en el proyecto `web` y en
  *Authorized domains* de Firebase; **redeploy** y curl por origen (`verification.md`).
- Si el ACAO saliera duplicado (edge + middleware), desactivar `UseCors()` en Production.

## Sprint anterior — Header con identidad visible + sesiones en rejilla (0.22.0)

**Periodo:** 2026-12-03 · **Versión:** backend .NET 10 + migración `AddUserPhotoUrl` ·
frontend 0.22.0 · **ADR-018** · `docs/plans/2026-12-03-header-auth-sessions-grid/`

### Hecho
- **Contrato CMS reducido:** `chrome.nav.ctaLabel` se elimina en **6 puntos** (JSON canónico →
  seed generado → `LandingNavDto` → `LandingContentValidator` → `lib/types/landing.ts` → editor).
  Los JSON ya guardados siguen deserializando (propiedad ignorada) y se limpian al guardar.
  `panelLabel` sobrevive como `aria-label` del menú.
- **Header:** sin sesión → botón primario «Iniciar sesión» (ya visible en móvil). Con sesión →
  `components/auth/user-menu.tsx` con avatar + nombre; el desplegable lleva rutas por rol y
  «Cerrar sesión» **al final**. Ya no hay CTA a `/tutores` (el ítem «Buscar Tutores» ya existía).
- **Foto:** `users.photo_url` desde el claim `picture` del ID token **ya verificado** (saneado a
  `http`/`https` y ≤500 chars). El JWT **no** la lleva: se resuelve por `AuthResponse`/`getMe`.
  `/me` pasa a leer de BD y de paso corrige el `email` que no se mapeaba desde los claims.
- **Prioridad del avatar:** foto de perfil del tutor (`tutors.photo_path`) → foto de Google →
  iniciales. `use-user-avatar` reconsulta al montar (sin caché de módulo) para reflejar cambios.
- **Rejilla:** `grid-cols-1 / md:2 / xl:3` en los tres paneles, tarjetas `h-full` con `mt-auto`,
  contenedores a `max-w-7xl` (alineados con `StudentSubnav`/`TutorPageHeader`).
- Tests **294/294** (9 nuevos), `dotnet build` 0 warnings, lint 0 errores, `tsc` limpio, build 23 rutas.

### Gotchas de esta tarea
- **ESLint react-hooks v6** rechaza `useEffect(() => setOpen(false), [pathname])`: se modela como
  `openOn: string | null` comparado con `usePathname()` (cierre al navegar sin efecto).
- El scaffolder de EF repite los **24 `UpdateData`** de `tutors.subjects`: hay que reescribir la
  migración a mano (2ª vez; ver ADR-012 y GOTCHA de 0.21.0).
- `dotnet build/test` **falla en el sandbox** de la terminal: NuGet crea un mutex en
  `/tmp/.dotnet/shm` (EPERM). Hay que ejecutarlo fuera del sandbox y con `DOTNET_CLI_HOME=api/cli-home`.
- `ProfilePhotoCard` estaba **importado y nunca renderizado** en `/tutor/perfil`: nadie podía subir
  foto de tutor desde la UI. Se conectó en esta tarea.
- `useUserAvatar` con caché de módulo NO sirve: el header se remonta al navegar y la URL de la foto
  es estable, así que se versiona con `?v=<timestamp>` en cada consulta.

### Pendiente / siguiente
- **Manual:** `dotnet ef database update` (local y Neon) y `Firebase__ProjectId` para el smoke real.
- Sin foto subible para estudiante/admin: si se necesita, replicar `TutorPhotoService`.
- Si `/admin/pagos` se ve comprimido a 3 columnas en ~1280 px → `xl:grid-cols-2` solo ahí.

## Sprint anterior (2) — Canal de sesión con Google Meet (0.21.0)

**Periodo:** 2026-12-02 · **Versión:** backend .NET 10 + migración `AddReservationMeetLink` ·
frontend 0.21.0 · **ADR-017** · `docs/plans/2026-12-02-google-meet-sessions/`

### Hecho
- **Por qué no OAuth del usuario:** `web/lib/firebase.ts` devuelve solo el **ID token**
  (`credential.user.getIdToken()`); el `OAuthCredential.accessToken` se descarta y no hay
  `addScope`. Se usa una **cuenta de plataforma** con `refresh_token` en variables.
- **Cuándo:** al pasar a `Confirmed` en los **dos** caminos (`CreateAsync` con saldo y
  `DecideAsync` approve). Al cancelar/rechazar se borra el evento (`sendUpdates=all`).
- **Best-effort:** `ReservationMeetCoordinator.TryEnsureAsync` nunca lanza; si Google falla
  persiste `meet_sync_error` y el pago queda confirmado. `POST /api/reservations/{id}/meet`
  (Admin o tutor dueño, idempotente) reintenta.
- **Opcional:** sin las 3 variables arranca `DisabledMeetingScheduler` (503
  `MEET_NOT_CONFIGURED`); con configuración **parcial** el arranque falla.
- **Contrato:** `ReservationDto.MeetLink` (14º param posicional) + `MeetSyncError` (init).
- **UI:** `components/sessions/join-session.tsx` en `/estudiante/reservas`, `/tutor/sesiones`
  («Generar enlace») y checkout confirmado. Ventana 15 min antes / 30 después.
- Tests **284/284** (18 nuevos), build 0 warnings, lint 0 errores, `tsc` limpio, build 22 rutas.

### Gotchas de esta tarea
- `events.insert` con `conferenceDataVersion=1` devuelve la conferencia **pendiente**: hay que
  releer el evento y buscar `conferenceData.entryPoints[entryPointType="video"]`.
- Un record posicional `GoogleCalendarSettings(ClientId, …)` **choca** con constantes del mismo
  nombre → las claves se llaman `…Key`, no `…Variable`.
- El scaffolder de EF vuelve a inyectar 24 `UpdateData` de `tutors.subjects` (drift, ADR-012).
- Los 12 tutores del seed **no tienen `UserId`** → no reciben invitación por correo.
- App OAuth en «Testing» ⇒ el refresh token **caduca a los 7 días**.

### Pendiente / siguiente
- **Fase 0 manual:** spike real de `conferenceData` → Meet con la cuenta organizadora.
- Definir `GoogleCalendar__*` en Vercel y publicar el consent screen (`deploy.md`).
- El approve del Admin llama a Google **inline** (~0.5-1.5 s): no hay worker.

## Sprint anterior (3) — Contenido de la landing configurable (0.20.0)

Fila única `landing_settings` (`…0002`, `content text`) + `LandingContentDto`/`Sections[]` +
`LandingContentValidator` (10 claves, hero no ocultable, listas cerradas). `GET /api/landing`
(anónimo con defaults) y `PUT /api/admin/landing`; editor `/admin/landing`; portada con ISR 60 s;
iconos/tonos guardados como **claves** y traducidos a clases Tailwind literales (JIT).
Seed: `landing-defaults.json` → `export-landing-defaults.mjs` → `LandingContentDefaults.SeedJson`.
Tests **267/267**. Gotcha: el scaffolder de EF añade `UpdateData` no-ops de `tutors.subjects`;
`has-pending-model-changes` avisa desde antes (deuda: regenerar snapshot).

## Sprints anteriores (resumen)

| Fecha | Tema | Versión | ADR |
|-------|------|---------|-----|
| 2026-12-03 | Header con identidad visible + rejilla de sesiones | 0.22.0 | ADR-018 |
| 2026-12-02 | Canal de sesión con Google Meet | 0.21.0 | ADR-017 |
| 2026-12-02 | Contenido de la landing configurable | 0.20.0 | ADR-016 |
| 2026-12-01 | Reseñas post-sesión (modal, rating derivado, «Mariana C.») | 0.19.0 | ADR-015 |
| 2026-12-01 | Mono-moneda ₡ CRC + SINPE Móvil como único método | 0.18.0 | ADR-014 |
| 2026-12-01 | Login con Google (Firebase) como único proveedor | 0.17.0 | ADR-013 |
| 2026-12-01 | Colegio y universidad (`Institution`, sin migración) | 0.16.0 | ADR-012 |
| 2026-12-01 | Marca visible TutHoras (sin tocar namespaces ni `AUTH_STORAGE_KEY`) | 0.15.0 | ADR-011 |

## Entradas anteriores (resumen)

| Fecha | Ámbito | Resumen |
|-------|--------|---------|
| 2026-12-03 | Infra | CORS multi-origen (0.22.1): `api/vercel.json` con una regla `has`→`origin` por dominio, `CorsSettings` valida al arrancar, sin `Allow-Credentials`. GOTCHA-017 ampliado |
| 2026-12-01 | Backend | JWT sin audiencia (0.14.2): `JwtSettings` con `IsNullOrWhiteSpace` y validación de `Jwt:Key` al arrancar. ERR-BE-011 / GOTCHA-018 |
| 2026-12-01 | Infra | CORS del API en Vercel (0.14.1): el preflight lo responde el edge desde `vercel.json` |
| 2026-12-01 | Backend | Cambio de rol desde el panel (0.14.0): no quitar Admin al último admin (422). Rol va en el JWT → re-login |
| 2026-11-01 | Infra | Variables del proveedor (0.13.1): `DatabaseConnectionString` y `VercelBlobConfiguration`; ERR-BE-007/008, ERR-FE-005 |
| 2026-10-30 | Infra | API en Vercel Container + Vercel Blob (0.13.0, ADR-009): `PORT=8080`, REST v13, subida directa (4.5 MB) |
| 2026-10-16 | Full-stack | Panel estudiante + login en reserva + admin de estudiantes (0.12.0). Tests 149/149 |
| 2026-10-12 | Backend + UI | Reglas de reserva del Admin (0.11.0): `booking_rules` + `/admin/configuracion` |
| 2026-10-11 | Full-stack | Foto de perfil (0.10.0): `tutors.photo_path`, `POST me/photo` |
| 2026-09-27 → 2026-10-01 | Full-stack | Cierre de reservas (0.6.0), slots/SINPE (0.5.0), panel admin (0.4.2), onboarding tutor (0.4.0), auth TDD (0.3.0), backend .NET (ADR-003) |
