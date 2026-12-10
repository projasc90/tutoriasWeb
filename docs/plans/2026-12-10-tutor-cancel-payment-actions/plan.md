# Plan — Cancelación del tutor y acciones de la cola de pagos

**Fecha:** 2026-12-10 · **Versión:** 0.39.0 → 0.40.0 · **Riesgo:** medio (dinero: reembolso al monedero) · **TDD:** obligatorio en `api/`

Contexto y decisiones: `context.md` (misma carpeta).

## Objetivo

1. El tutor puede **cancelar una sesión con justificación** desde `/tutor/sesiones`, con la misma
   fila de acciones y espaciado que el estudiante, y el estudiante ve el motivo.
2. `/admin/pagos` ordena **Aprobar → Rechazar → comprobante**, con el comprobante como badge
   circular gris de solo icono, todo alineado.

## Tareas (orden de ejecución)

### 1. Dominio + esquema (test-first)
- `api/AuraLearn.Domain/Entities/Reservation.cs`: `CancellationReason` (`string?`) con doc
  «Solo se rellena cuando cancela el tutor (exige justificación); null = canceló el estudiante».
- `api/AuraLearn.Domain/Enums/WalletEntryReason.cs`: `TutorCancellationRefund = 5`.
- `api/AuraLearn.Domain/Entities/ReservationStateMachine.cs`: `CanCancelByTutor(current)` →
  `PendingPayment | Confirmed` (alias documentado de `CanCancel`, para no duplicar la regla).
- `api/AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs`: mapear
  `cancellation_reason` `HasMaxLength(500)`.
- Migración `AddReservationCancellationReason` en `api/AuraLearn.Infrastructure/Migrations/`
  (+ `.Designer.cs` y snapshot) con `Down()` y bloque `// ROLLBACK MANUAL` (`ALTER TABLE …
  DROP COLUMN`).

### 2. Contrato
- `api/AuraLearn.Application/Dto/ReservationDto.cs`:
  - `public string? CancellationReason { get; init; }` en el DTO (propiedad `init`, no parámetro
    posicional nuevo salvo el mínimo necesario).
  - `public sealed class CancelReservationByTutorRequest { public string? Reason { get; init; } }`
    con `MinReasonLength = 10` / `MaxReasonLength = 300` (GOTCHA-078: no record posicional).

### 3. Servicio (tests primero)
- `ReservationService.CancelByTutorAsync(reservationId, tutorUserId, request, ct)`:
  1. `GetByIdAsync` → `NotFound`.
  2. `slots.GetByIdAsync` → `slot.Tutor.UserId != tutorUserId` → `Forbidden` (404 si el slot no existe).
  3. `CancellationReason` vacío o fuera de 10..300 → `Invalid`.
  4. `!CanCancelByTutor(status)` → `Conflict`; `Confirmed` con `EndAt <= now` → `Invalid`
     (esa sesión se **completa**).
  5. Grupo (`BookingGroupId`): `MutateGroupAsync` cancela todas las sesiones cancelables y
     escribe el motivo; si devuelve lista vacía → `Conflict`.
  6. Reembolso: si estaba `Confirmed`, `wallet.AddAsync` por sesión cancelada con
     `TutorCancellationRefund` al `StudentId`. `PendingPayment` no acredita.
  7. `meetCoordinator.TryDeleteAsync` por cada sesión cancelada (best-effort).
  8. Devuelve el DTO de la reserva pedida.
- `ToDto`: rellenar `CancellationReason`.

### 4. Endpoint
- `api/AuraLearn.Api/Controllers/ReservationsController.cs`:
  `PATCH {id:guid}/tutor-cancel`, rol `Tutor` **o** `Admin` (el servicio valida propiedad),
  body `CancelReservationByTutorRequest`; mapea `NotFound` → 404, `Forbidden` → 403,
  `Conflict` → 409 `{ error = "CANNOT_CANCEL_IN_TERMINAL_STATE" }`,
  `Invalid` → 422 `{ error = "CANCEL_REASON_INVALID" | "SESSION_ALREADY_ENDED" }`.
- `api/AuraLearn.Api/AuraLearn.Api.http`: ejemplo del nuevo endpoint.

### 5. Cliente web
- `web/lib/api.ts`: `Reservation.cancellationReason?: string | null` y
  `cancelReservationByTutor(token, reservationId, reason)` con los mismos códigos que
  `cancelReservation` (409 mensaje propio, 422 motivo inválido, 403 sin permisos).
- `web/hooks/use-reservation.ts`: `cancelByTutor` junto a `cancel`.

