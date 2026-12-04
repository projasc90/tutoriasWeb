---
plan: 2026-12-03-admin-panel-payouts
status: completed
version: 0.23.0
---

# Plan — Panel Admin completo + liquidación al tutor

## Fase A — Cuentas desactivables y edición

| # | Cambio | Archivos |
|---|---|---|
| A1 | `User.IsActive` / `DeactivatedAt` / `DeactivationReason`; índice `ix_users_is_active` | `Domain/Entities/User.cs`, `AuraLearnDbContext.cs`, migración `AddUserActiveFlag` |
| A2 | Login bloqueado: `AuthResult.IsDisabled` → **403 `ACCOUNT_DISABLED`**; la comprobación de credenciales va **antes** del estado para no revelar cuentas suspendidas | `AuthService.cs`, `AuthController.cs`, `AuthDto.cs` |
| A3 | Revocación inmediata: `JwtBearerEvents.OnTokenValidated` consulta la BD con caché de 30 s (`AccountStatusCache` + puerto `IAccountStatusInvalidator`) | `Program.cs`, `AccountStatusCache.cs`, `MemoryAccountStatusInvalidator.cs` |
| A4 | Catálogo y perfil público ocultan tutores con la cuenta desactivada | `TutorRepository.SearchAsync`, `TutorService.GetByIdAsync` |
| A5 | `AdminUserDto` += `IsActive`/`DeactivatedAt`; `PATCH /api/admin/users/{id}` con invariantes «no autodesactivarse» y «no dejar el último Admin activo» | `AdminUserDto.cs`, `AdminUserService.cs`, `AdminUsersController.cs` |
| A6 | `GET/PUT /api/admin/tutors` (listado con email, estado, sesiones completadas y pendiente de girar; edición del perfil) | `AdminTutorDto.cs`, `AdminTutorService.cs`, `AdminTutorsController.cs`, `ITutorRepository` |
| A7 | UI `/admin/usuarios` con editar nombre, cambiar rol, desactivar/reactivar y editar perfil del tutor; `/admin/estudiantes` redirige | `app/admin/usuarios/page.tsx`, `user-edit-dialog.tsx`, `deactivate-dialog.tsx`, `tutor-edit-dialog.tsx` |

## Fase B — Navegación del Admin

| # | Cambio | Archivos |
|---|---|---|
| B1 | Menú con grupos: «Administración» (6 rutas) + «Mi panel de tutor» si el Admin tiene perfil de tutor | `components/auth/user-menu.tsx`, `hooks/use-has-tutor-profile.ts` |
| B2 | `app/admin/layout.tsx` + `AdminSubnav`; se retira `<SiteHeader />` de las 5 páginas | `app/admin/layout.tsx`, `components/admin/admin-subnav.tsx` |
| B3 | Backend acepta `Admin`: `AvailabilityController` → `"Tutor,Admin"`; `GetTutorSessions`/`Complete` con `IsInRole`; `/tutor/disponibilidad` admite Admin | `AvailabilityController.cs`, `ReservationsController.cs`, `app/tutor/disponibilidad/page.tsx` |

## Fase C — Comisión y liquidación por lotes

| # | Cambio | Archivos |
|---|---|---|
| C1 | `BookingRules.PlatformCommissionPercent` (0-50, default 10) + campo en `/admin/configuracion` | `BookingRules.cs`, `BookingRulesDto.cs`, `BookingRulesService.cs`, `BookingRulesRepository.cs`, `booking-rules-form.tsx` |
| C2 | `CompleteAsync` acredita el **neto** con `CalculateNetPayout` y persiste estado + crédito **en una transacción** (`CompleteWithPayoutAsync`, idempotente) | `ReservationService.cs`, `IReservationRepository.cs`, `ReservationRepository.cs` |
| C3 | `TutorPayoutBatch` / `TutorPayoutItem`; `WalletEntry.PayoutBatchId`; `WalletEntryReason.PayoutTransfer = 4`; índice único parcial `ux_wallet_entries_tutor_payout_reservation` | `Domain/Entities/TutorPayoutBatch.cs`, `WalletEntry.cs`, `WalletEntryReason.cs`, `AuraLearnDbContext.cs`, migración `AddTutorPayouts` |
| C4 | `TutorPayoutService` + `ITutorPayoutRepository`: total desde el ledger, comprobante validado con `GetInfoAsync`, `FOR UPDATE` del tutor, lote + líneas + débito en una transacción | `TutorPayoutService.cs`, `ITutorPayoutRepository.cs`, `TutorPayoutRepository.cs` |
| C5 | Endpoints: `GET /api/admin/payouts/pending`, `GET /api/admin/payouts`, `GET /{id}`, `POST /api/admin/payouts`, `POST /api/admin/payouts/comprobante`, `GET /{id}/comprobante`, `GET /api/tutors/me/payouts` | `AdminPayoutsController.cs`, `TutorPayoutsController.cs` |
| C6 | `IFileStorage.SavePayoutProofAsync` (local + blob) y categoría `comprobante` en la whitelist del blob | `IFileStorage.cs`, `LocalFileStorage.cs`, `VercelBlobFileStorage.cs`, `app/api/blob/upload/route.ts` |
| C7 | UI `/admin/liquidaciones` (tabs, selección múltiple, total reactivo, `PayoutDialog`, historial con comprobante) + tarjeta de ganancias en `/tutor/sesiones` | `app/admin/liquidaciones/page.tsx`, `components/admin/payout-dialog.tsx`, `hooks/use-payouts.ts`, `app/tutor/sesiones/page.tsx` |

## Fase D — Cierre

- Tests: `TutorCommissionTests`, `TutorPayoutServiceTests`, `AccountDeactivationTests`; `ReservationCompletionTests` actualizado al neto y a `CompleteWithPayoutAsync`.
- Documentación: ADR-019 (comisión + lotes) y ADR-020 (cuentas desactivables).
- `.ai/` actualizado en orden; bump a `0.23.0`.

## Fuera de alcance (decidido)

- Recálculo retroactivo de la comisión en sesiones ya completadas.
- Cancelar reservas futuras al desactivar un tutor.
- Historial de movimientos del monedero (`GET /api/wallet/movements`).
- Subida de archivo en el comprobante **del estudiante** (el dropzone sigue siendo UI muerta; se documenta como deuda).
