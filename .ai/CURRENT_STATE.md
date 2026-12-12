---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-12 · **web:** 0.42.0 · **app:** 0.1.1 · **api:** .NET 10 (518 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 518 tests (8 omitidos sin `AURALEARN_TEST_POSTGRES`). **Pizarra: backend completo** — salas, cierre y purga diaria; RTDB con reglas verificadas en producción. |
| `web/` | Activo. 38 rutas. **Pizarra completa**: lápiz, goma, formas, texto, historial y descarga PNG. |
| `app/` | Activo. 49 tests. Pendiente: alinear checkout con `/api/sinpe-account`, exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.42.0 — 2026-12-12)

- **El Gestor de Disponibilidad marca los cupos reservados.** Cada franja muestra
  `X de Y libres` + `K ocupados` (hora y alumno) y la cabecera calcula la ocupación
  real en vez de `0%` fijo. Dato real, sin endpoint nuevo: cruce en cliente con
  `GET /api/reservations/tutor-sessions` vía `web/lib/availability-occupancy.ts`.
- La matriz es **semanal recurrente** y las reservas son fechas concretas, así que
  se agrega con una **ventana móvil de 7 días** (cada `weekday` una sola vez).
- Ocupado = `PendingPayment` + `Confirmed` (espejo de `SlotBlockingStates`). Avisos
  para error de carga y para reservas activas fuera de las franjas publicadas.

## Anterior (0.41.0 — 2026-12-10)

Pizarra completa: lápiz, goma, formas y texto (GOTCHA-086/087). **0.40.0:**
cancelación del tutor con justificación y reembolso íntegro. **0.39.0:** pizarra
guardable y descargable. Detalle en `version-changes.md`.

## Pendientes inmediatos

1. **Pizarra — Fase 3**: dos participantes reales (formas, goma cruzada, cierre brusco).
2. **App Flutter**: `checkout_screen.dart` sigue con `88888888` y `AURALEARN-TUTORIA`;
   `booking-engine` y `lib/time.ts` siguen en `America/Costa_Rica`.
3. **`/tutores` es dinámica** (lee `searchParams`): revisar impacto en Vercel.
4. **`/checkout/<id>`**: crear reserva y capturar con `scripts/capture.mjs`.
5. Despliegue real: env de ambos proyectos Vercel + job `migrate` + `scripts/smoke.sh`;
   email transaccional de confirmación; Firebase móvil (`google-services.json`).
6. CSP: endurecer `Report-Only` (en `/meet` ya va enforzada) · editor de catálogos
   en `/admin/configuracion` · guard server-side (ADR pendiente).

## Reglas vivas (el catálogo completo está en `CONVENTIONS.md`)

- Negocio y validación viven en `api/`; los clientes solo presentan. El contrato de
  error es `{ error }` (+ `traceId` en 500), **nunca** `ProblemDetails`.
- Config editable por Admin = **fila singleton en BD** + validador explícito; la
  configuración crítica es **fail-fast** (no arrancar > servir datos incorrectos).
  Nada de catálogos hardcodeados: usar `/api/catalogs`.
- DTO de entrada: `sealed class` con `{ get; init; }` e identificadores `string?`
  normalizados — un record posicional no enlaza por nombre (GOTCHA-078).
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, no pasan en silencio.