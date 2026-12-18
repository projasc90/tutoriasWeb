---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-18 · **web:** 0.49.1 · **app:** 0.1.2 · **api:** .NET 10 (606 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 606 tests (10 omitidos sin `AURALEARN_TEST_POSTGRES`). Multi-institución (`tutors.institutions`) y comprobante sin número opcional. |
| `web/` | Activo. Directorio sin RSC por tecla (`history.replaceState`), `/tutores/[id]` dedup de `fetchTutor`, filtro de institución y piso ₡7.000. |
| `app/` | Activo. 49 tests. **Desalineada**: sin cargo de servicio, perfil de estudiante ni multi-institución (API compatible). |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.49.0 — 2026-12-16)
**Checkout SINPE, múltiples instituciones y mínimo ₡7.000.**
- Checkout: etiqueta «Número de teléfono de quien envía» y número de comprobante opcional.
- Tutores: hasta 5 centros educativos (`tutors.institutions text[]`); el filtro por institución
  encuentra al tutor en cualquiera. `institution` (primera) se conserva para la app Flutter.
- Filtro de precio y tarifa mínima del tutor en **₡7.000** (catálogo, defaults, validadores y UI).
- Tests backend **606** (10 omitidos): `InstitutionListTests` + casos de comprobante opcional.

## Anterior (0.48.0 — 2026-12-14)
Perfil del estudiante `/estudiante/perfil` (`users.phone`, `PATCH /api/auth/me`), calificación
real del hero (`GET /api/landing/rating` + toggle `showRating`) y CI con `next typegen`.

## Anterior (0.47.0 — 2026-12-13)
Teléfono SINPE del tutor (`tutors.phone`), visible al girar y en reservas pagadas.

## Pendientes inmediatos
1. **App Flutter**: cargo de servicio, perfil de estudiante y multi-institución.
2. **Pizarra — Fase 3**: dos participantes reales (formas, goma cruzada, cierre brusco).
3. **`/checkout/<id>`**: crear reserva y capturar con `scripts/capture.mjs`.
4. Despliegue real: env de ambos Vercel + `migrate` + `scripts/smoke.sh`; email de
   confirmación; Firebase móvil (`google-services.json`).
5. CSP: endurecer `Report-Only` · editor de catálogos · guard server-side (ADR).

## Reglas vivas (el catálogo completo está en `CONVENTIONS.md`)

- Negocio y validación viven en `api/`; los clientes solo presentan. Error: `{ error }`
  (+ `traceId` en 500), **nunca** `ProblemDetails`.
- Config editable por Admin = **fila singleton en BD** + validador explícito;
  fail-fast en lo crítico. Catálogos vía `/api/catalogs`, nunca hardcodeados.
- DTO de entrada: `sealed class` con `{ get; init; }` e identificadores `string?`
  normalizados — un record posicional no enlaza por nombre (GOTCHA-078).
- DTO aditivo = **propiedad `{ get; init; }`**, nunca parámetro posicional (GOTCHA-038).
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, no pasan en silencio.