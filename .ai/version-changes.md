---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 90
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.22.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.31.1 — 2026-12-06

- **fix(api):** `POST /api/reservations/block` devolvía 500 `INTERNAL_ERROR`
  (`docs/plans/2026-12-06-ef-execution-strategy/`, **ERR-BE-015** / **GOTCHA-055**).
  - **Causa:** `EnableRetryOnFailure(3)` (commit `2955085`) instala
    `NpgsqlRetryingExecutionStrategy`, que **rechaza** cualquier operación EF dentro
    de un `BeginTransactionAsync()` manual: `does not support user-initiated
    transactions`. Afectaba a los **seis** sitios con transacción explícita.
  - **fix(transacciones):** nuevo `Infrastructure/Persistence/ReliableTransaction`
    (`RunAsync`, `RunOnceAsync` con `verifySucceeded`, `RunAllowingRejectionAsync`
    para constraints). Aplicado a reservas (alta de bloque, comprobante, decisión,
    completar sesión), monedero, disponibilidad y giros.
  - **fix(checkout):** el débito del bloque ocurría **antes** de persistir las
    reservas y violaba la FK `Restrict`. Ahora se cobra dentro de la transacción,
    con el `reservation_id` real (`TryAddBlockAsync(..., afterInsert)` +
    `TryDebitInCurrentTransactionAsync`); desaparece la compensación muerta.
  - **fix(contrato):** `ReservationDto.Subject` no se mapeaba (llegaba `null`).
  - **test:** primeros tests de integración del repo (`EfTransactionStrategyTests`,
    8 casos) contra PostgreSQL; servicio `postgres` en `api-ci.yml` y
    `AURALEARN_TEST_POSTGRES` en local. Sin servidor se **omiten** con motivo.
- Testing gate: `dotnet build` 0 warnings · `dotnet test` **448/448** con Postgres
  (440 + 8) · verificación manual del flujo real (201/204/200).


## v0.31.0 — 2026-12-06

- **fix(api):** el filtro **Disponibilidad** del directorio no filtraba nada (el
  parámetro no existía en `TutorSearchCriteria`/`TutorSearchParams`). Nuevo
  `AvailabilityWindow` traduce «Hoy»/«Esta semana»/«Fines de semana» a una ventana
  UTC en hora de Costa Rica; `TutorRepository.SearchAsync` filtra con `EXISTS` sobre
  slots libres. El controller ahora invoca `TutorSearchCriteriaValidator` (estaba en
  DI sin usarse): `pageSize>50` y `availability` inválidos → 400.
- **fix(web):** sitemap paginado de 50 en 50 (pedía `pageSize=500` y el API lo
  rechazaba), paginación real del directorio con reset al cambiar filtros, y
  `/tutores/[id]` deja de pedir el tutor dos veces.
- **refactor(web):** se elimina el filtro **Nivel académico** (el dato no existe).
- **feat(web):** `/terminos`, `/privacidad` y `/ayuda` con metadata y `revalidate`,
  enlazadas desde footer, sitemap y CMS.
- **fix(web):** copy honesto: ya no promete pizarra, bitácora PDF, grabación,
  reembolso 100 % ni WhatsApp 24/7.
- **test:** `AvailabilityWindowTests` (12 casos) → **440/440**.

## v0.30.0 — 2026-12-06 · app 0.1.1

- **fix(api):** configuración crítica **fail-fast** fuera de Development (ADR-024):
  Vercel Blob, `Sinpe__ReceptorPhone` (publicaba `88888888`) y `Cors__Origins`.
- **feat(api):** `ApiExceptionHandler` con `{ error, traceId }`, rate limiting
  10 req/min en `/api/auth/*`, `UseForwardedHeaders`, `RequestContextMiddleware`,
  health JSON y `Kestrel:Limits` 6 MB.
- **fix(api):** `EnableRetryOnFailure(3)` + `CommandTimeout(30)` para Neon.
  ⚠️ Rompió las transacciones manuales → corregido en v0.31.1.
- **fix(web):** `lib/env.ts` + `check-env.mjs` en `prebuild`, 5 cabeceras de
  seguridad + CSP `Report-Only`, SEO completo y `/tutores[/id]` como server
  components con metadata.
- **feat(ci):** dependabot, CodeQL + gitleaks, smoke; runbook y matriz de secretos.
- **test:** `SinpeSettingsTests` (7) → 428/428.

## v0.29.0 — 2026-12-06 · app 0.1.0

- **feat(app):** app Flutter nativa (Android + iOS) para estudiantes y tutores
  (ADR-023): Riverpod + go_router + dio, login solo Google, búsqueda, detalle,
  motor de reserva (bloques 1–4 h), checkout SINPE con polling, monedero y
  sesiones/disponibilidad/ganancias del tutor.
- **feat(api):** `GET /api/catalogs` anónimo sobre `platform_catalogs` (JSON), con
  fallback a `CatalogsJson.Defaults`; migración `AddPlatformCatalogs`.
- **feat(web):** `lib/catalogs.ts` + `use-catalogs.ts` con fallback local.
- **test:** 7 tests de catálogos (**420/420**) y 49 de Flutter.

> v0.28.0 y anteriores en `.ai/archive/version-changes-historico.md`.
