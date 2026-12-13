---
plan: 2026-12-12-platform-service-fee
status: completed
version: 0.45.0
---

# Verificación — Icono de porcentaje + cargo de servicio de la plataforma

## Gates ejecutados

| Gate | Comando | Resultado |
|---|---|---|
| Backend build | `cd api && dotnet build` | ✅ 0 errores (12 warning NU1902/NU1903 previos) |
| Backend tests | `cd api && dotnet test` | ✅ **541 superados**, 8 omitidos (sin `AURALEARN_TEST_POSTGRES`), **549 total** |
| Migración | `dotnet ef database update` | ✅ aplicada en `auralearn_dev` |
| Web tipos | `cd web && npx tsc --noEmit` | ✅ limpio |
| Web lint | `cd web && npm run lint` | ✅ 0 errores, 8 warnings previos |
| Web build | `npx next build --webpack` con URL pública simulada | ✅ **39 rutas** (nueva `/admin/ingresos`) |

## Smoke real contra el API local

| Caso | Resultado |
|---|---|
| `GET /api/booking-rules` | 200 con `platformFeeCrc` y `platformFeeDescription` en el contrato |
| `PUT` con monto 500 + descripción | 200; la fila persiste ambos campos |
| `PUT` con monto 500 y descripción `"   "` | **422 `BOOKING_RULES_INVALID_FEE_DESCRIPTION`** |
| `GET /api/admin/revenue?from=2026-06-01&to=2026-12-12` | 200 con totales, `items`, `months`, `tutors` |
| `PUT` restaurando `null` | 200; el cargo desaparece del contrato |

Estado del entorno de smoke revertido: usuario temporal borrado y reglas devueltas a
«sin cargo».

## Tests nuevos

- `BookingRulesServiceTests` (+6): lectura del cargo, persistencia con `trim`, descripción
  obligatoria (null y en blanco), rango máximo, normalización de `0` → sin definir.
- `ReservationServiceTests` (+4): cargo congelado y sumado al `PaymentInfo`, sin cargo,
  débito del monedero con el total y reembolso por cancelación sin el cargo.
- `BookingValidationTests` (+2): el comprobante se acepta con el total y se rechaza si falta
  el cargo.
- `ReservationBlockTests` (+1): el cargo se cobra **una sola vez** (29500 = 2 × 14500 + 500).
- `PlatformRevenueTests` (nuevo, 10): totales por origen, ventas sin doble conteo, mes en
  hora de Costa Rica, agrupación por tutor, paginación, rangos inválidos y ventana UTC.

## Pendiente de verificación manual (no automatizable aquí)

1. `/admin/configuracion` con cargo 500: aparece el campo de descripción y bloquea el guardado
   sin texto.
2. `/tutores/<id>` con la regla definida: «Subtotal → cargo → Total a pagar» y aviso de
   monedero comparando con el total.
3. `/checkout/<id>`: el botón anuncia el total con cargo y el comprobante se valida contra ese
   monto.
4. `/admin/ingresos` tras completar una sesión: la comisión % aparece al día del cierre y el
   cargo al día del pago.
