# Summary — Cancelación del tutor y acciones de la cola de pagos

**Fecha:** 2026-12-10 · **Versión:** 0.39.0 → 0.40.0 · **Riesgo:** medio (dinero)

## Qué cambió

### El tutor puede cancelar, y solo con justificación

`PATCH /api/reservations/{id}/tutor-cancel` (`{ reason }`, 10–300 caracteres) es un
contrato **nuevo**, no una relajación del `/cancel` del estudiante: aquel está acotado
por rol y por `StudentId`, y mezclar ambos habría metido dos políticas de reembolso en
el mismo método.

- Propiedad contra `Slot.Tutor.UserId` (Admin incluido si tiene perfil de tutor),
  igual que `/complete` y `/meet`.
- `PendingPayment | Confirmed` cancelables. Una `Confirmed` con `Slot.EndAt <= now`
  devuelve **422 `SESSION_ALREADY_ENDED`**: esa sesión se completa, no se cancela —
  cancelarla sería no pagarle al tutor una sesión ya dada.
- En un bloque se cancelan todas sus sesiones en una transacción (`MutateGroupAsync`),
  salvo las ya vencidas, que quedan para completar. ADR-021: el bloque es una compra.

### Dinero

Si la reserva estaba `Confirmed`, el estudiante recibe el **monto íntegro** en su
monedero **sin** aplicar `cancellationNoticeHours`: la causa es del tutor, no suya.
`PendingPayment` no acredita (nunca salió dinero). Se añadió
`WalletEntryReason.TutorCancellationRefund = 5` para que la auditoría del monedero no
confunda este reembolso con el `CancellationCredit` del estudiante.

### Base de datos

`reservations.cancellation_reason` (varchar 500, nullable) + migración
`20261210200246_AddReservationCancellationReason`, con `Down()` y bloque
`// ROLLBACK MANUAL`. Nullable y no un enum de autor: **la presencia del texto ya dice
quién canceló** (el estudiante no necesita motivo) y la columna no requiere un
`UPDATE` de datos existentes.

### UI

- `/tutor/sesiones`: el botón «Completar sesión» era `mt-auto self-start` suelto, sin
  fila ni separación — de ahí el «pegado» a la card de la sala. Ahora es una **fila de
  acciones** `mt-auto flex flex-wrap items-center gap-2 pt-4`, el mismo ritmo que
  `/estudiante/reservas`, con «Completar sesión» + «Cancelar sesión».
- Modal de cancelación (overlay inline del repo, sin librerías nuevas) con el aviso de
  reembolso, `textarea` obligatorio, contador y acciones deshabilitadas hasta que el
  motivo llega al mínimo.
- `/estudiante/reservas`: «Cancelada por el tutor: {motivo}» en el bloque de cerradas.
- `/admin/pagos`: fila `items-center` con **Aprobar → Rechazar → comprobante**, y el
  comprobante ya no es un botón con texto sino un **badge circular gris** de solo
  icono (`aria-label` + `title`), empujado a la derecha con `ml-auto`.

## Qué NO cambió

- `PATCH /api/reservations/{id}/cancel` (estudiante) queda intacto, con su ventana de
  anticipación.
- No hay reprogramación desde el panel del tutor: sigue siendo cancelar + elegir
  horario.
- No se notifica por email al estudiante cuando el tutor cancela (deuda explícita).
- No se puede cancelar **una** sola sesión de un bloque (deuda preexistente de
  ADR-021).

## Deuda y próximos pasos

0. **Atomicidad estado + reembolso.** Hoy la transición a `Cancelled` y el
   `wallet.AddAsync` van en dos escrituras, igual que el `CancelAsync` del estudiante
   (precedente del repo). Si el proceso muere entre ambas, la sesión queda cancelada
   **sin** el crédito. El patrón correcto ya existe para el tutor
   (`CompleteWithPayoutAsync`): replicarlo en un `CancelWithRefundAsync` del
   repositorio, con la fila bloqueada y el asiento en la misma transacción.
1. **Email al estudiante** cuando el tutor cancela: hoy solo lo ve al entrar al panel.
2. Extraer un `CancelSessionDialog` compartido tutor/estudiante (hoy son dos modales
   con copy distinto en cada página).
3. Resolver el **drift de los tutores semilla** (`approach_items`/`subjects`, ADR-012):
   mientras siga, cada `migrations add` volverá a proponer 12 `UpdateData` y
   `has-pending-model-changes` seguirá mintiendo.
4. El archivo `.ai/version-changes.md` supera su presupuesto de líneas: mover lo
   anterior a v0.36.x a `.ai/archive/`.

## Evidencia

`docs/plans/2026-12-10-tutor-cancel-payment-actions/verification.md`
(`dotnet build` 0/0 · `dotnet test` **518/518** · `tsc` limpio · lint 0 errores ·
`next build` OK).
