# Plan — Enlace de Google Meet por reserva (canal de sesión)

**Versión:** 0.21.0 · **ADR:** ADR-017 · **Fecha:** 2026-12-02

## Fase 0 — De-risk (pendiente manual, bloquea producción)

Spike real con la cuenta dedicada: consentimiento OAuth (`calendar.events`, `access_type=offline`,
`prompt=consent`), canje del refresh token y `events.insert` con
`conferenceData.createRequest.conferenceSolutionKey.type = hangoutsMeet` verificando que llegue
`entryPoints[].entryPointType == "video"`. Ver `deploy.md`.

> Si una cuenta Gmail no puede crear Meet por `conferenceData`, el fallback es
> `POST https://meet.googleapis.com/v2/spaces` (requiere Workspace) o implementar el puerto
> `IMeetingScheduler` con Zoom. **El resto del código no cambia.**

## Fase 1 — Persistencia

| # | Cambio | Archivos |
|---|--------|----------|
| 1.1 | `Reservation`: `MeetLink`, `MeetEventId`, `MeetCreatedAt`, `MeetSyncError` (nullable) | `Domain/Entities/Reservation.cs` |
| 1.2 | Mapeo inline → `meet_link`, `meet_event_id`, `meet_created_at`, `meet_sync_error` | `Persistence/AuraLearnDbContext.cs` |
| 1.3 | Migración `AddReservationMeetLink` (solo columnas + `// ROLLBACK MANUAL`) | `Migrations/20261203031631_*` |

Se descartaron las 24 `UpdateData` sobre `tutors.subjects` que propuso el scaffolding (drift
conocido, ADR-012).

## Fase 2 — Proveedor

| # | Cambio | Archivos |
|---|--------|----------|
| 2.1 | Puerto `IMeetingScheduler` + `MeetingRequest/Attendee/CreationResult/DeletionResult` | `Application/Interfaces/IMeetingScheduler.cs` |
| 2.2 | `GoogleCalendarSettings.Resolve` (null = apagado, parcial = lanza) | `Infrastructure/Configuration/GoogleCalendarSettings.cs` |
| 2.3 | Implementación REST: refresh token cacheado, insert `conferenceDataVersion=1&sendUpdates=all`, polling del `entryPoint`, delete | `Infrastructure/Integrations/GoogleCalendarMeetingScheduler.cs` |
| 2.4 | `DisabledMeetingScheduler` para arrancar sin credenciales | ídem |

## Fase 3 — Orquestación

| # | Cambio | Archivos |
|---|--------|----------|
| 3.1 | `ReservationMeetCoordinator` (`TryEnsureAsync`, `TryDeleteAsync`, `IsConfigured`) | `Application/Services/ReservationMeetCoordinator.cs` |
| 3.2 | 7ª dependencia + llamadas en confirmación (×2) y cancelación/rechazo | `Application/Services/ReservationService.cs` |
| 3.3 | `ReservationDto.MeetLink` + `MeetSyncError`; `ReservationResult.IsUnavailable` | `Dto/ReservationDto.cs`, `ToDto` |
| 3.4 | `EnsureMeetLinkAsync` + `POST /api/reservations/{id}/meet` | `ReservationService`, `Api/Controllers/ReservationsController.cs` |
| 3.5 | DI + log `[auralearn] Google Meet habilitado/deshabilitado` | `Api/Program.cs` |

## Fase 4 — Frontend

| # | Cambio | Archivos |
|---|--------|----------|
| 4.1 | `Reservation.meetLink`/`meetSyncError` + `retryMeetLink()` | `web/lib/api.ts` |
| 4.2 | Ventana de entrada (15 min antes / 30 después) | `web/lib/sessions.ts` |
| 4.3 | Componente con estados (abierta, aún no abre, finalizada, generar) | `web/components/sessions/join-session.tsx` |
| 4.4 | Integración en 3 superficies | `estudiante/reservas`, `tutor/sesiones`, `checkout/terminal-views` |

## Fase 5 — Tests y cierre

- `GoogleCalendarSettingsTests` (opcional / parcial / defaults / variables vacías).
- `ReservationMeetCoordinatorTests` (no-Confirmed, idempotencia, éxito con invitaciones, fallo
  sin excepción, apagado sin escritura, borrado).
- `GoogleCalendarPayloadTests` (body del insert con `hangoutsMeet`, extracción del entryPoint).
- Ajuste de los 3 `new ReservationService(` existentes vía `TestMeetCoordinator`.
- Bump `0.21.0`, ADR-017, `.ai/*`.

## Fuera de alcance (declarado)

OAuth por tutor (queda el placeholder «Próximamente» de `/tutor/disponibilidad`), Zoom/SIP,
grabación, pizarra realtime, recordatorios programados y borrado automático de eventos de sesiones
que nunca se completan.
