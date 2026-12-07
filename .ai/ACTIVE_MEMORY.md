---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla compacta.

## Sprint actual — 500 al reservar: execution strategy de EF (0.31.1)

**Periodo:** 2026-12-06 · `docs/plans/2026-12-06-ef-execution-strategy/`

### Qué motivó el cambio
`POST /api/reservations/block` devolvía 500 `INTERNAL_ERROR` con
`traceId f169386831544a1d917582cd6701bd72`. La lógica de reservas era correcta: el
commit `2955085`, al añadir `EnableRetryOnFailure(3)` para la auto-suspensión de
Neon, dejó inutilizables las transacciones explícitas. `NpgsqlRetryingExecutionStrategy`
**rechaza** cualquier operación dentro de un `BeginTransactionAsync()` manual
(`does not support user-initiated transactions`). El log lo delataba: el `SELECT`
de `GetActiveBySlotAsync` (fuera de transacción) terminaba bien y la petición moría
justo después, en `TryAddRangeAsync`.

### Hecho
- **`ReliableTransaction`** (nuevo): `RunAsync` (transacción reintentable),
  `RunOnceAsync` (con `verifySucceeded` para commits ambiguos) y
  `RunAllowingRejectionAsync` (constraint → rechazo en vez de 500; aborta sin
  excepción y limpia el `ChangeTracker` al reintentar).
- **Seis sitios migrados**: reservar bloque, comprobante/decisión de bloque,
  completar sesión (liquidación), débito del monedero, disponibilidad y giros.
- **Segundo defecto que el 500 ocultaba**: el bloque debitaba el monedero antes de
  existir las reservas y la FK `Restrict` lo rechazaba. Ahora `TryAddBlockAsync`
  cobra con `afterInsert`, después del insert y en la misma transacción; se elimina
  la compensación muerta.
- **`ToDto` mapea `Subject`** (se devolvía `null` y el checkout lo perdía).
- **Primeros tests de integración del repo**: `EfTransactionStrategyTests` (8 casos)
  contra PostgreSQL real; servicio `postgres` en `api-ci.yml` y
  `AURALEARN_TEST_POSTGRES` en local. Sin servidor se **omiten** con motivo.
- **ERR-BE-015** y **GOTCHA-055**.

### Verificado
`dotnet build` 0 warnings · `dotnet test` **448/448** con Postgres (440 + 8) ·
flujo real contra Postgres: bloque SINPE 201, bloque con monedero 201 `Confirmed`
con un único asiento ligado a la reserva, reserva suelta 201, completar 204 con
neto 9000, disponibilidad 204, cancelar 200.

### Pendiente
- La integración usa `EnsureCreated`, no las migraciones: falta un test que aplique
  `Migrations` para detectar divergencias de esquema.
- `web/` sigue sin runner de tests (gate = lint + tsc + build).

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.31.0 | Filtro de disponibilidad real, paginación y páginas legales | `2026-12-06-directory-completion/` |
| 0.30.0 | Cierre de configuración fail-fast | ADR-024 · `2026-12-06-config-closeout/` |
| 0.29.0 | App Flutter + catálogos servidos por API | ADR-023 · `2026-12-06-app-flutter/` |
| 0.28.0 | Menú con visibilidad, rutas sugeridas e imagen del hero | `2026-12-05-landing-nav-hero-image/` |
| 0.27.0 | Monedero del tutor, orden de sesiones y cards con borde | `2026-12-04-session-order-wallet/` |

> Entradas anteriores (≤ v0.26.1) en `.ai/archive/active-memory-historico.md`.
