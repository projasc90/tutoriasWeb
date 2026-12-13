---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-13 · **web:** 0.46.0 · **app:** 0.1.1 · **api:** .NET 10 (557 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 557 tests (10 omitidos sin `AURALEARN_TEST_POSTGRES`). Legal y ayuda servidos desde `landing_settings`. |
| `web/` | Activo. 39 rutas. Tres páginas editables desde `/admin/landing`; logout siempre a `/`. |
| `app/` | Activo. 49 tests. **Desalineada**: no muestra el cargo de servicio (el checkout sí cobra el monto correcto). |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.46.0 — 2026-12-13)
**Términos, privacidad y ayuda editables + logout a la portada + iconos de contacto.**
- Los tres textos dejaron el JSX: viven en `legal.{terms,privacy}` y `help` del documento del CMS
  (seed con el texto anterior, `WithBlanks` para documentos viejos).
- La fecha legal la sella el servidor **solo cuando esa página cambia**.
- `logout` cierra Firebase (tope 1,2 s) y hace `location.replace("/")` sin pasar por `anonymous`.

## Anterior (0.45.1 — 2026-12-13)
**El cargo de servicio no se persistía** (ERR-BE-017): `CurrentValues.SetValues` en los upserts
 de fila única.

## Anterior (0.45.0 — 2026-12-12)
**Cargo de servicio de la plataforma + icono `percent` + `/admin/ingresos`.**
- Regla nueva (monto ₡ + descripción) que se **suma al total del estudiante**, una vez por
  compra; vacía ⇒ no aparece en la reserva ni en el checkout. Snapshot en
  `reservations.platform_fee_crc`.
- La **comisión %** de siempre no cambió: se retiene al tutor al completar la sesión.
- `GET /api/admin/revenue` agrega cargos (por `confirmed_at`) y comisiones (del ledger).

## Anterior (0.44.0 — 2026-12-12)
**Paleta de matemáticas con riel vertical y tamaño previo** (GOTCHA-090). Detalle en
`version-changes.md`.

## Anterior (0.43.0 — 2026-12-12)
Texto escribible (GOTCHA-088) y raíz cuadrada dibujada.

## Anterior (0.42.0 — 2026-12-12)
El Gestor de Disponibilidad marca los cupos reservados (ventana de 7 días).

## Pendientes inmediatos
1. **Cargo de servicio en Flutter**: `booking_sheet.dart` y `checkout_screen.dart`.
2. **Pizarra — Fase 3**: dos participantes reales (formas, goma cruzada, cierre brusco).
3. **App Flutter**: `checkout_screen.dart` con `88888888`; zona horaria fija en
   `booking-engine` y `lib/time.ts`.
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
- DTO aditivo = **propiedad `{ get; init; }`**, nunca parámetro posicional (GOTCHA-038).
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, no pasan en silencio.
