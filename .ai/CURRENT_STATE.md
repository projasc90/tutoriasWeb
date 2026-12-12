---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-12 · **web:** 0.44.0 · **app:** 0.1.1 · **api:** .NET 10 (518 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 518 tests (8 omitidos sin `AURALEARN_TEST_POSTGRES`). **Pizarra: backend completo** — salas, cierre y purga diaria; RTDB con reglas verificadas en producción. |
| `web/` | Activo. 38 rutas. **Pizarra completa**: lápiz, goma, formas, texto, historial y descarga PNG. |
| `app/` | Activo. 49 tests. Pendiente: alinear checkout con `/api/sinpe-account`, exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.44.0 — 2026-12-12)
**Paleta de matemáticas con riel vertical y tamaño previo.**
- **Riel de iconos + un panel a la vez** (antes las cuatro secciones estaban apiladas y
  no cabían en el panel lateral). Clic fuera o `Escape` cierra.
- **Tamaño S/M/L antes de colocar**, compartido por la estampa y el texto escrito a mano.
  Redimensionar lo ya colocado queda fuera: el log es append-only (GOTCHA-090).

## Anterior (0.43.0 — 2026-12-12)
**Texto escribible** (GOTCHA-088) y **raíz cuadrada dibujada**. Detalle en
`version-changes.md`.

## Anterior (0.42.0 — 2026-12-12)
**El Gestor de Disponibilidad marca los cupos reservados** (ventana de 7 días).

## Anterior (0.41.0 — 2026-12-10)

Pizarra completa: lápiz, goma, formas y texto (GOTCHA-086/087). **0.40.0:**
cancelación del tutor con justificación y reembolso íntegro. **0.39.0:** pizarra
guardable y descargable. Detalle en `version-changes.md`.

## Pendientes inmediatos
1. **Pizarra — Fase 3**: dos participantes reales (formas, goma cruzada, cierre brusco).
2. **App Flutter**: `checkout_screen.dart` con `88888888`; zona horaria fija en
   `booking-engine` y `lib/time.ts`.
3. **`/tutores` es dinámica** (lee `searchParams`): revisar impacto en Vercel.
4. **`/checkout/<id>`**: crear reserva y capturar con `scripts/capture.mjs`.
5. Despliegue real: env de ambos Vercel + `migrate` + `scripts/smoke.sh`; email de
   confirmación; Firebase móvil (`google-services.json`).
6. CSP: endurecer `Report-Only` · editor de catálogos · guard server-side (ADR).

## Reglas vivas (el catálogo completo está en `CONVENTIONS.md`)

- Negocio y validación viven en `api/`; los clientes solo presentan. Error: `{ error }`
  (+ `traceId` en 500), **nunca** `ProblemDetails`.
- Config editable por Admin = **fila singleton en BD** + validador explícito;
  fail-fast en lo crítico. Catálogos vía `/api/catalogs`, nunca hardcodeados.
- DTO de entrada: `sealed class` con `{ get; init; }` e identificadores `string?`
  normalizados — un record posicional no enlaza por nombre (GOTCHA-078).
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, no pasan en silencio.