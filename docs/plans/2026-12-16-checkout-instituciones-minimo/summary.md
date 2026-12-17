---
plan: 2026-12-16-checkout-instituciones-minimo
status: completed
version: 0.49.0
---

# Resumen — Checkout SINPE, múltiples instituciones y mínimo ₡7.000

## Entregado

1. **Checkout SINPE**: etiqueta «Número de teléfono de quien envía» y número de comprobante
   opcional de punta a punta (web + API). En la cola del Admin, si no hay número se muestra
   «Sin número».
2. **Multi-institución**: los tutores declaran hasta 5 centros (alta, perfil, panel Admin);
   la búsqueda por institución encuentra al tutor en cualquiera de sus centros.
3. **Filtro**: «¿De dónde prefieres que el tutor sea egresado?» con «Todas» como sin filtro.
4. **Mínimo ₡7.000**: piso del filtro de precio (catálogo + defaults + parser) y tarifa mínima
   por hora del tutor en validadores, web y Flutter.

## Archivos tocados

- **Domain/Infra**: `Tutor.Institutions`, `AuraLearnDbContext` (mapeo + seeds + índice), micro
  `InstitutionList`, migración `20261216201406_AddTutorInstitutions` (+ rollback), `TutorRepository`.
- **Application/Api**: DTOs de tutor y aplicación (`Institution` + `Institutions`), servicios y
  validadores, `ReservationService`/`SinpeComprobanteValidator`/`AdminPaymentsController`
  (comprobante opcional), `CatalogsJson`/`CatalogsService` (piso 7000).
- **Web**: `PaymentMethodCard`, `checkout/[id]`, `order-summary` no tocado; tipos y `api.ts`;
  `InstitutionMultiSelect`, `lib/institutions.ts`, perfil, onboarding, admin dialog; presentación
  en detalle/header/card/checkout/metadata/application-card; filtro y piso de precio.
- **Flutter**: mínimo de tarifa y defaults de `priceMinCrc` + test de contrato.
- **Tests**: `InstitutionListTests`, casos nuevos en `TutorProfileServiceTests`,
  `SinpeComprobanteValidatorTests`, `BookingValidationTests`, `CatalogsServiceTests`.

## Decisiones clave

- El API conserva `institution` (primera) y acepta el payload heredado: la app Flutter sigue
  funcionando sin cambios de contrato (guardar desde la app deja una sola institución: deuda).
- El comprobante «sin número» no participa en la idempotencia (`GetByConfirmationNumberAsync`).
- El piso de precio se normaliza al leer la fila de catálogos (no requiere migración de datos).

## Deuda asumida

- App Flutter: sin multi-institución ni comprobante opcional (decisión del usuario).
- Tutores existentes con tarifa < ₡7.000 no se migran; al editar su perfil deben subirla.
- `has-pending-model-changes` sigue reportando el drift conocido de seeds (ADR-012).
