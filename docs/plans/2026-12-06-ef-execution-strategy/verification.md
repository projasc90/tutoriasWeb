# Verification — 500 al reservar por la execution strategy de EF

## Build

```
cd api && dotnet build
Compilación correcta.
    0 Advertencia(s)
    0 Errores
```

## Tests

### Suite completa sin PostgreSQL (entorno por defecto)

```
dotnet test
Correctas! - Con error: 0, Superado: 440, Omitido: 0, Total: 440
```

### Suite completa con PostgreSQL

```
AURALEARN_TEST_POSTGRES="Host=localhost;Port=5432;Database=auralearn_ci_test;…" dotnet test
Correctas! - Con error: 0, Superado: 448, Omitido: 0, Total: 448
```

Los 8 nuevos son de integración. Sin servidor aparecen como `Omitido`, nunca como
pasados:

```
dotnet test --filter "Category=RequiresPostgres"
Omitidas! - Con error: 0, Superado: 0, Omitido: 6, Total: 6
```

## Verificación manual del flujo real (API + Postgres de desarrollo)

`dotnet run` con `ASPNETCORE_ENVIRONMENT=Development`; `/health` → 200.

### Reserva de bloque por SINPE

```
POST /api/reservations/block  {slotIds:[s1,s2], subject:"Cálculo II"}
HTTP=201
status: "PendingPayment", paymentInfo.amountCrc: 20000,
bookingGroupId: e11913d0-…, group.sessionCount: 2, subject: "Cálculo II"
```

Antes del arreglo esta misma petición devolvía `500 INTERNAL_ERROR`.

### Reserva de bloque pagada con monedero (el caso de la FK)

```
POST /api/reservations/block  {…, useWalletBalance:true}
HTTP=201
status: "Confirmed", paymentInfo: null, subject: "Cálculo II"
```

Ledger verificado en la base:

```
 amount_crc | reason | fk_ok | status
       -20000 |      2 | t     |      2
```

Un único débito de −20000, ligado a una reserva existente y `Confirmed` (status 2).
Antes habría violado `fk_wallet_entries_reservations_reservation_id`.

### Reserva suelta con monedero

```
POST /api/reservations  {slotId, useWalletBalance:true}
HTTP=201   status: "Confirmed"
```

### Completar sesión (liquidación al tutor)

Slot pasado + reserva `Confirmed` → `PATCH /api/reservations/{id}/complete`:

```
HTTP=204
wallet_entries: 9000 | reason 3 (TutorPayout) | linked = t
```

Neto correcto: 10000 − 10 % de comisión.

### Disponibilidad del tutor

```
PUT /api/tutors/me/availability
HTTP=204
tutor_availability: 9 → 10 filas
```

### Otros

| Caso | Resultado |
|---|---|
| `PATCH /api/reservations/{id}/cancel` | 200 |
| `PATCH .../complete` como estudiante | 403 (autorización intacta) |
| `PUT .../availability` sin token | 401 |
| `GET /api/tutors` (anónimo) | 200 |

## Riesgos residuales

- **Commit ambiguo**: si la conexión se corta justo al confirmar, la estrategia
  reintenta; `verifySucceeded` consulta el asiento/lote antes de repetir. El
  índice único `ux_wallet_entries_tutor_payout_reservation` sigue siendo el
  guardián último.
- **`TryAddBlockAsync` reintenta el bloque completo** ante un fallo transitorio:
  `RunAllowingRejectionAsync` limpia el `ChangeTracker` al entrar para que la
  reejecución reinsertе las entidades.
- **Tests de integración requieren Postgres**: en local sin la variable se omiten.
  El gate de CI sí los ejecuta (servicio `postgres:16-alpine`).
- No se tocó `ApiExceptionHandler` ni el contrato `{ error, traceId }`.

## Regresión detectada y corregida durante la verificación

La primera versión de `TryAddBlockAsync` revertía el bloque cuando el saldo no
alcanzaba, así que el estudiante recibía 409 en vez de caer al flujo SINPE. Se
corrigió: el delegado decide **si confirma** (paga) y el retorno del repositorio
solo informa del rechazo de la BD. Verificado en vivo: petición con monedero sin
saldo → **201 `PendingPayment` con `paymentInfo`**, y **0 movimientos** en el
monedero del estudiante.
