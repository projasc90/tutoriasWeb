---
id: current-state
priority: 1
loadWhen: always
maxLines: 60
---

# Estado Actual — TutHoras

**Backend:** `AuraLearn.slnx` .NET 10 · **Frontend:** `0.23.0`

## Completado recientemente
- **Panel Admin completo + liquidación al tutor por SINPE** (`2026-12-03-admin-panel-payouts/`, 0.23.0, ADR-019/020): el panel pasa de listar a **operar**. **Menú en dos grupos** («Administración» + «Mi panel de tutor» si el Admin tiene fila `Tutor`); las rutas de tutor **funcionan de verdad** para Admin (`"Tutor,Admin"` en `AvailabilityController`, `IsInRole("Admin")` en sesiones/complete). Nuevo `app/admin/layout.tsx` + `AdminSubnav`. **Cuentas desactivables** (`users.is_active`, migración `AddUserActiveFlag`): bloquea login **403 `ACCOUNT_DISABLED`**, **revoca JWT vigentes** (`OnTokenValidated` + caché 30 s), oculta al tutor del catálogo y es reactivable. `/admin/usuarios` (con `/admin/estudiantes` → redirect) edita nombre, rol y perfil de tutor (email **inmutable**). **Comisión configurable** (`booking_rules.platform_commission_percent`, 0-50, default 10 %) editable en `/admin/configuracion`, sin recálculo retroactivo. **Bug crítico corregido:** `CompleteAsync` acreditaba el **100 %** en **dos `SaveChanges` sin transacción**; ahora acredita el neto y persiste estado + crédito en **una transacción** (`CompleteWithPayoutAsync`) con índice único parcial. **Liquidación por lotes:** `tutor_payout_batches`/`tutor_payout_items` + `wallet_entries.payout_batch_id` + `PayoutTransfer = 4` (migración `AddTutorPayouts`); el total sale **del ledger**, el comprobante se valida contra el storage y el monto debe coincidir (`expectedAmountCrc`). UI `/admin/liquidaciones` (tabs, selección múltiple, total reactivo) y tarjeta de **Ganancias** en `/tutor/sesiones` (`GET /api/tutors/me/payouts`). Tests **339/339** (30 nuevos), build 0 warnings, lint 0 errores, `tsc` limpio, build 24 rutas. **Pendiente manual:** smoke API+BD (desactivar → 403 y JWT revocado ≤30 s; girar 2 sesiones → monedero baja y el segundo intento da 422).
- **CORS multi-origen para `tuthoras.study`** (`2026-12-03-cors-multiorigen/`, 0.22.1, ADR-009 ampliado): el API acepta `tuthoras.study`, `www.tuthoras.study` y `tutorias-web.vercel.app`. **Hallazgo:** `www` es un origen distinto y ACAO admite **un solo** valor, así que el preflight lo resuelve el **edge** con **una entrada `headers` por origen** en `api/vercel.json` (`has` → `origin` `eq`) + `Vary: Origin`, sin `Allow-Credentials`. Runtime: `CorsSettings` normaliza `Cors__Origins` y falla al arrancar con un origen inválido. Tests **308/308**. **Pendiente manual:** definir la variable, añadir dominios a `web` y Firebase, redeploy y `curl` por origen.
- **Identidad visible en el header + rejilla de sesiones** (0.22.0, ADR-018): `users.photo_url` desde el claim `picture` (saneado, sin borrar si falta); `UserMenu` con avatar+nombre y rutas por rol; `chrome.nav.ctaLabel` retirado del CMS; paneles a `grid-cols-1 md:2 xl:3` y `max-w-7xl`.
- **Canal de sesión: Google Meet por reserva** (0.21.0, ADR-017): `IMeetingScheduler` + `GoogleCalendarMeetingScheduler` (cuenta de plataforma con refresh token), `ReservationMeetCoordinator` best-effort al confirmar pago; `reservations.meet_link|meet_event_id|meet_created_at|meet_sync_error`; `POST /api/reservations/{id}/meet` para reintentar; ventana de unión (15/30 min) solo UX.
- **Contenido de la landing configurable** (0.20.0, ADR-016): fila única `landing_settings`; `GET /api/landing` anónimo y `PUT /api/admin/landing` con validador (10 secciones, iconos/tonos en listas cerradas); editor `/admin/landing`; portada ISR 60 s.
- **Reseñas de tutores post-sesión** (0.19.0, ADR-015): 1 por reserva, elegible con `Completed` o `EndAt + 1 h`, editable 24 h; `tutors.rating`/`reviews` derivados de reseñas reales (0/0 → insignia «Nuevo»).
- **Mono-moneda (₡ CRC) + SINPE único método** (0.18.0, ADR-014) · **Login solo con Google** (0.17.0, ADR-013) · **Colegio y universidad** (0.16.0, ADR-012) · **Rebrand a TutHoras** (0.15.0, ADR-011) · **Fix JWT sin audiencia** (0.14.2, ERR-BE-011) · **Cambio de rol desde el panel** (0.14.0) · fixes del primer despliegue (0.13.1) · API en Vercel Container + Blob (0.13.0, ADR-009) · panel del tutor (0.9.0).

