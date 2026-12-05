# Plan — Orden de sesiones, monedero del tutor y cards con borde

**Fecha:** 2026-12-04 · **Versión:** 0.26.1 → 0.27.0 · **Tipo:** cambio mediano (>5 archivos, transversal tutor + estudiante, riesgo visual bajo)

## Objetivo

1. Que las listas de sesiones se lean de arriba abajo como una agenda: primero lo que
   exige acción, luego lo próximo, después el histórico y al final lo anulado.
2. Dar al monedero del tutor una página propia con sus liquidaciones.
3. Aligerar las cards de saldo a fondo neutro con acento en el borde.

## Pasos ejecutados

### 1. Base compartida
- `web/lib/reservation-status.ts` (nuevo): `RESERVATION_STATUS_LABEL` y `RESERVATION_STATUS_TONE`,
  tipados como `Record<ReservationStatus, string>`. Se extraen de `estudiante/reservas/page.tsx`.
- `web/lib/session-order.ts` (nuevo): `groupSessions(sessions, { role, now })`.

### 2. Página del monedero
- `web/components/tutor/earnings-card.tsx` (nuevo): `EarningsCard` extraída de `sesiones/page.tsx`
  con la nueva variante **solo borde**.
- `web/app/tutor/monedero/page.tsx` (nuevo): `TutorPageHeader` + 3 cards + «Liquidaciones
  recibidas» + nota de comisión. Reutiliza `fetchTutorEarnings` y `openPayoutComprobante`.
- `web/app/tutor/sesiones/page.tsx`: se elimina el estado `earnings`/`payoutError`, la llamada a
  `fetchTutorEarnings`, las 3 cards, la sección de liquidaciones y la función local `EarningsCard`.
  `HeaderMetric` se sustituye por un `Link` a `/tutor/monedero` con el saldo.
- `web/components/tutor/profile/tutor-subnav.tsx` y `web/components/auth/user-menu.tsx`: nueva
  entrada «Monedero» → `/tutor/monedero`.

### 3. Listas ordenadas
- `web/app/tutor/sesiones/page.tsx`: `useMemo` con `groupSessions(state.data, { role: "tutor" })`;
  render por secciones con `<h2>` + contador y grid `1/md:2/xl:3` dentro de cada bloque. Badges
  con los mapas compartidos.
- `web/app/estudiante/reservas/page.tsx`: mismo patrón con `role: "student"`; se conservan
  `hoursUntil`, `cancelPolicy`, `canReview`/`canEditReview`, el modal de cancelación y el de reseña.

### 4. Cards con borde
- `EarningsCard`: `rounded-xl border border-outline-variant border-l-4 bg-surface-container-lowest p-5`
  + `border-l-primary` / `border-l-success` / `border-l-on-surface-variant`; icono en badge tonal
  (`bg-primary/10`, `bg-success/10`, `bg-surface-container-high`); valor con `font-numeric` y
  color del tono; **sin `shadow-*`**.
- `web/app/estudiante/monedero/page.tsx`: card de saldo a
  `border border-outline-variant border-l-4 border-l-primary bg-surface-container-lowest`, sin sombra.

## Criterio de agrupación (contrato de `groupSessions`)

| Clave | Qué entra | Orden |
|---|---|---|
| `pendingPayment` | `PendingPayment` con `expiresAt > now` | `expiresAt` ASC (vence antes, arriba) |
| `toClose` | solo tutor: `Confirmed` con `endAt <= now` | `endAt` DESC |
| `upcoming` | `Confirmed` con `endAt > now` | `startAt` ASC |
| `past` | `Completed` (+ estudiante: `Confirmed` vencida) | `endAt` DESC |
| `closed` | `Cancelled`/`Rejected`/`Expired` + `PendingPayment` vencida | `endAt` DESC |

Los grupos vacíos no se devuelven, así la UI solo pinta títulos con contenido.

## Decisiones de diseño

- **Orden en el cliente, no en el backend.** Evita tocar `ReservationRepository` (y sus tests) y
  deja el criterio en un único módulo tipado. El coste es que el orden usa el reloj del navegador,
  que es justo lo que el usuario percibe.
- **`PendingPayment` primero por urgencia real**: la ventana de pago es de 60 min; ordenar por
  hora de sesión escondería una reserva que caduca hoy bajo otra de dentro de un mes.
- **«Por cerrar» solo para el tutor**: esas sesiones tienen botón de acción («Completar sesión`);
  el estudiante no puede hacer nada con ellas y las ve como pasadas.
- **`PendingPayment` vencida → `closed`**: la expiración es perezosa (ADR-005), así que puede
  llegar en estado pendiente con la ventana ya cerrada.

## Fuera de alcance

- `/admin/pagos` (cola FIFO por `ComprobanteSubmittedAt`) y `/admin/liquidaciones` (tabs
  Pendientes/Historial): no son listas de sesiones del usuario.
- Endpoint de detalle de un giro: el usuario eligió solo listado + comprobante.
- Cancelar una sola sesión de un bloque (deuda de ADR-021).
- `OrderBy` del repositorio: se dejan como están para no alterar contratos ni tests.
