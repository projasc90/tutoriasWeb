---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla compacta.

## Sprint actual — Incidente del bloque, comprobante con archivo y toasts (0.25.0)

**Periodo:** 2026-12-04 · **frontend 0.25.0** · **ADR-022** · `docs/plans/2026-12-04-booking-validation-toasts/`

### El incidente
- `POST /api/reservations/block` fallaba con **500 `22001 value too long for character
  varying(100)`**: la clave de idempotencia concatenaba los ids de los slots (1 sesión =
  **101** caracteres; la versión previa daba 100 exactos).
- **Segundo bug oculto:** `ux_reservations_idempotency_key` era único **global** y las N
  reservas del bloque comparten clave → habría dado `23505` al arreglar el primero.
- **Arreglo:** clave `block-<uuid>` (longitud fija), validación 422 en el servicio e índice
  **parcial** `WHERE booking_group_id IS NULL`.

### Hecho
- **Comprobante del estudiante con archivo obligatorio**: columnas `comprobante_*`, contrato
  único `ComprobanteAttachmentRequest` (pago y giro), validación de metadatos reales y de
  que la ruta cuelgue del estudiante, endpoint multipart para dev, y visor para el Admin en
  `/admin/pagos`. El dropzone muerto pasa a `<input type="file">` real.
- **Materia validada y persistida** (`reservations.subject`), comparada contra las del tutor.
- **Sin auto-selección de hora** al cambiar de día (`viewDayKey` vs `activeDayKey`).
- **Toasts globales** con `@base-ui/react/toast` (ya instalado): `ToastProvider` en el layout
  raíz + `useToast()`, integrados en reserva, checkout, tutor y admin. **Conviven** con los
  inline.

### Pendiente
- Mostrar el comprobante al estudiante en `/estudiante/reservas` (hoy solo el Admin lo ve).
- `WalletEntryReason` propio para las compensaciones de carrera del monedero.

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.24.0 | Comprobantes del tutor, cards rellenas, slots libres y bloques continuos | ADR-021 · `2026-12-03-booking-blocks-tutor-proofs/` |
| 0.23.0 | Panel Admin: cuentas desactivables, comisión y liquidación al tutor | ADR-019/020 · `2026-12-03-admin-panel-payouts/` |
| 0.22.1 | CORS multi-origen (`www` es origen distinto; preflight en el edge) | ADR-009 · `2026-12-03-cors-multiorigen/` |
| 0.22.0 | Foto de Google en `users.photo_url` + `UserMenu` + rejilla de sesiones | ADR-018 · `2026-12-03-header-auth-sessions-grid/` |
| 0.21.0 | Google Meet por reserva (cuenta de plataforma, al confirmar pago) | ADR-017 · `2026-12-02-google-meet-sessions/` |
| 0.20.0 | Landing CMS en `landing_settings` + editor `/admin/landing` | ADR-016 · `2026-12-02-landing-cms/` |
| 0.19.0 | Reseñas post-sesión; `tutors.rating` derivado | ADR-015 · `2026-12-01-tutor-reviews/` |
| 0.18.0 | Mono-moneda ₡ + SINPE único método | ADR-014 · `2026-12-01-mono-moneda-sinpe/` |
| 0.17.0 | Login solo con Google (Firebase) | ADR-013 · `2026-12-01-firebase-google-auth/` |
