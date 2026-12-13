---
plan: 2026-12-12-platform-service-fee
status: in-progress
version: 0.45.0
---

# Plan — Icono de porcentaje + cargo de servicio de la plataforma

## Fase 1 — Icono «porcentaje» en el selector de contenido

1. `web/lib/landing/icons.ts` → `LANDING_ICON_OPTIONS`: `{ value: "percent", label: "Porcentaje" }`
   en el grupo *Pago / agenda / acción*. Aparece en los 7 selectores (`IconPicker` pinta desde
   el array).
2. `api/AuraLearn.Application/Dto/LandingContentOptions.cs` → `Icons`: `"percent"`.
   Sin esto el `PUT /api/admin/landing` responde `LANDING_CONTENT_INVALID_ICON`.

## Fase 2 — Backend

3. `BookingRules`: `PlatformFeeCrc` (`int?`) y `PlatformFeeDescription` (`string?`); en
   `AuraLearnDbContext` como `platform_fee_crc` y `platform_fee_description varchar(120)`;
   seed en `null` (sin cargo).
4. `BookingRulesDto` / `UpdateBookingRulesRequest`: propiedades `init` (no posicionales, para
   no romper construcciones existentes). `BookingRulesDefaults`: texto por defecto del cargo,
   monto máximo (₡100 000) y longitud máxima (120). Errores `BOOKING_RULES_INVALID_FEE` y
   `BOOKING_RULES_INVALID_FEE_DESCRIPTION`.
5. `UpdateBookingRulesValidator`: rango `0..100000`; descripción ≤120 y **obligatoria con
   monto**. `BookingRulesService`: normaliza (monto `null` o `0` ⇒ ambos `null`), recorta
   espacios, mapea al DTO y a los códigos de error.
6. `Reservation.PlatformFeeCrc` (NOT NULL, default 0) = **snapshot** del cargo al reservar.
   `ReservationDto`: `PlatformFeeCrc` + `TotalCrc` derivado. `BookingGroupDto`: `PlatformFeeCrc`
   + `SubtotalCrc` derivado. `AdminPaymentDto`: `PlatformFeeCrc`.
7. `ReservationService`:
   - `CreateAsync`: cargo desde las reglas, guardado en la reserva, `PaymentInfo.AmountCrc` y
     débito del monedero con `PriceCrc + PlatformFeeCrc`.
   - `CreateBlockAsync`: el cargo va **solo en la primera reserva** del grupo, para que
     `Sum(PriceCrc + PlatformFeeCrc)` no lo multiplique; el total del bloque y el débito usan
     esa suma.
   - `SubmitComprobanteAsync`: monto esperado del comprobante = suma de ambos campos.
   - `GetByIdAsync`: `BookingGroupDto.TotalCrc` suma ambos campos.
   - **Sin cambios** en `CompleteAsync`/`CalculateNetPayout` (la comisión % sigue mirando solo
     `PriceCrc`) ni en las cancelaciones (el crédito sigue siendo `PriceCrc`).
8. Migración `AddPlatformServiceFee`: tres columnas, `Down()` y bloque `// ROLLBACK MANUAL`.
   Se descarta el drift conocido de `tutors` que propone el scaffolding (ADR-012).
9. Informe: `IPlatformRevenueRepository` (dos consultas: cargos por `confirmed_at` y
   comisiones por `wallet_entries` del neto), `PlatformRevenueService` (agrega, pagina, agrupa
   por mes en hora CR y por tutor) y `AdminRevenueController` → `GET /api/admin/revenue`.
   Rango por defecto: últimos 6 meses; máximo 3 años (422 `REVENUE_INVALID_RANGE`).

## Fase 3 — Web admin

10. `web/lib/api.ts`: campos del cargo en `BookingRules`/`BookingRulesInput`/defaults, dos
    códigos 422, `platformFeeCrc`/`totalCrc` en `Reservation`, `platformFeeCrc`/`subtotalCrc` en
    `BookingGroup`, `platformFeeCrc` en `AdminPayment` y `fetchPlatformRevenue`.
11. `booking-rules-form.tsx`: fila del cargo en `CAMPOS` (₡0-100 000, icono `percent`) y campo de
    texto de la descripción, visible solo con monto, obligatorio (validación espejo).
12. `/admin/ingresos`: totales, movimientos paginados, serie mensual y totales por tutor;
    hook `use-platform-revenue.ts`; enlace «Ingresos» en `AdminSubnav`. `/admin/pagos` muestra
    el cargo del comprobante.

## Fase 4 — Web estudiante

13. `booking-engine.tsx`: subtotal + fila del cargo (solo si > 0) + total; el chequeo de saldo
    del monedero compara con el total.
14. `order-summary.tsx`: fila dinámica con la descripción de la regla en lugar de «GRATIS» y
    «Total a Pagar» = sesiones + cargo.
15. `checkout/[id]/page.tsx`: `expectedAmount` desde `totalCrc`/`group.totalCrc`, desglose
    `subtotalCrc`/`platformFeeCrc` y `amountCrc` del comprobante con el total.

## Riesgos aceptados

- **Flutter queda desalineado**: `checkout_screen.dart` cobra el monto correcto (usa
  `paymentInfo.amountCrc`), pero `booking_sheet.dart` sigue mostrando solo el precio del tutor,
  así que el estudiante ve un total menor antes de llegar al checkout. Se corrige en una
  entrega de la app.
- **Reservas sueltas + bloque**: el cargo vive en una fila concreta; sumar `PriceCrc` en un
  futuro reporte sin sumar `PlatformFeeCrc` subestimaría el ingreso. El DTO expone `TotalCrc`
  para que nadie tenga que hacer la suma a mano.
- **Comprobante exacto**: el estudiante debe transferir precio + cargo al colón; el validador
  no tiene tolerancia (comportamiento previo).
