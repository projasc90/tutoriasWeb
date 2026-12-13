---
plan: 2026-12-12-platform-service-fee
status: completed
version: 0.45.0
---

# Resumen — Icono de porcentaje + cargo de servicio de la plataforma

## Qué se entregó

1. **Icono `percent`** disponible en todos los selectores de iconos del CMS de contenido
   (hero, pie, instituciones, pilares, disciplinas, pasos y ventajas de `/postular`).
2. **Cargo de servicio** configurable en las reglas de reserva: monto en colones + descripción
   corta. Sin monto no aparece en ninguna parte; con monto se suma **una sola vez por compra**
   al total del estudiante en la página del tutor y en el checkout, y queda congelado en la
   reserva para que editarlo después no altere el pasado.
3. **Informe `/admin/ingresos`**: cargos fijos y comisiones porcentuales del rango elegido, con
   movimientos paginados, serie mensual y totales por tutor.

## Modelo de dinero (para no confundir los dos conceptos)

| Concepto | Quién paga | Cuándo | Dónde |
|---|---|---|---|
| Comisión % (`platform_commission_percent`) | El tutor (retención) | Al completar la sesión | `wallet_entries` `TutorPayout` |
| Cargo fijo (`platform_fee_crc`) | El estudiante | Al confirmar el pago | `reservations.platform_fee_crc` |

El total que ve y paga el estudiante es `PriceCrc + PlatformFeeCrc`; el neto del tutor sigue
siendo `PriceCrc − comisión %`. Ninguna cancelación devuelve el cargo.

## Decisiones clave

- **Una vez por compra**: el cargo se persiste solo en la primera reserva del grupo, de modo que
  sumar filas nunca lo duplica.
- **Snapshot**: la columna nueva es NOT NULL con default 0; todas las reservas anteriores
  quedaron «sin cargo», que es su verdad histórica.
- **Descripción obligatoria con monto** y `0` normalizado a `null`: evita una fila «₡0» en el
  checkout.
- **El informe no recalcula**: la comisión sale de la diferencia entre el precio y el neto ya
  acreditado.

## Archivos tocados (por capa)

- **Domain**: `BookingRules`, `Reservation`.
- **Application**: `BookingRulesDto`, `ReservationDto` (`TotalCrc`, `BookingGroupDto`),
  `BookingRulesService`, `ReservationService`, `PlatformRevenueService` (nuevo),
  `IPlatformRevenueRepository` (nuevo), `PlatformRevenueDto` (nuevo),
  `LandingContentOptions`.
- **Infrastructure**: `AuraLearnDbContext` (config + seed), `PlatformRevenueRepository`
  (nuevo), migración `20261213014922_AddPlatformServiceFee`.
- **Api**: `AdminRevenueController` (nuevo), `AdminPaymentsController`, `Program.cs`.
- **Web**: `lib/api.ts`, `lib/landing/icons.ts`, `booking-rules-form`, `admin-subnav`,
  `app/admin/ingresos` (nuevo) + hook, `app/admin/pagos`, `booking-engine`, `order-summary`,
  `app/checkout/[id]`.
- **Tests**: 5 archivos (23 casos nuevos).

## Deuda asumida

- **Flutter no muestra el cargo** en `booking_sheet.dart` (el checkout sí cobra el monto
  correcto). Es la única entrega pendiente de esta funcionalidad.
- El cargo no se descuenta ni se reembolsa en cancelaciones: si el negocio decide devolverlo,
  hay que tocar `CancelAsync` y `CancelByTutorAsync` y el informe.
- `/estudiante/reservas` sigue mostrando el precio unitario, no el total con cargo.
