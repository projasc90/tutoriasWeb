# Resumen — Plataforma mono-moneda (₡ CRC) + SINPE Móvil único

**Fecha:** 2026-12-01 · **Versión:** 0.17.0 → **0.18.0** · **ADR:** ADR-014

## Qué se pidió

> «Se debe configurar solo para colones, y solo SINPE Móvil por el momento».

## Qué cambió

| Archivo | Cambio |
|---------|--------|
| `web/lib/payments.ts` | **Nuevo.** `PLATFORM_CURRENCY`, `PLATFORM_CURRENCY_SYMBOL`, `ENABLED_PAYMENT_METHODS = ["sinpe"]`, `PaymentMethod`, `PAYMENT_METHOD_LABELS`, `CRC_PER_USD`, `crcToUsdReference()` |
| `web/components/landing/site-header.tsx` | Renombrado desde `currency-toggle.tsx`; fuera `CurrencyToggle`, fuera `IconBadge`/`MiniTrustBadge`/`StarGlyph` |
| `web/app/**` (13 archivos) | Imports `@/components/landing/currency-toggle` → `site-header` |
| `web/components/checkout/payment-method-card.tsx` | Sin tabs ni bloques Tarjeta/IBAN; una sola tarjeta SINPE con «Único método disponible» |
| `web/components/tutor/profile/profile-form.tsx` | `÷520` → `crcToUsdReference()`; fuera el hint `≈ $X USD` |
| `web/components/onboarding/{step-subjects,step-review,onboarding-wizard}.tsx` | Idem: sin `÷520`, sin textos en dólares |
| `web/app/tutores/page.tsx`, `web/components/landing/mentors.tsx`, `web/components/admin/application-card.tsx` | Fuera `~$X` de la tarifa |
| `web/components/tutor/{subject-cards,booking-engine}.tsx` | Fuera prop `priceUsd`; «Visa / Mastercard» e «IBAN» → solo SINPE Móvil |
| `web/components/checkout/order-summary.tsx` | Fuera prop `priceUsd` y «Tipo de cambio ref» |
| `web/app/{tutores/[id],checkout/[id]}/page.tsx`, `web/app/layout.tsx` | Fuera props `priceUsd` y comentarios con `$` |
| `web/components/landing/{rigor,steps,footer,tutor-cta}.tsx`, `web/app/postular/page.tsx`, `web/components/tutor/availability/*` | Copy solo colones + SINPE Móvil |
| `README.md`, `Instrucciones.md`, `.ai/CONTEXT_INDEX.md`, `.ai/PROJECT_MAP.md`, `.github/skills/sinpe-payments/SKILL.md` | Alineados con la decisión |
| `.ai/ADR_LOG.md`, `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`, `.ai/version-changes.md` | Cierre de contexto |

## Qué **no** cambió (deliberado)

- **Backend y contrato:** `Tutor.PriceUsd`, los 3 DTOs, los servicios, los tests y la
  columna `tutors.price_usd` siguen igual. El frontend **sigue enviando** `priceUsd`
  (2–96, dentro del `1..100` que valida el API), pero **no lo muestra**.
- `api/**` completo, migraciones, `Sinpe:ReceptorPhone`.

## Deuda técnica declarada

1. **`PriceUsd` sin consumidor visible.** Para retirarlo del contrato hay que tocar
   entidad, 3 DTOs, 2 servicios, tests y añadir migración. `crcToUsdReference()` es
   hoy la única pieza que depende de él.
2. **Habilitar tarjeta/IBAN** exige añadir el valor a `ENABLED_PAYMENT_METHODS` y
   reintroducir el selector en `PaymentMethodCard` (el diseño del cambio lo permite).

## Evidencia

`npm run lint` 0 errores · `tsc --noEmit` limpio · `npm run build` OK (22 rutas).
Detalle en [verification.md](./verification.md).
