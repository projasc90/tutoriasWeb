# Context — 500 al reservar por la execution strategy de EF

## Síntoma reportado

```
POST /api/reservations/block → 500
{
  "error": "INTERNAL_ERROR",
  "message": "Error interno del servidor. Reporta el traceId si el problema persiste.",
  "traceId": "f169386831544a1d917582cd6701bd72"
}
```

El log del API (`EventId 20101`) muestra como última sentencia correcta:

```sql
SELECT r.id, … FROM reservations AS r WHERE r.slot_id = @slotId AND r.status IN (1, 2) LIMIT 1
```

y después la petición termina sin más consultas.

## Causa raíz

El commit `2955085` ("ajustes finales") añadió resiliencia para la auto-suspensión
de Neon:

```csharp
options.UseNpgsql(database.Value, npgsql => npgsql
    .EnableRetryOnFailure(maxRetryCount: 3)
    .CommandTimeout(30));
```

`EnableRetryOnFailure` instala `NpgsqlRetryingExecutionStrategy`. Desde ese momento,
**cualquier operación EF dentro de un `BeginTransactionAsync()` manual lanza**:

```
InvalidOperationException: The configured execution strategy
'NpgsqlRetryingExecutionStrategy' does not support user-initiated transactions.
Use the execution strategy returned by 'DbContext.Database.CreateExecutionStrategy()' …
```

El guard está en `ExecutionStrategy.OnFirstExecution` (EF Core 10,
[ExecutionStrategy.cs](https://github.com/dotnet/efcore/blob/release/10.0/src/EFCore/Storage/ExecutionStrategy.cs))
y `SaveChangesAsync` lo atraviesa
(`StateManager.SaveChangesAsync` → `Dependencies.ExecutionStrategy.ExecuteAsync`).

El `SELECT` del log corre **fuera** de transacción y por eso funciona; el fallo
ocurre justo después, en `ReservationRepository.TryAddRangeAsync`
(`BeginTransactionAsync` + `SaveChanges`).

## Reproducción

Proyecto scratch con el mismo EF 10.0.12 / Npgsql 10.0.3, contra el Postgres local:

| Escenario | Resultado |
|---|---|
| `BeginTransactionAsync()` sola | no lanza |
| `+ CountAsync()` / `SaveChangesAsync()` | **`InvalidOperationException`** |
| `CreateExecutionStrategy().ExecuteAsync(… BeginTransaction … SaveChanges …)` | OK |

## Segundo defecto (oculto por el primero)

`ReservationService.CreateBlockAsync` debitaba el monedero **antes** de que las
reservas existieran, pasando `groupReservations[0].Id`. La FK
`fk_wallet_entries_reservations_reservation_id` es `Restrict` (verificado con `psql`),
así que el `INSERT` del `WalletEntry` habría fallado. No se veía porque:

- el 500 de la transacción ocurría antes;
- `WalletRepository` está mockeado en todos los tests existentes.

`WalletEntry.ReservationId` ya era `Guid?`: el diseño previsto admitía el asiento
sin ancla.

## Alcance

Los **seis** sitios con transacción manual compartían el defecto:

| Archivo | Método | Flujo |
|---|---|---|
| `ReservationRepository` | `CompleteWithPayoutAsync` | Completar sesión / liquidar |
| `ReservationRepository` | `TryAddRangeAsync` | Reservar bloque (el reporte) |
| `ReservationRepository` | `MutateGroupAsync` | Comprobante y decisión de bloque |
| `WalletRepository` | `TryDebitAsync` | Pagar con monedero |
| `TutorAvailabilityRepository` | `ReplaceAllAsync` | Guardar disponibilidad |
| `TutorPayoutRepository` | `CreateBatchAsync` | Crear giro |

## Decisiones

1. **Arreglar los seis**, no solo reservas: mismo defecto, mismo commit de origen.
2. **No quitar `EnableRetryOnFailure`**: es la resiliencia real con Neon; el
   problema es el patrón de transacción, no la estrategia.
3. **Verificar antes de reintentar** en las escrituras contables (liquidación,
   débito, giro) con `verifySucceeded`, apoyándose en los índices únicos existentes.
4. **Probar contra PostgreSQL real**: con mocks el defecto es invisible. Se añade un
   servicio `postgres` al job de CI y `AURALEARN_TEST_POSTGRES` para local.

## Restricciones

- No cambiar el contrato `{ error, traceId }` ni tocar `ApiExceptionHandler`.
- El bloque debe seguir siendo **todo o nada**.
- Los 440 tests existentes deben seguir pasando sin cambios de semántica.
