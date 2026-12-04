---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla compacta.

## Sprint actual — Bloques de sesiones continuas + comprobantes del tutor (0.24.0)

**Periodo:** 2026-12-03 · **frontend 0.24.0** · **ADR-021** · `docs/plans/2026-12-03-booking-blocks-tutor-proofs/`

### Hecho
- **Tutor ve sus comprobantes:** `GET /api/tutors/me/payouts/{id}/comprobante` con
  verificación de propiedad (`GetComprobanteForUserAsync`). Sección «Liquidaciones
  recibidas» en `/tutor/sesiones` — los datos llegaban al cliente y nunca se pintaban.
- **Cards rellenas:** Pendiente `bg-primary`, Girado `bg-success`, Saldo
  `bg-inverse-surface`. Nuevo token **`--success #146c2e`** (el tema MD3 no tenía verde).
- **Slots libres reales:** la lectura nunca cruzaba con `reservations`; ahora
  `GetUnavailableSlotIdsAsync` + `GetBookableAsync` descartan `PendingPayment`/`Confirmed`.
  También se corrigió `GetNextAvailableStartAsync` (anunciaba horas tomadas en el catálogo).
- **Pack 4 Sesiones eliminado** (era una card muerta sin backend).
- **Bloques continuos:** 1-4 horas consecutivas del mismo tutor con **un solo comprobante**.
  `reservations.booking_group_id`; único de `confirmation_number` **parcial por grupo**.
  `POST /api/reservations/block`, persistencia atómica y `DecideAsync` sobre el grupo.

### Decidido
- Un comprobante cubre el bloque entero; el monedero solo paga si cubre el **total**.
- Máximo 4 horas, en código (`BookingBlockLimits` / `MAX_BLOCK_SESSIONS`).
- Una sola hora también pasa por `/block`: un único camino de creación.

### Pendiente
- Cancelar una sola sesión de un bloque no está contemplado.
- La compensación de una carrera usa `CancellationCredit` como motivo prestado.

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.23.0 | Panel Admin: cuentas desactivables, comisión y liquidación al tutor | ADR-019/020 · `2026-12-03-admin-panel-payouts/` |
| 0.22.1 | CORS multi-origen (`www` es origen distinto; preflight en el edge) | ADR-009 · `2026-12-03-cors-multiorigen/` |
| 0.22.0 | Foto de Google en `users.photo_url` + `UserMenu` + rejilla de sesiones | ADR-018 · `2026-12-03-header-auth-sessions-grid/` |
| 0.21.0 | Google Meet por reserva (cuenta de plataforma, al confirmar pago) | ADR-017 · `2026-12-02-google-meet-sessions/` |
| 0.20.0 | Landing CMS en `landing_settings` + editor `/admin/landing` | ADR-016 · `2026-12-02-landing-cms/` |
| 0.19.0 | Reseñas post-sesión; `tutors.rating` derivado | ADR-015 · `2026-12-01-tutor-reviews/` |
| 0.18.0 | Mono-moneda ₡ + SINPE único método | ADR-014 · `2026-12-01-mono-moneda-sinpe/` |
| 0.17.0 | Login solo con Google (Firebase) | ADR-013 · `2026-12-01-firebase-google-auth/` |