## Pendientes inmediatos

- **Liquidaciones — smoke manual:** desactivar una cuenta y comprobar 403 + revocación ≤30 s + desaparición del catálogo; completar 2 sesiones, girar el lote con comprobante y verificar que el monedero del tutor baja el total y el segundo intento da 422 `PAYOUT_ALREADY_SETTLED`.
- **Canal de sesión — pasos manuales:** spike real de `conferenceData`, definir `GoogleCalendar__*` en Vercel, **publicar el consent screen** (el refresh token caduca a los 7 días) y aceptar que el approve del Admin hace la llamada inline (~0,5-1,5 s).
- **CORS `tuthoras.study`:** `Cors__Origins` con los tres orígenes, dominios en el proyecto `web` y en Firebase, redeploy y `curl` por origen.
- **P1 restante de gaps:** pizarra digital realtime, notificaciones email, dashboard «Resumen» del tutor. **Deuda nueva:** el comprobante **del estudiante** sigue sin subida de archivo (el dropzone del checkout es UI muerta) y desactivar un tutor **no** cancela sus reservas futuras.
- **Despliegue real (manual):** crear los dos proyectos Vercel, Blob store privado, integrar Neon, definir variables (`PORT=8080`, `Jwt__Key`, `CORS__Origins`, `Firebase__ProjectId`) y correr el job `migrate` — Neon sigue **sin esquema**.
- Efecto real de `slotDurationMinutes`; catálogo maestro de materias; firma digital SINPE real; test de concurrencia con Postgres real (Testcontainers); refresh tokens + rate limiting; eliminar usuarios Admin de prueba.
- **Reseñas (deuda ADR-015):** inserción + recomputo del rating en 2 `SaveChanges` sin transacción; `reservations` sin `CompletedAt`; sin moderación.

## Contexto rápido de arquitectura

- **Flujo de reserva:** `/tutores/[id]` → slots (ensure-ahead) → `create` → `/checkout/{id}` (SINPE + polling) → comprobante → `/admin/pagos` → `Confirmed` → Meet (best-effort) → tutor completa (`TutorPayout` **neto**) → `/admin/liquidaciones` gira por SINPE y debita el monedero. Cancelar ≥ anticipación acredita `CancellationCredit` y borra el evento.
- **Dinero:** `wallet_entries` es el ledger (`SUM` = saldo; sin columna de saldo). Motivos: `CancellationCredit=1`, `WalletPayment=2` (débito estudiante), `TutorPayout=3` (crédito neto), `PayoutTransfer=4` (débito del giro). El importe de una liquidación **siempre** sale del ledger, nunca de `PriceCrc`.
- **Reglas de reserva:** `booking_rules` fila única con 4 reglas nullable + `platform_commission_percent`; editor en `/admin/configuracion`, lectura pública, fallback `BookingRulesDefaults`.
- **Ciclo de vida del tutor:** `/postular` (5 pasos) → `PendingReview` + docs → admin decide en `/admin/tutores` → approve promueve rol + `Verified`. Documentos PII: solo Admin descarga.
- **Exclusividad del slot:** índice único parcial `(slot_id) WHERE status IN (1,2)`; expiración perezosa. **Tiempo:** UTC en BD, `America/Costa_Rica` solo en presentación.
- **Roles y auth:** JWT propio (`sub/email/role/name`, 8 h); el rol se fija al login (promoción exige re-login). Identidad **solo Google** vía Firebase. Cuenta desactivada → 403 al loguear y JWT rechazado en `OnTokenValidated` (caché 30 s).
- **CORS:** dos capas. **Edge** (manda en producción): una entrada `headers` por origen en `api/vercel.json`. **Runtime:** `CorsSettings` normaliza y valida `Cors__Origins`. Sin `Allow-Credentials`.
- **Backend:** `Api` → `Application` → `Domain`; `Infrastructure` (Npgsql, repos, migraciones con `// ROLLBACK MANUAL`, `Configuration/`). Archivos: `IFileStorage` con `LocalFileStorage` (dev) y `VercelBlobFileStorage` (prod, store privado).
- **Frontend:** Next.js 16.3.6 App Router + React 19 + TS 5 + Tailwind 4 + base-nova. 24 rutas. Panel Admin con layout propio. Subidas: `app/api/blob/upload` emite tokens (categorías `titulo|certificacion|identificacion|photo|comprobante`); el navegador sube directo.
- **Límite duro:** Vercel Functions rechaza cuerpos > **4.5 MB**; nunca subidas multipart grandes contra el API.