### 6. `/tutor/sesiones`
- Fila de acciones única: `mt-auto flex flex-wrap items-center gap-2 pt-4` con
  «Completar sesión» (`canComplete`) y «Cancelar sesión» (nueva, tono `error` con borde,
  mismo estilo que el estudiante). El espaciado deja de depender de `mt-auto`.
- Modal de cancelación (overlay inline, patrón de `/estudiante/reservas`): título
  «Cancelar sesión», fecha/alumno, aviso «el estudiante recibe el monto íntegro en su
  monedero», y si es bloque «se cancelan N sesiones (total ₡X)», `textarea` obligatorio
  (10–300) con contador, `Volver` / `Confirmar cancelación`, estado de envío y error inline.
- En estado `Cancelled`, mostrar la justificación («Cancelada por el tutor: …»).

### 7. `/estudiante/reservas`
- En «Cerradas», bajo la card: «Cancelada por el tutor: {motivo}» cuando
  `status === "Cancelled" && cancellationReason`.

### 8. `/admin/pagos`
- Fila `mt-auto flex items-center gap-2`: `Aprobar` (primario), `Rechazar` (borde `error`),
  y badge `h-9 w-9 rounded-full bg-surface-container-high text-on-surface-variant
  hover:bg-surface-container-highest` con `MaterialIcon name="attachment"`, `aria-label`
  «Ver comprobante» y `title`, sin texto.
- El modal de rechazo no cambia.

## Archivos esperados

| Archivo | Cambio |
|---------|--------|
| `api/AuraLearn.Domain/Entities/Reservation.cs` | propiedad nueva |
| `api/AuraLearn.Domain/Enums/WalletEntryReason.cs` | valor 5 |
| `api/AuraLearn.Domain/Entities/ReservationStateMachine.cs` | `CanCancelByTutor` |
| `api/AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` | columna |
| `api/AuraLearn.Infrastructure/Migrations/*_AddReservationCancellationReason*` | migración + snapshot |
| `api/AuraLearn.Application/Dto/ReservationDto.cs` | `CancellationReason` + request sealed |
| `api/AuraLearn.Application/Services/ReservationService.cs` | `CancelByTutorAsync` + `ToDto` |
| `api/AuraLearn.Api/Controllers/ReservationsController.cs` | `PATCH tutor-cancel` |
| `api/AuraLearn.Api/AuraLearn.Api.http` | ejemplo |
| `api/tests/AuraLearn.Tests/ReservationServiceTests.cs` | 6 casos nuevos |
| `web/lib/api.ts`, `web/hooks/use-reservation.ts` | tipo + cliente |
| `web/app/tutor/sesiones/page.tsx` | fila de acciones + modal |
| `web/app/estudiante/reservas/page.tsx` | motivo del tutor |
| `web/app/admin/pagos/page.tsx` | orden + badge |

## Tests nuevos (`ReservationServiceTests`)

1. `CancelByTutor_reserva_inexistente_NotFound`.
2. `CancelByTutor_otro_tutor_Forbidden` (y Admin sin perfil también).
3. `CancelByTutor_motivo_corto_Invalid`.
4. `CancelByTutor_estado_terminal_Conflict`.
5. `CancelByTutor_confirmada_acredita_el_precio_al_estudiante`
   (`WalletEntryReason.TutorCancellationRefund`, borra evento de Meet).
6. `CancelByTutor_pendiente_de_pago_no_acredita`.
7. `CancelByTutor_vence_el_slot` implícito: la reserva queda `Cancelled` (slot libre por
   `SlotBlockingStates`), verificado por estado persistido.

## Criterios de aceptación

- [x] El tutor ve «Cancelar sesión» en la **misma fila** que «Completar sesión», separado de la
      card de la sala (mismo ritmo visual que `/estudiante/reservas`).
- [x] Cancelar exige motivo ≥10 caracteres; sin motivo el botón queda deshabilitado.
- [x] El estudiante ve el motivo en «Cerradas» y el monto en su monedero.
- [x] Un `Confirmed` vencido **no** se puede cancelar (409/422 accionable).
- [x] `/admin/pagos`: `Aprobar` → `Rechazar` → badge de comprobante, alineados y sin texto.
- [x] `cd api && dotnet build && dotnet test` verde (511 → **518**).
- [x] `cd web && npm run lint && npx tsc --noEmit && npm run build` verde.
- [x] `web/package.json` 0.39.0 → 0.40.0 + entrada en `.ai/version-changes.md`.
- [ ] Verificación en entorno real (cancelar `Confirmed` futura y una del bloque; revisar
      `/admin/pagos` en móvil) — ver `verification.md`.
