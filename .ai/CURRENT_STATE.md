---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-12 · **web:** 0.43.0 · **app:** 0.1.1 · **api:** .NET 10 (518 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 518 tests (8 omitidos sin `AURALEARN_TEST_POSTGRES`). **Pizarra: backend completo** — salas, cierre y purga diaria; RTDB con reglas verificadas en producción. |
| `web/` | Activo. 38 rutas. **Pizarra completa**: lápiz, goma, formas, texto, historial y descarga PNG. |
| `app/` | Activo. 49 tests. Pendiente: alinear checkout con `/api/sinpe-account`, exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.43.0 — 2026-12-12)

**El texto de la pizarra ya se puede escribir; paleta de matemáticas.**
- **El texto no funcionaba**: la acción por defecto del `pointerdown` movía el foco
  tras montar el `<input autoFocus>` y `onBlur` confirmaba vacío → `preventDefault()`
  + guarda contra el doble commit. **GOTCHA-088.**
- **Paleta flotante a la izquierda** (operadores, cálculo, griegas, plantillas): clic
  en el símbolo → clic en el lienzo, armado hasta `Escape`.
- **Raíz cuadrada dibujada** (gancho + barra) como `kind: "sqrt"`, sin cambios en
  `api/`. **GOTCHA-089** (añadirla también a `SHAPE_TOOLS`).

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