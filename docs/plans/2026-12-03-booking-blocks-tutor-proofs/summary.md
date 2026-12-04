---
plan: 2026-12-03-booking-blocks-tutor-proofs
status: completed
version: 0.24.0
---

# Summary — Comprobantes al tutor, cards rellenas y bloques de sesiones continuas

## Qué se entregó

### 1. El tutor ve sus comprobantes de liquidación

`GET /api/tutors/me/payouts/{id}/comprobante` (`Tutor,Admin`) + sección
**«Liquidaciones recibidas»** en `/tutor/sesiones` con monto, número de comprobante
y botón de descarga. Antes los datos llegaban al cliente (`earnings.payouts`) y
**nunca se pintaban**.

**Hallazgo de seguridad:** `TutorPayoutService.GetComprobanteAsync` no comprobaba
propiedad — solo lo salvaba que el controller fuera `Admin`. Se añadió
`GetComprobanteForUserAsync(batchId, tutorUserId)` que exige
`batch.TutorUserId == tutorUserId` y responde **404** (no 403) para no revelar si
un id ajeno existe. El método del Admin se dejó intacto.

### 2. Cards de ganancias rellenas

`EarningsCard` pasa de tarjeta blanca a rellena con letras blancas, un color por métrica:

| Métrica | Clases | Token |
|---|---|---|
| Pendiente de girar | `bg-primary text-on-primary` | `#3525cd` |
| Ya girado | `bg-success text-on-success` | `#146c2e` (nuevo) |
| Saldo del monedero | `bg-inverse-surface text-inverse-on-surface` | `#213145` |

El tema MD3 de base-nova **no tenía verde**; se añadió `--success` / `--on-success`
en `globals.css` (contraste 5.1:1, AA) en lugar de reutilizar `tertiary`, que aquí
es marrón.

### 3. Slots ocupados fuera del selector

**Defecto de fondo:** toda la cadena de lectura (`SlotsController` →
`SlotAvailabilityService` → `GetByTutorsInRangeAsync`) **nunca cruzaba con
`reservations`**. El estudiante podía elegir una hora ya reservada y solo lo
descubría con un **409 al enviar**. El contador «N libres» mentía.

- `ISlotRepository.GetUnavailableSlotIdsAsync` — slots con reserva `PendingPayment`
  o `Confirmed` (la misma condición del índice parcial).
- `SlotAvailabilityService.GetBookableAsync` — ensure-ahead + descarte.
- **Bonus:** `GetNextAvailableStartAsync` (que alimenta `NextSlotAt` del catálogo)
  tenía el mismo defecto y anunciaba horas ya tomadas. Corregido.
- Los estados terminales (`Expired`, `Cancelled`, `Rejected`, `Completed`) **no**
  bloquean: esas horas vuelven a ofrecerse.

### 4. Pack de 4 sesiones eliminado + bloques continuos

El «Pack 4 Sesiones» era una card **muerta** (`cursor-not-allowed`, sin `onClick`) y
**cero** rastro en el backend. Se eliminó y en su lugar el estudiante puede marcar
varias horas **consecutivas** pagadas con **un solo comprobante**.

**El obstáculo real:** `reservations.confirmation_number` tenía índice **único
global**, así que N reservas no podían compartir un comprobante SINPE. Se introdujo
el **grupo de reserva**:

- `reservations.booking_group_id` (uuid nullable) — null en reserva suelta.
- `ux_reservations_confirmation_number` pasa a **parcial** (`WHERE booking_group_id IS NULL`).
- `ux_reservations_group_confirmation` — un bloque, un comprobante.

`POST /api/reservations/block` valida 1..4 slots, mismo tutor y encadenado
(`EndAt[i] == StartAt[i+1]`), y persiste todo en **una transacción**
(`TryAddRangeAsync`): si una hora fue tomada entre la validación y el guardado, el
índice parcial lo detecta y **no se crea ninguna**.

En el motor, `breaksContiguity` deshabilita la hora que dejaría un hueco; el resumen
muestra `10:00 – 13:00 · 3 sesiones` y el subtotal `priceCrc × N`.

## Decisiones

- **Pago:** un SINPE cubre el bloque entero. Con monedero, se exige que el saldo
  cubra el **total**; no hay pago parcial (evita dos comprobantes en un bloque).
- **Límite:** 4 horas, fijado en código (`BookingBlockLimits.MaxSessions`, espejo en
  el motor como `MAX_BLOCK_SESSIONS`).
- **«Ya girado» en verde:** se añadió el token `success` en lugar de usar `tertiary`
  (marrón, no comunica estado consumado).
- **Una sola hora** también va por `/block`: un único camino de creación y pago.

## Testing gate

| Comando | Resultado |
|---|---|
| `dotnet build` | 0 warnings, 0 errores |
| `dotnet test` | **353/353** (14 nuevos) |
| `npm run lint` | 0 errores (8 warnings preexistentes) |
| `npx tsc --noEmit` | limpio |
| `npm run build` | OK |
| `dotnet ef database update` | migración aplicada en `auralearn_dev` |

## Deuda y notas

- **Compensación del monedero en una carrera:** si el débito se hizo y el guardado
  atómico falla, se devuelve el importe como `CancellationCredit`. Funciona, pero
  el motivo del asiento no es exacto; un `WalletEntryReason` propio sería más limpio.
- **Cancelar una sesión de un bloque** aún no está contemplado: cancelar una suelta
  el bloque con dos comprobantes distintos. Hoy el bloque se cancela sesión a sesión.
- El admin sigue viendo una tarjeta por reserva del bloque en `/admin/pagos`; todas
  llegan con el mismo número de comprobante, y `DecideAsync` actúa sobre el grupo
  entero, así que aprobar una aprueba todas.
