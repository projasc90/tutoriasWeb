# Summary — 500 al reservar por la execution strategy de EF

## Qué cambió

El usuario reportó un 500 `INTERNAL_ERROR` al reservar. **No era un problema de la
lógica de reservas**: el commit `2955085`, al añadir `EnableRetryOnFailure(3)` para
Neon, dejó inutilizables las transacciones explícitas de EF Core.

### Causa

`EnableRetryOnFailure` instala `NpgsqlRetryingExecutionStrategy`, que **rechaza**
operaciones dentro de un `BeginTransactionAsync()` abierto a mano:

```
InvalidOperationException: The configured execution strategy
'NpgsqlRetryingExecutionStrategy' does not support user-initiated transactions.
```

El `SELECT` del log se ejecutaba bien porque iba fuera de transacción; la petición
moría justo después, en `TryAddRangeAsync`.

### Arreglo

- **`ReliableTransaction`** (nuevo): envuelve cada bloque en
  `Database.CreateExecutionStrategy()`. Tres variantes: `RunAsync`, `RunOnceAsync`
  (con `verifySucceeded` para no duplicar asientos si el commit es ambiguo) y
  `RunAllowingRejectionAsync` (constraint inesperado → resultado de rechazo en lugar
  de 500; puede abortar sin excepción y limpia el `ChangeTracker` al reintentar).
- **Los seis sitios** migrados: reservar bloque, comprobante/decisión de bloque,
  completar sesión, débito del monedero, disponibilidad y giros.
- **Segundo defecto corregido**: el bloque debitaba el monedero antes de que las
  reservas existieran y la FK `Restrict` lo rechazaba. Ahora el débito ocurre
  después del insert y en la misma transacción (`TryAddBlockAsync` con
  `afterInsert` + `TryDebitInCurrentTransactionAsync`); se elimina la compensación
  que ya no aplica y el bloque sigue siendo todo o nada.
- **`ToDto` mapea `Subject`**: se devolvía `null` y el checkout lo perdía.

### Por qué no lo detectaban los tests

`WalletRepository` estaba mockeado en todos, así que ni la strategy ni la FK
existían en el test. Se añade la primera prueba de integración real del repo:
`EfTransactionStrategyTests` (8 casos) contra PostgreSQL, con servicio `postgres`
en CI y `AURALEARN_TEST_POSTGRES` en local. Sin servidor aparecen como **omitidos
con motivo**, no como pasados.

## Verificación

- `dotnet build` → 0 warnings, 0 errores.
- `dotnet test` → **448/448** con Postgres; 440 pasan y 8 se omiten sin él.
- Flujo real contra Postgres: bloque SINPE 201, bloque con monedero 201
  `Confirmed` con un único asiento ligado a la reserva, reserva suelta 201,
  completar sesión 204 con liquidación de 9000, disponibilidad 204, cancelar 200.

## Qué no cambió

- El contrato de error `{ error, traceId }` y `ApiExceptionHandler`.
- `EnableRetryOnFailure`: es la resiliencia con Neon y se mantiene.
- Reglas de negocio, permisos y estados de reserva.

## Deuda / próximos pasos

1. `web/` sigue sin runner de tests: la cobertura del 500 es solo del backend.
2. La prueba de integración usa `EnsureCreated` sobre un esquema limpio, no las
   migraciones; un test que aplique `Migrations` detectaría divergencias de esquema.
3. Roadmap P1 intacto (pizarra, grabación, notificaciones).
