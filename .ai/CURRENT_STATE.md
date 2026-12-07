---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-06 · **web:** 0.31.1 · **app:** 0.1.1 · **api:** .NET 10 (448 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 448 tests xUnit (8 de integración con PostgreSQL). Fail-fast de configuración, rate limiting, exception handler, health JSON y filtro de disponibilidad por slots reales. |
| `web/` | Activo. 35 rutas en build. Env validado, SEO completo, cabeceras de seguridad y páginas legales (`/terminos`, `/privacidad`, `/ayuda`). |
| `app/` | Activo. 49 tests, `flutter analyze` limpio. `API_BASE_URL` obligatoria en release. |
| `portal/` | Reservado. |

## Último entregado (0.31.1 — 2026-12-06)

**Fix del 500 al reservar** (`docs/plans/2026-12-06-ef-execution-strategy/`):
`EnableRetryOnFailure` (añadido en `2955085`) invalidaba los
`BeginTransactionAsync` manuales con `InvalidOperationException`, y esa excepción
llegaba como `INTERNAL_ERROR`. Nuevo `ReliableTransaction` (estrategia +
`verifySucceeded` + rechazo de constraint) aplicado a los seis sitios con
transacción; el débito del bloque pasa a ocurrir después del insert y dentro de
la misma transacción (la FK era `Restrict`). Primeros tests de integración del
repo contra PostgreSQL (**ERR-BE-015**, **GOTCHA-055**).

**Anterior:** cierre funcional del directorio (0.31.0) y ADR-024 de configuración
fail-fast.

## Pendientes inmediatos

1. **Despliegue real**: env de ambos proyectos Vercel + job `migrate` +
   `scripts/smoke.sh` (`docs/ops/deploy-runbook.md`).
2. **Email transaccional**: no hay confirmación de reserva por correo.
3. **Firebase en móvil**: `google-services.json`/`GoogleService-Info.plist`.
4. **CSP**: revisar `Report-Only` y endurecer.
5. **Editor de catálogos** en `/admin/configuracion` (hoy solo reglas de reserva).
6. **Guard server-side de rutas**: requiere cookie `httpOnly` (ADR pendiente).
7. Sin runner de tests en `web/` (gate = lint + tsc + build).
8. Roadmap P1: pizarra realtime, grabación, notificaciones.

## Reglas vivas

- Toda regla de negocio y validación vive en `api/`. Los clientes solo presentan.
- Variables de entorno del web se leen **solo** desde `web/lib/env.ts`.
- Catálogos: **nunca** hardcodear en `web/` ni en `app/`; usar `/api/catalogs`.
- Configuración crítica es **fail-fast**: no arrancar > servir datos incorrectos.
- El contrato de error del API es `{ error }` (+ `traceId` en 500).
- Filtros del directorio se validan **en el backend**; el copy solo promete lo implementado.
- Con `EnableRetryOnFailure` **nunca** `BeginTransactionAsync` a mano: usar `ReliableTransaction`.
- Ninguna FK depende de un id inexistente: persistir primero, cobrar después, misma transacción.
- `idempotencyKey` de bloque: `block-<uuid4>` (columna `varchar(100)`).
- La app no cubre `/admin/*` ni el wizard de postulación de tutor.
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, nunca pasan en silencio.
