# Skill — Pagos SINPE y validación de comprobantes

## Cuándo usarla
Al implementar o revisar cualquier flujo de pago: alta de reserva, acreditación de comprobante SINPE, reembolsos, monedero.

## Flujo de negocio

1. Estudiante selecciona slot → reserva en estado `PENDING_PAYMENT`.
2. La plataforma emite número de confirmación + teléfono de recepción de fondos.
3. Estudiante transfiere por SINPE Móvil desde su app bancaria.
4. Estudiante carga/comparte el **comprobante**.
5. Backend valida la **firma digital** del comprobante → estado `CONFIRMED` o `REJECTED`.
6. Retención del pago hasta concluir la sesión con éxito; luego liquidación al tutor.

## Patrones recomendados

### Validación siempre en backend (test-first obligatorio)
```csharp
public class SinpeComprobanteValidator
{
    public SinpeValidationResult Validate(SinpeComprobante comprobante)
    {
        // 1. Firma digital verificable (API de validación / certificado del emisor)
        // 2. Monto exacto contra la reserva (sin descuentos no autorizados)
        // 3. Moneda correcta (siempre CRC; ADR-014: moneda única)
        // 4. Teléfono receptor coincide con el número de recepción de fondos de la reserva
        // 5. Número de confirmación único (idempotencia: no reutilizable entre reservas)
        // 6. Ventana temporal válida (comprobante no fuera de la vigencia de la reserva)
        throw new NotImplementedException("Implementar con tests primero");
    }
}
```

### Idempotencia e integridad
- El número de confirmación del comprobante es **clave única** en BD (constraint unique).
- Reintentos del webhook/worker nunca deben duplicar una acreditación.
- Estado de reserva transaccional: la acreditación y el cambio de estado en la misma transacción BD.

### Contrato de API
```
POST /api/reservations/{id}/comprobante
  → 202 Accepted  { status: "VALIDATING" }
  → 409 Conflict  { error: "COMPROBANTE_REUTILIZADO" }
  → 422 Unprocessable { error: "MONTO_NO_COINCIDE" | "FIRMA_INVALIDA" | "RECEPTOR_INCORRECTO" }
```

### Comprobante del estudiante: el archivo es obligatorio (ADR-022)

El checkout ya no acepta «solo el número de referencia». El flujo es:

```
1. POST /api/reservations/{id}/comprobante/file  (multipart, dev sin Blob)
   o subida directa al blob con categoría `comprobante` (prod)
   → { storagePath, fileName, contentType, sizeBytes }
2. POST /api/reservations/{id}/comprobante  { confirmationNumber, amountCrc, phone,
                                              comprobante: { storagePath, ... } }
```

Reglas:
- **Validar los metadatos reales** con `IFileStorage.GetInfoAsync` (tipo y tamaño), nunca
  los que declara el cliente.
- **Exigir que la ruta cuelgue del propio usuario** (`{studentId:N}/comprobante/`). Sin ese
  prefijo, conocer un pathname basta para adoptar el comprobante de otra persona
  (GOTCHA-037).
- En un bloque, el monto se valida contra el **total** del grupo y la referencia se escribe
  en todas las reservas de la transacción.
- El Admin lo descarga desde la cola de pagos (`GET /api/admin/payments/{id}/comprobante`);
  la descarga es autenticada (`fetch` + object URL, no `<a href>`, GOTCHA-028).

### Liquidación al tutor (giro de salida) — ADR-019

El dinero entra por SINPE del estudiante y **sale** por SINPE al tutor, en un lote:

```
1. El tutor pulsa «Completar sesión»  →  wallet_entries(+neto, TutorPayout)
   (neto = PriceCrc − comisión de booking_rules.platform_commission_percent)
2. Admin selecciona 1..N sesiones del MISMO tutor en /admin/liquidaciones
3. Sube el comprobante del giro (PDF/JPG/PNG ≤5 MB, categoría `comprobante`)
4. POST /api/admin/payouts  →  tutor_payout_batches (+items) + wallet_entries(−total, PayoutTransfer)
```

Reglas no negociables:
- **El total sale del ledger**, nunca de `Reservation.PriceCrc`: un cambio de tarifa o de
  comisión no puede alterar dinero ya devengado.
- **`AmountCrc` del comprobante == total calculado**; si no, 422 con `expectedAmountCrc`.
- **Una reserva solo se liquida una vez** (índice único en `tutor_payout_items`).
- **Número de confirmación único** por giro (idempotencia de la salida).
- Lote + líneas + débito en **una transacción** con `SELECT … FOR UPDATE` del usuario tutor.
- Un giro es **a un solo tutor** (`PAYOUT_MIXED_TUTORS`).

Códigos: `PAYOUT_EMPTY_SELECTION`, `PAYOUT_ALREADY_SETTLED`, `PAYOUT_MIXED_TUTORS`,
`PAYOUT_CONFIRMATION_REUSED`, `PAYOUT_AMOUNT_MISMATCH`, `PAYOUT_PROOF_INVALID`,
`PAYOUT_INSUFFICIENT_BALANCE`, `PAYOUT_RESERVATION_NOT_PAYOUTABLE`, `PAYOUT_TUTOR_WITHOUT_USER`.

## Anti-patrones
- Validar el comprobante solo en el frontend o confiar en la pantalla de la app bancaria del usuario.
- Aceptar capturas de pantalla sin validación de firma como prueba de pago.
- Duplicar acreditaciones por reintentos (sin idempotencia).
- Mover el dinero al tutor antes de concluir la sesión (rompe la garantía y la retención).
- Girar al tutor un monto distinto al que se acreditó en el ledger («ajustes» manuales sin asiento).
- Calcular el total de un giro sumando `PriceCrc` de las reservas en lugar del ledger.
- Loguear datos financieros completos del comprobante (PII/PCI): ofuscar en logs.

## Reglas del repo
- TDD **obligatorio** (test-first) en este dominio: cada regla de validación = al menos un test.
- Cambios en este flujo → skill `backend-testing` + plan de regresión.
- Auditoría funcional: registrar decisión (aprobado/rechazado y motivo) además del log técnico.

## Checklist final
- [ ] Validación íntegra en backend con FluentValidation + servicio dedicado
- [ ] Idempotencia por número de confirmación (constraint unique)
- [ ] Monto, moneda, receptor, firma y vigencia verificados
- [ ] El comprobante llega como archivo validado (metadatos reales + ruta del propio usuario)
- [ ] Estados de reserva transaccionales y trazables
- [ ] Tests first; regresión para cada bug de pago
- [ ] Si hay giro al tutor: total del ledger, comprobante validado, una reserva por lote y transacción
- [ ] `dotnet build && dotnet test` verde
