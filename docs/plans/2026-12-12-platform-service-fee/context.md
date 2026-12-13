---
plan: 2026-12-12-platform-service-fee
status: in-progress
version: 0.45.0
---

# Contexto — Icono de porcentaje + cargo de servicio de la plataforma

## Solicitud original

1. En los iconos que se seleccionan de contenido, agregar también el de **porcentaje**.
2. En las **reglas de reserva**, agregar el campo para **comisión de la plataforma**: un
   monto y una pequeña descripción. Si se deja vacío **no debe aparecer** en la página de
   reserva ni en el checkout; si se llena, **se suma al pago final** y ese dinero es de la
   plataforma.
3. El **Admin** debe poder consultar todos los pagos recibidos por porcentajes y comisiones
   para llevar el control.

## Decisiones acordadas con el usuario

| Pregunta | Respuesta |
|---|---|
| ¿El monto fijo se cobra por compra o por sesión? | **Una vez por compra** (un bloque de 3 h lo paga una vez) |
| ¿También en la app Flutter? | **Solo web ahora**; la app queda para una entrega posterior |
| ¿Dónde se consulta el informe? | **Página nueva `/admin/ingresos`** |
| ¿Se devuelve el cargo al cancelar? | **No**: el crédito al monedero sigue siendo solo el precio del tutor |
| ¿Descripción obligatoria? | **Sí cuando hay monto** (422 `BOOKING_RULES_INVALID_FEE_DESCRIPTION`) |

## Aclaración de nombres (importante)

El sistema ya tenía **una comisión** (`booking_rules.platform_commission_percent`, 0-50 %,
default 10) que se **descuenta del pago al tutor** al completar la sesión. La solicitud pide
otra cosa: un **cargo fijo** que se **suma al total que paga el estudiante**. Conviven:

| Concepto | Quién lo paga | Cuándo se reconoce | Dónde vive |
|---|---|---|---|
| Comisión % (existente) | El tutor (se le retiene) | Al completar la sesión | `wallet_entries` (`TutorPayout`) |
| Cargo fijo (nuevo) | El estudiante (se le suma) | Al confirmar el pago | `reservations.platform_fee_crc` |

## Hallazgos del código previo

- El precio del estudiante era **exclusivamente** `Tutor.PriceCrc × nº de sesiones`:
  `booking-engine.tsx` calculaba el subtotal, el checkout lo repetía en `OrderSummary` y el
  comprobante se validaba contra ese mismo monto.
- `OrderSummary` afirmaba «Tarifa de servicio y plataforma: **GRATIS**»: una fila fija en el
  JSX que ahora depende de una regla.
- `BookingRules` es una **fila singleton** con propiedades opcionales: el patrón ya soporta
  «campo nuevo opcional sin migración de datos» (el valor queda `null` = sin definir).
- Ninguna reserva guardaba el cargo: si se añadía solo a las reglas, cambiar el monto
  reescribiría el pasado. De ahí la columna de snapshot.
- Los iconos del CMS son una **lista cerrada duplicada** (TS + whitelist C#): añadir uno
  exige tocar las dos o el `PUT` del contenido devuelve `LANDING_CONTENT_INVALID_ICON`.
- `AdminPaymentDto` no exponía la comisión ni el cargo, y no existía ningún endpoint de
  ingresos de la plataforma (solo la cola de pagos y las liquidaciones).
