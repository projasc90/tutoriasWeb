# Contexto — Cancelación del tutor y acciones de la cola de pagos

**Fecha:** 2026-12-10 · **Versión:** 0.39.0 → 0.40.0 · **Tipo:** cambio mediano (API + web, >5 archivos)

## Petición

1. `/tutor/sesiones`: el botón «Completar sesión» está pegado a la card «Sala de la sesión».
   Debe existir el mismo espacio que en `/estudiante/reservas`, y el tutor debe poder
   **cancelar la sesión con una justificación** (hoy no tiene ninguna forma de cancelar).
2. `/admin/pagos`: los botones deben quedar **alineados en una fila**, en el orden
   **Aprobar → Rechazar → comprobante**, y el de comprobante debe mostrar **solo el icono**
   dentro de un **badge circular gris**.

## Estado de partida (verificado en código)

- `web/app/tutor/sesiones/page.tsx`: la acción es un `<button className="mt-auto self-start …">`
  sin fila contenedora ni `pt-4`; `JoinSession` aporta `mt-3`. No existe cancelación del tutor.
- `web/app/estudiante/reservas/page.tsx`: patrón `mt-auto flex flex-wrap gap-2 pt-4` + modal
  inline de cancelación con la política de anticipación (sin justificación).
- `PATCH /api/reservations/{id}/cancel` está restringido con `[Authorize(Roles = "Estudiante")]`
  y `CancelAsync` valida `reservation.StudentId`; acredita el monedero solo si `Confirmed`
  y faltan ≥ `booking_rules.cancellationNoticeHours` (default 12 h).
- `Reservation` **no** tiene columna para el motivo de cancelación: `decision_reason`
  (`character varying(500)`) es el motivo del rechazo del Admin (`DecisionReason`).
- `ReservationStateMachine.CanCancel` = `PendingPayment | Confirmed`.
- `WalletEntryReason`: `CancellationCredit=1`, `WalletPayment=2`, `TutorPayout=3`, `PayoutTransfer=4`.
- `web/app/admin/pagos/page.tsx`: fila `mt-auto flex flex-wrap gap-2` con
  «Ver comprobante» (icono + texto), «Aprobar» y «Rechazar».
- Modales: el repo usa overlay inline `fixed inset-0 … role="dialog"` (no hay Dialog genérico
  en `components/ui`), así que se replica ese patrón.
- No hay runner de tests en `web/`: el gate es `lint + tsc --noEmit` (+ `build` por ser estructural).

## Decisiones (asumidas, confirmables al aprobar)

| Tema | Decisión | Razón |
|------|----------|-------|
| Contrato | Endpoint **nuevo** `PATCH /api/reservations/{id}/tutor-cancel` con body `{ reason }` | Reutilizar `/cancel` obligaría a mezclar dos políticas de reembolso y a aflojar el rol; el contrato del estudiante queda intacto |
| Justificación | Obligatoria, 10–300 caracteres, se guarda en la columna nueva `cancellation_reason` | El estudiante debe saber **por qué** le cancelaron; `decision_reason` es semántica del rechazo del Admin |
| Autorización | Solo el tutor dueño (`Slot.Tutor.UserId`), Admin incluido si tiene perfil | Mismo criterio que `PATCH /complete` y `POST /meet` |
| Estados cancelables | `Confirmed` con `endAt > now` y `PendingPayment` | Una `Confirmed` ya vencida se **completa** (no se cancela); `PendingPayment` no tiene dinero involucrado |
| Reembolso | Crédito íntegro al monedero del estudiante cuando estaba `Confirmed`, **sin** ventana de 12 h | La causa es del tutor: el estudiante no debe perder el pago. `PendingPayment` no acredita nada |
| Motivo del ledger | Nuevo `WalletEntryReason.TutorCancellationRefund = 5` | Distingue en auditoría el reembolso por cancelación del tutor del crédito por cancelación del estudiante |
| Bloques | Cancela **todo el grupo** | Un bloque se aprueba y se rechaza entero (ADR-021); dejarlo a medias contradice el comprobante único |
| Estudiante | En «Cerradas» muestra «Cancelada por el tutor: {motivo}» | Presencia de `cancellationReason` = canceló el tutor (el estudiante no escribe motivo) |
| Cola de pagos | Fila `items-center`, Aprobar → Rechazar → badge `rounded-full bg-surface-container-high` con `aria-label` | Acción primaria primero; el comprobante es consulta, no decisión |
| UI modal | Overlay inline existente, sin librerías nuevas | `frontend.instructions.md` §stack |

## Fuera de alcance

- Reprogramar desde el panel del tutor (sigue siendo cancelar + elegir horario).
- Notificación por email al estudiante cuando el tutor cancela (deuda explícita).
- Cancelar **una** sesión de un bloque (deuda ya existente de ADR-021; aquí se cancela el grupo).
- Extraer un `CancelSessionDialog` compartido tutor/estudiante (refactor posterior).

## Riesgos

- **Migración aditiva** (`cancellation_reason` nullable, varchar(500)): exige el job `migrate`
  en el despliegue; con `Down()` y bloque `// ROLLBACK MANUAL`.
- Cancelar un bloque completo es irreversible: la UI debe decir cuántas sesiones se cancelan y
  el monto total que se devuelve.
- La liquidación al tutor solo existe en `Completed`, así que cancelar `Confirmed` no toca
  el ledger del tutor (no hay payout que revertir).
