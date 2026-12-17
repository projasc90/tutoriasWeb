---
plan: 2026-12-16-checkout-instituciones-minimo
status: completed
---

# Plan de ejecución

1. **Checkout SINPE** (API + web): `SubmitComprobanteRequest.ConfirmationNumber` y
   `SinpeComprobanteDto.ConfirmationNumber` nullable; validador condicional (3–100 si viene);
   `ReservationService` normaliza vacío a `null` y omite la consulta de unicidad;
   `AdminPaymentDto` nullable. Web: etiqueta nueva, ayuda, sin `required`, sin validación en la
   página, «Sin número» en la cola admin.
2. **Multi-institución**:
   - `Tutor.Institutions` (`List<string>` → `text[]`), migración `AddTutorInstitutions`
     (add + backfill `ARRAY[university]` + drop índice/columna, rollback manual).
   - `InstitutionList` en Application: resolve/normalize/validate (1–5, 2–100, dedupe).
   - DTOs duales: parámetro `Institution` (primera) + propiedad `Institutions` (`init`).
   - Servicios y validadores del tutor; filtro `t.Institutions.Contains(...)`.
   - Web: tipos + `institutions` en payloads (envío dual), `InstitutionMultiSelect`, integración en
     perfil y onboarding, edición admin por comas, helper `lib/institutions.ts` para mostrar.
   - Filtro: nuevo título en `FilterSidebar`.
3. **Mínimo ₡7.000**: `CatalogsJson.PriceMinCrc` 7000 (+ normalización en `CatalogsService` de
   filas guardadas), espejos web/Flutter, `DEFAULT_FILTERS.priceMin`, clamp en `parseFilters` y en
   el input; tarifa mínima 7000 en `SubmitTutorApplicationValidator`, `UpdateTutorProfileValidator`,
   `AdminUpdateTutorValidator`, y UI web + Flutter.
4. **Tests**: `InstitutionListTests`, multi-institución en `TutorProfileServiceTests`, número
   opcional en `SinpeComprobanteValidatorTests` y `BookingValidationTests`, `CatalogsServiceTests`.
