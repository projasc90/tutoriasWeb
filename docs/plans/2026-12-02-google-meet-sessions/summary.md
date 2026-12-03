# Summary — Enlace de Google Meet por reserva (canal de sesión)

**Fecha:** 2026-12-02 · **Versión:** 0.21.0 · **ADR:** ADR-017

## Qué se resolvió

El producto prometía sesiones «en línea vía Google Meet + pizarra» desde el primer checkout
(`booking-details.tsx:61`: «el enlace privado se sincroniza tras confirmar el pago») y no existía
**ningún** canal para entrar a la sesión reservada — el P1 más crítico del análisis de gaps. Ahora
cada reserva confirmada obtiene su reunión de Meet, visible para el estudiante y el tutor, con
ventana de entrada y borrado al cancelar.

## Cómo funciona

1. **Al confirmar el pago** — los dos caminos que llevan a `Confirmed` (débito del monedero en
   `CreateAsync` y aprobación del Admin en `DecideAsync`) invocan `ReservationMeetCoordinator`.
   No al reservar: una reserva `PendingPayment` puede expirar o ser rechazada, y dejaría reuniones
   huérfanas.
2. **El coordinador** resuelve tutores/estudiantes, arma el `MeetingRequest` (título, descripción,
   franja UTC, zona IANA del tutor, invitados) y llama al proveedor. Persiste
   `meet_link`/`meet_event_id`/`meet_created_at`; si algo falla guarda `meet_sync_error` y **sigue**.
3. **El proveedor** (`GoogleCalendarMeetingScheduler`) no usa SDK: `POST oauth2.googleapis.com/token`
   con el refresh token (cacheado y refrescado con 2 min de margen) y `events.insert` con
   `conferenceDataVersion=1&sendUpdates=all` pidiendo `hangoutsMeet`. Google materializa la
   conferencia de forma asíncrona, así que si la respuesta trae `status = pending` se relee el
   evento hasta 4 veces para extraer `entryPoints[entryPointType=video]`.
4. **Degradación**: sin credenciales el API arranca con `DisabledMeetingScheduler`; el endpoint
   `POST /api/reservations/{id}/meet` responde 503 `MEET_NOT_CONFIGURED` y el panel no permite el
   reintento. Con credenciales pero un fallo de Google, el approve sigue siendo 204 y el tutor ve
   «Generar enlace» con el diagnóstico.
5. **Cancelar o rechazar** borra el evento (best-effort) y limpia las columnas.

## Superficies de UI

| Superficie | Qué ve |
|-----------|--------|
| `/estudiante/reservas` | Botón «Unirse a la sesión» cuando la ventana está abierta; «Aún no abre»/«Finalizada» fuera de ella |
| `/tutor/sesiones` | Lo mismo + «Generar enlace» si la sincronización falló, con `meetSyncError` como pista |
| `/checkout/{id}` (Confirmado) | El bloque de sala en la confirmación, sin esperar a ir a «Mis reservas» |

Ventana: **15 min antes** del inicio hasta **30 min después** del fin (`web/lib/sessions.ts`,
solo UX — el enlace es válido fuera de ella y quien reservó ya lo conoce).

## Archivos

**Backend**
- `Domain/Entities/Reservation.cs` — 4 columnas nullable del canal.
- `Infrastructure/Persistence/AuraLearnDbContext.cs` — mapeo `meet_*`.
- `Infrastructure/Migrations/20261203031631_AddReservationMeetLink.cs` — solo columnas + rollback.
- `Application/Interfaces/IMeetingScheduler.cs` — puerto + records.
- `Infrastructure/Configuration/GoogleCalendarSettings.cs` — resolver opcional fail-fast.
- `Infrastructure/Integrations/GoogleCalendarMeetingScheduler.cs` — REST + `DisabledMeetingScheduler`.
- `Application/Services/ReservationMeetCoordinator.cs` — orquestación idempotente y sin excepciones.
- `Application/Services/ReservationService.cs` — 7ª dependencia, hooks en confirm/cancel, `EnsureMeetLinkAsync`.
- `Application/Dto/ReservationDto.cs` — `MeetLink` + `MeetSyncError` + `IsUnavailable`.
- `Api/Controllers/ReservationsController.cs` — `POST /{id}/meet`.
- `Api/Program.cs` — DI y log de arranque.

**Frontend**
- `web/lib/api.ts` — contrato y `retryMeetLink()`.
- `web/lib/sessions.ts` — ventana de entrada.
- `web/components/sessions/join-session.tsx` — bloque reutilizable.
- `web/app/estudiante/reservas/page.tsx`, `web/app/tutor/sesiones/page.tsx`,
  `web/components/checkout/terminal-views.tsx` — integración.

**Tests** — `GoogleCalendarSettingsTests` (6), `ReservationMeetCoordinatorTests` (7),
`GoogleCalendarPayloadTests` (3), `TestMeetCoordinator` (helper). **284/284**.

## Deudas declaradas

1. **Fase 0 sin ejecutar**: el `conferenceData` → Meet con cuenta Gmail solo está validado con la
   documentación, no con un spike real. Si falla, el fallback (Meet REST `spaces.create` o Zoom) no
   toca nada fuera de `GoogleCalendarMeetingScheduler` gracias al puerto.
2. **Refresh token a 7 días** si la app OAuth sigue en «Testing» (ver `deploy.md` §4).
3. **Llamada inline** (~0.5-1.5 s) en el approve del Admin: el repo no tiene worker y se prefirió no
   introducirlo en este cambio. Con timeout de 8 s y fallo best-effort.
4. **Eventos de sesiones completadas no se borran** (historial del organizador, decisión deliberada).
5. **Tutores del seed sin `UserId`** → no reciben invitación por correo hasta registrarse.
6. `MeetSyncError` se expone en el DTO a estudiante y tutor; solo es texto de diagnóstico del
   proveedor (sin secretos), pero conviene revisar si se prefiere restringirlo a Admin.
