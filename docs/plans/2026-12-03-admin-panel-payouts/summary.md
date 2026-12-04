---
plan: 2026-12-03-admin-panel-payouts
status: completed
version: 0.23.0
date: 2026-12-03
---

# Summary — Panel Admin completo + liquidación al tutor

## Qué se entregó

El panel del Admin pasa de un listado plano que solo leía a un **centro de operación real**: menú con dos grupos, gestión de cuentas con desactivación reversible y liquidación de sesiones al tutor por SINPE con comprobante adjunto y descuento del monedero.

### 1. Menú del Admin con dos grupos

`panelGroupsFor(role, hasTutorProfile)` en `user-menu.tsx`:

- **Administración**: Cola de pagos · Aprobación de tutores · Usuarios · Liquidaciones · Contenido de inicio · Reglas de reserva.
- **Mi panel de tutor**: Perfil · Sesiones · Disponibilidad · Documentos — **solo** si el Admin tiene fila `Tutor` (sonda `useHasTutorProfile`, cacheada por token).

El segundo grupo funciona de verdad: `AvailabilityController` pasa a `[Authorize(Roles = "Tutor,Admin")]`, `GetTutorSessions`/`Complete` aceptan `Admin` y el guard de `/tutor/disponibilidad` también. El servicio sigue validando la propiedad real con `Slot.Tutor.UserId`, así que un Admin sin perfil de tutor recibe 403 igual.

Además se creó `app/admin/layout.tsx` + `AdminSubnav`, y `<SiteHeader />` salió de las cinco páginas.

### 2. Cuentas desactivables (ADR-020)

`users` suma `is_active` (default true), `deactivated_at` y `deactivation_reason` (migración `AddUserActiveFlag`, solo columnas).

Desactivar tiene **cuatro efectos reales**:

1. **Login bloqueado**: 403 `ACCOUNT_DISABLED` en los dos caminos (contraseña y Google).
2. **Sesiones revocadas**: `JwtBearerEvents.OnTokenValidated` comprueba el estado en BD con caché de 30 s. Sin esto, «desactivar» solo impediría el siguiente login y la sesión vigente duraría 8 h.
3. **Catálogo**: el tutor desaparece de `GET /api/tutors` y su `/tutores/{id}` da 404.
4. **Reactivable** desde el mismo panel, limpiando fecha y motivo.

Detalle de seguridad: en el login local la contraseña se verifica **antes** que el estado, para que una contraseña incorrecta no revele que la cuenta está suspendida.

Invariantes nuevas: nadie puede desactivarse a sí mismo, y no se puede desactivar al último Admin **activo** (distinto del «último Admin» del cambio de rol).

### 3. Edición desde el panel

`/admin/usuarios` (con `/admin/estudiantes` redirigiendo) permite editar el nombre, cambiar el rol (endpoint que existía y **no tenía cliente**) y abrir `TutorEditDialog` para el perfil profesional: credenciales, especialización, institución, tarifa, bio, materias y destacado. El email sigue siendo inmutable: es la llave de vinculación con Google.

### 4. Comisión configurable (ADR-019)

`booking_rules.platform_commission_percent` (0-50, default **10 %**), editable en `/admin/configuracion`. Se aplica al **completar** la sesión. Las sesiones ya completadas conservan su neto: no hay recálculo retroactivo.

De paso se corrigieron **dos defectos previos** en `CompleteAsync`:

- Acreditaba el **100 %** en lugar del neto.
- Escribía estado y crédito en **dos `SaveChanges` sin transacción**; ahora `CompleteWithPayoutAsync` lo hace en una sola transacción, con guard de idempotencia y el índice único parcial `ux_wallet_entries_tutor_payout_reservation` como guardián real en BD.

### 5. Liquidación por lotes

Entidades `TutorPayoutBatch` (giro: total, nº de confirmación único, monto, teléfono, comprobante, notas, admin) y `TutorPayoutItem` (una reserva solo se liquida una vez). `WalletEntry` gana `payout_batch_id` y el motivo `PayoutTransfer = 4`.

`TutorPayoutService.CreateAsync`:

1. Recalcula el total **desde el ledger** (nunca desde `PriceCrc`).
2. Rechaza sesiones ya liquidadas, tutores mezclados y números de comprobante repetidos.
3. Exige que el **monto del comprobante coincida** con el calculado (`expectedAmountCrc` en la respuesta 422).
4. Valida el comprobante contra los **metadatos reales** del storage.
5. Comprueba el saldo y ejecuta lote + líneas + débito en una transacción con `SELECT … FOR UPDATE` del tutor.

UI `/admin/liquidaciones`: tabs Pendientes/Historial, agrupación por tutor, selección múltiple con total reactivo, `PayoutDialog` (nº, monto, teléfono, adjunto obligatorio, nota) y descarga autenticada del comprobante. `/tutor/sesiones` estrena tarjeta de **Ganancias** (pendiente / girado / saldo) con `GET /api/tutors/me/payouts`, cerrando el P1 documentado.

## Lecciones y deuda

- **El scaffolder de EF sigue generando 24-25 `UpdateData` de `tutors.subjects`** (drift de ADR-012): hay que borrarlos en cada migración nueva. Ya está en las notas del repo.
- **Descargar un archivo protegido con `<a href>` no funciona** con Bearer: hace falta `fetch` + object URL. Se implementó `openPayoutComprobante`.
- **El comprobante del estudiante sigue sin subida de archivo** (el dropzone del checkout es UI muerta). Es la deuda más visible que queda del flujo de dinero.
- Pendiente: filtro «desactivados» en `/admin/usuarios` (hoy se ve la insignia, pero no hay filtro dedicado) y cancelación de reservas futuras al desactivar un tutor.
