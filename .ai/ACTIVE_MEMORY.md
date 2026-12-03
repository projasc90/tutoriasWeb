---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle completo; las anteriores resumen en tabla compacta.

## Sprint actual — Canal de sesión con Google Meet (0.21.0)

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

## Sprint anterior — Contenido de la landing configurable (0.20.0)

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
| 2026-12-01 | Reseñas post-sesión (modal, rating derivado, «Mariana C.») | 0.19.0 | ADR-015 |
| 2026-12-01 | Mono-moneda ₡ CRC + SINPE Móvil como único método | 0.18.0 | ADR-014 |
| 2026-12-01 | Login con Google (Firebase) como único proveedor | 0.17.0 | ADR-013 |
| 2026-12-01 | Colegio y universidad (`Institution`, sin migración) | 0.16.0 | ADR-012 |
| 2026-12-01 | Marca visible TutHoras (sin tocar namespaces ni `AUTH_STORAGE_KEY`) | 0.15.0 | ADR-011 |

## Entradas anteriores (resumen)

| Fecha | Ámbito | Resumen |
|-------|--------|---------|
| 2026-12-01 | Backend | JWT sin audiencia (0.14.2): `JwtSettings` con `IsNullOrWhiteSpace` y validación de `Jwt:Key` al arrancar. ERR-BE-011 / GOTCHA-018 |
| 2026-12-01 | Infra | CORS del API en Vercel (0.14.1): el preflight lo responde el edge desde `vercel.json` |
| 2026-12-01 | Backend | Cambio de rol desde el panel (0.14.0): no quitar Admin al último admin (422). Rol va en el JWT → re-login |
| 2026-11-01 | Infra | Variables del proveedor (0.13.1): `DatabaseConnectionString` y `VercelBlobConfiguration`; ERR-BE-007/008, ERR-FE-005 |
| 2026-10-30 | Infra | API en Vercel Container + Vercel Blob (0.13.0, ADR-009): `PORT=8080`, REST v13, subida directa (4.5 MB) |
| 2026-10-16 | Full-stack | Panel estudiante + login en reserva + admin de estudiantes (0.12.0). Tests 149/149 |
| 2026-10-12 | Backend + UI | Reglas de reserva del Admin (0.11.0): `booking_rules` + `/admin/configuracion` |
| 2026-10-11 | Full-stack | Foto de perfil (0.10.0): `tutors.photo_path`, `POST me/photo` |
| 2026-09-27 → 2026-10-01 | Full-stack | Cierre de reservas (0.6.0), slots/SINPE (0.5.0), panel admin (0.4.2), onboarding tutor (0.4.0), auth TDD (0.3.0), backend .NET (ADR-003) |
