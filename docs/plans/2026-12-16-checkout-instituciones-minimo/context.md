---
plan: 2026-12-16-checkout-instituciones-minimo
status: completed
---

# Contexto — Checkout SINPE, múltiples instituciones y mínimo ₡7.000

## Solicitud

1. Checkout SINPE: cambiar el título «Número de Teléfono Emisor» a «Número de teléfono de quien
   envía» y hacer **opcional** el número de comprobante.
2. Los tutores pueden declarar **más de un centro educativo**.
3. Filtro del directorio: cambiar «Institución» por «¿De dónde prefieres que el tutor sea
   egresado?».
4. El **monto mínimo** debe ser **₡7.000**, no ₡0.

## Decisiones confirmadas con el usuario

- Multi-institución: **solo web**; el API mantiene `institution` (primera) y acepta el payload
  heredado para compatibilidad con la app Flutter. Máximo **5** centros, mínimo 1, sin duplicados.
- ₡7.000 aplica al **piso/filtro del directorio** y a la **tarifa mínima por hora del tutor**
  (alta, perfil y panel Admin), con la alineación mínima de Flutter.
- Checkout: cambios **solo web** (etiqueta + número opcional); el API acepta vacío/null.
- La opción sin filtro de institución sigue llamándose «Todas».

## Diagnóstico

- El número de comprobante era obligatorio en `PaymentMethodCard` (`required` + validación en
  `checkout/[id]/page.tsx`), en `SinpeComprobanteValidator` (`NotEmpty`) y participaba en la
  idempotencia (`GetByConfirmationNumberAsync`). La evidencia real del pago es el archivo; el
  número pasa a ser informativo.
- `Tutor.Institution` era una columna única (`university varchar(100)`) con índice compuesto
  `(university, rating)`; `Subjects` es el precedente de `text[]` en la misma tabla.
- El piso de precio vivía en `platform_catalogs.priceMinCrc` (fila singleton JSON, default 0),
  con espejos en `web/lib/catalogs.ts`, `app/.../platform_catalogs.dart` y
  `DEFAULT_FILTERS.priceMin`; la tarifa mínima del tutor era ₡1.000 en tres validadores.
