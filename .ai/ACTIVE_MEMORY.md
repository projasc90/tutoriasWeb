---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla compacta.

## Sprint actual — Panel Admin + liquidación al tutor (0.23.0)

**Periodo:** 2026-12-03 · **frontend 0.23.0** · **ADR-019 / ADR-020** · `docs/plans/2026-12-03-admin-panel-payouts/`

### Hecho
- **Menú del Admin en dos grupos:** «Administración» (Pagos · Tutores · Usuarios ·
  Liquidaciones · Contenido · Reglas) y «Mi panel de tutor», este **solo si el Admin tiene
  fila `Tutor`** (sonda `useHasTutorProfile`, cacheada por token). `app/admin/layout.tsx`
  + `AdminSubnav` centralizan el chrome.
- **Admin como tutor funciona de verdad:** `AvailabilityController` es `"Tutor,Admin"`,
  `GetTutorSessions`/`Complete` aceptan `IsInRole("Admin")` y el guard de
  `/tutor/disponibilidad` también. La propiedad se sigue validando con `Slot.Tutor.UserId`.
- **Cuentas desactivables:** `users.is_active` (default true) + `deactivated_at` +
  `deactivation_reason`. Desactivar → **403 `ACCOUNT_DISABLED`** al loguear (la contraseña
  se verifica **antes** del estado para no revelar cuentas), **JWT revocado** en
  `OnTokenValidated` con caché de **30 s** (`AccountStatusCache`), tutor fuera del catálogo
  y `/tutores/{id}` → 404. Reactivable. Invariantes: `USER_CANNOT_DEACTIVATE_SELF`,
  `USER_LAST_ADMIN_ACTIVE_REQUIRED`.
- **Edición:** `/admin/usuarios` (con `/admin/estudiantes` → redirect) edita nombre y rol,
  y abre `TutorEditDialog` para el perfil profesional. **El email no se toca** (llave de
  Google). Endpoints nuevos: `PATCH /api/admin/users/{id}`, `GET|PUT /api/admin/tutors`.
- **Comisión:** `booking_rules.platform_commission_percent` (0-50, default **10 %**),
  editable en `/admin/configuracion`; se aplica al completar y **no se recalcula** en
  sesiones ya completadas.
- **Bug crítico corregido:** `CompleteAsync` acreditaba el **100 %** en **dos
  `SaveChanges` sin transacción**. Ahora `CalculateNetPayout` + `CompleteWithPayoutAsync`
  (una transacción) y el índice único parcial `ux_wallet_entries_tutor_payout_reservation`
  como guardián real contra el doble pago.
- **Liquidación por lotes:** `tutor_payout_batches` (nº de confirmación **único**, monto,
  teléfono, comprobante, notas, admin) + `tutor_payout_items` (una reserva por lote) +
  `wallet_entries.payout_batch_id` + `WalletEntryReason.PayoutTransfer = 4`.
  `TutorPayoutService` recalcula el total **del ledger**, valida el comprobante con
  `GetInfoAsync`, exige `AmountCrc == total` (`expectedAmountCrc`) y ejecuta lote + líneas
  + débito en una transacción con `FOR UPDATE`.
- **UI:** `/admin/liquidaciones` (tabs, agrupación por tutor, selección múltiple, total
  reactivo, `PayoutDialog` con adjunto obligatorio, historial con descarga autenticada) y
  tarjeta de **Ganancias** en `/tutor/sesiones` (`GET /api/tutors/me/payouts`).

### Decidido
- El botón del header **no cambia**: ya muestra nombre + rol.
- Sin recálculo retroactivo de la comisión; sin cancelación automática de reservas al
  desactivar un tutor; el archivo del comprobante **sí** es obligatorio en el giro.

### Pendiente
- Smoke manual con API+BD: desactivar → 403 + revocación ≤30 s; girar 2 sesiones → el
  monedero baja el total y el segundo intento da 422.
- Deuda: el comprobante **del estudiante** sigue sin subida de archivo; no hay worker que
  cierre sesiones (el tutor debe pulsar «Completar» para que haya algo que girar).

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.22.1 | CORS multi-origen (`www` es origen distinto; preflight en el edge) | ADR-009 · `2026-12-03-cors-multiorigen/` |
| 0.22.0 | Foto de Google en `users.photo_url` + `UserMenu` + rejilla de sesiones | ADR-018 · `2026-12-03-header-auth-sessions-grid/` |
| 0.21.0 | Google Meet por reserva (cuenta de plataforma, al confirmar pago) | ADR-017 · `2026-12-02-google-meet-sessions/` |
| 0.20.0 | Landing CMS en `landing_settings` + editor `/admin/landing` | ADR-016 · `2026-12-02-landing-cms/` |
| 0.19.0 | Reseñas post-sesión; `tutors.rating` derivado | ADR-015 · `2026-12-01-tutor-reviews/` |
| 0.18.0 | Mono-moneda ₡ + SINPE único método | ADR-014 · `2026-12-01-mono-moneda-sinpe/` |
| 0.17.0 | Login solo con Google (Firebase) | ADR-013 · `2026-12-01-firebase-google-auth/` |
