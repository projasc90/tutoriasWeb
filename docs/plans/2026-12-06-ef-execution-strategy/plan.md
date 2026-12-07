# Plan — 500 al reservar por la execution strategy de EF

## Bloque A — Infraestructura de transacciones

| # | Cambio | Archivo |
|---|--------|---------|
| A1 | `ReliableTransaction` con `RunAsync` (transacción reintentable), `RunOnceAsync` (con `verifySucceeded`) y `RunAllowingRejectionAsync` (rechazo por constraint y aborto sin excepción) | `Infrastructure/Persistence/ReliableTransaction.cs` (nuevo) |

## Bloque B — Repositorios

| # | Cambio | Archivo |
|---|--------|---------|
| B1 | `CompleteWithPayoutAsync` → `RunOnceAsync` + verificación del crédito `TutorPayout` | `ReservationRepository.cs` |
| B2 | `TryAddRangeAsync` → `TryAddBlockAsync` → `RunAllowingRejectionAsync` con `afterInsert` dentro de la transacción | `ReservationRepository.cs` |
| B3 | `MutateGroupAsync` → `RunAllowingRejectionAsync` (conserva `[]` como rechazo) | `ReservationRepository.cs` |
| B4 | `TryDebitAsync` → `RunOnceAsync` + `verifySucceeded`; nuevo `TryDebitInCurrentTransactionAsync` | `WalletRepository.cs` |
| B5 | `ReplaceAllAsync` → `RunAsync` | `TutorAvailabilityRepository.cs` |
| B6 | `CreateBatchAsync` → `RunOnceAsync` + verificación del lote | `TutorPayoutRepository.cs` |
| B7 | Interfaces: `TryAddBlockAsync`, `TryDebitInCurrentTransactionAsync` | `IReservationRepository.cs`, `IWalletRepository.cs` |

## Bloque C — Dominio/servicio

| # | Cambio | Archivo |
|---|--------|---------|
| C1 | Débito del bloque después del insert y en la misma transacción; se elimina la compensación muerta | `ReservationService.cs` |
| C2 | `Subject` del DTO dejaba de mapearse (el checkout lo perdía) | `ReservationService.ToDto` |

## Bloque D — Tests

| # | Cambio | Archivo |
|---|--------|---------|
| D1 | 8 pruebas de integración contra PostgreSQL real; se omiten sin `AURALEARN_TEST_POSTGRES` | `EfTransactionStrategyTests.cs` (nuevo) |
| D2 | Mocks al nuevo contrato; el test de compensación pasa a exigir que **no** se cobre | `ReservationBlockTests.cs` |
| D3 | Stubs de `TryAddBlockAsync` | `BookingValidationTests.cs` |
| D4 | Servicio `postgres` + `AURALEARN_TEST_POSTGRES` en el job de tests | `.github/workflows/api-ci.yml` |

## Bloque E — Documentación

| # | Cambio | Archivo |
|---|--------|---------|
| E1 | `ERR-BE-015` (causa, segundo defecto, regla general) | `.github/errors/backend.md` |
| E2 | `GOTCHA-055` | `.ai/TASK_PATTERNS.md` |
| E3 | Cierre de contexto y bump de versión | `.ai/*`, `web/package.json` |

## Criterios de aceptación

1. `POST /api/reservations/block` responde 201/409/422 con `EnableRetryOnFailure` activo.
2. `grep -rn "BeginTransactionAsync" api --include=*.cs` solo encuentra `ReliableTransaction`.
3. Bloque con monedero: N reservas `Confirmed`, **un** asiento ligado a una reserva existente.
4. Bloque sin saldo: sin reservas y sin asiento (cae al flujo SINPE).
5. Hora tomada: 409, sin filas y sin movimientos.
6. `dotnet build` 0 warnings; `dotnet test` en verde con y sin Postgres.
