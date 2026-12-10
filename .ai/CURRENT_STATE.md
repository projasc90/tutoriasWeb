---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-09 · **web:** 0.38.1 · **app:** 0.1.1 · **api:** .NET 10 (506 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 506 tests (8 omitidos sin `AURALEARN_TEST_POSTGRES`). **Pizarra: backend completo** — salas, cierre y purga diaria; RTDB con reglas verificadas en producción. |
| `web/` | Activo. 38 rutas (`/meet/mainstage`, `/meet/sidepanel`). **Pizarra: canvas colaborativo** sobre RTDB desde el panel de Meet. |
| `app/` | Activo. 49 tests. Pendiente: alinear checkout con `/api/sinpe-account`, exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.38.1 — 2026-12-09)

**Pizarra con herramientas y ajustada a la ventana de Meet; falta la prueba con dos.**

- **Modelo de escena** (`web/lib/whiteboard-scene.ts`): el canvas es una proyección
  del log, no un acumulador de píxeles. Habilita goma, deshacer y resize;
  `hide`/`show` son aditivos y convergen sin estado mutable compartido.
- **Sin scroll en el iframe**: `h-dvh overflow-hidden` en `/meet`, `min-h-0` en cada
  eslabón flex y canvas `absolute inset-0 block`. **GOTCHA-083.**
- Goma colaborativa, deshacer/rehacer propios, color, grosor y opacidad. Sin cambios
  en `api/` ni en las reglas de RTDB.
- Anterior: dibujo bloqueado por `uid` nulo (**GOTCHA-080**), purga diaria con
  `CRON_SECRET`, persistencia diagnosticable (**GOTCHA-079**).

**Anterior (0.36.x):** Fase 0 ✅ en Meet, Fases 1-2 y el fix del 400 (dos causas).

## Pendientes inmediatos

1. **Pizarra — Fase 3**: dos participantes reales (trazo cruzado, limpiar, reapertura
   del panel y cierre brusco).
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
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, nunca pasan en silencio.