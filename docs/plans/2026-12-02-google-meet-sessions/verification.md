# Verificación — Enlace de Google Meet por reserva

**Fecha:** 2026-12-02 · **Versión:** 0.21.0

## Testing gate ejecutado

| Gate | Comando | Resultado |
|------|---------|-----------|
| Backend build | `cd api && dotnet build` | ✅ Compilación correcta, 0 warnings |
| Backend tests | `cd api && dotnet test` | ✅ **284/284** (266 previos + 18 nuevos) |
| Frontend lint | `cd web && npm run lint` | ✅ 0 errores, 9 warnings preexistentes |
| Frontend tipos | `cd web && npx tsc --noEmit` | ✅ limpio |
| Build frontend | `cd web && npm run build` | ⏳ no ejecutado (ver nota) |

> Nota: `npm run build` no se ejecuta porque el cambio no añade rutas ni toca configuración de
> bundling/SSR — solo componentes cliente y un módulo de utilidades.

## Tests nuevos

### `GoogleCalendarSettingsTests` (6)
- Sin variables → `Resolve` devuelve `null` (integración apagada).
- Falta cualquiera de las 3 credenciales → `InvalidOperationException` con mensaje accionable.
- Completa → defaults `primary` / `America/Costa_Rica`.
- Calendario y zona explícitos se respetan.
- Variables definidas pero **vacías** cuentan como ausentes (GOTCHA-018 de JWT).

### `ReservationMeetCoordinatorTests` (7)
- Reserva `PendingPayment` → no llama al proveedor ni escribe.
- Ya hay `meetLink` → no llama al proveedor (idempotencia).
- Éxito → persiste `MeetLink`/`MeetEventId`/`MeetCreatedAt` y **captura `MeetingRequest`** para
  comprobar invitaciones (`estudiante@…`, `tutor@…`) y `TimeZoneId`.
- Fallo del proveedor → `MeetSyncError` persistido, `MeetLink` nulo y **estado `Confirmed` intacto**.
- Proveedor apagado → ninguna escritura en la reserva (`IsConfigured = false`).
- Delete con evento → limpia las 4 columnas.
- Delete sin evento remoto → no llama a Google ni a la BD.

### `GoogleCalendarPayloadTests` (3)
- Body del insert: `createRequest.conferenceSolutionKey.type = hangoutsMeet`, `requestId`, zona IANA
  y fechas RFC3339 UTC.
- `ExtractJoinUrl` toma el primer `entryPointType = video` (ignora `phone`/`more`).
- `ExtractJoinUrl` devuelve `null` con `status = pending` (creación asíncrona de Google).

### Regresión del ciclo de pago
`ReservationServiceTests` y `ReservationCompletionTests` siguen pasando con el coordinador apagado:
la confirmación por monedero y el approve del Admin **no** disparan escrituras extra cuando no hay
credenciales.

## Smoke manual pendiente (Fase 0 y despliegue)

No se puede ejecutar sin las credenciales reales:

1. Definir `GoogleCalendar__ClientId`, `__ClientSecret`, `__RefreshToken` en `api/.env.local`.
2. `GET /health` y comprobar el log `[auralearn] Google Meet habilitado (calendario primary, …)`.
3. Reservar con saldo del monedero → 201 con `meetLink` y evento visible en el calendario del
   organizador con invitados.
4. Aprobar un comprobante en `/admin/pagos` → 204 y `meetLink` presente en la reserva.
5. Cancelar con ≥12 h → el evento desaparece del calendario.
6. Revocar el refresh token → el approve responde 204 igual, `meetSyncError` guardado y
   `POST /api/reservations/{id}/meet` → 200 al restaurar la credencial.
7. `POST /meet` con un estudiante ajeno → 403. Sin credenciales → 503 `MEET_NOT_CONFIGURED`.

## Migración

```bash
cd api && dotnet ef database update
# rollback probado: dotnet ef database update 20261203015724_AddLandingSettings
```
