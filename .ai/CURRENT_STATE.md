---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-08 · **web:** 0.33.0 · **app:** 0.1.1 · **api:** .NET 10 (448 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 448 tests xUnit (8 de integración con PostgreSQL). Fail-fast de configuración, rate limiting, exception handler, health JSON y filtro de disponibilidad por slots reales. |
| `web/` | Activo. 35 rutas en build. Env validado, SEO completo, cabeceras de seguridad, páginas legales (`/terminos`, `/privacidad`, `/ayuda`) y iconos de marca reales (`npm run icons`). |
| `app/` | Activo. 49 tests, `flutter analyze` limpio. `API_BASE_URL` obligatoria en release. |
| `portal/` | Reservado. |

## Último entregado (0.33.0 — 2026-12-08)

**Marca única en las pantallas de auth.** Nuevo `BrandLogo` (presentacional, sin
hooks) que sustituye el markup de marca duplicado en header, footer, `/login` y
`/registro`; la marca se lee de `chrome.nav` en `landing_settings`, así que
cambiarla en `/admin/landing` se refleja en todo el sitio. `/login` pierde el
formulario de correo y contraseña: Google es el único acceso visible (el endpoint
`POST /api/auth/login` se mantiene). La tarjeta OG también usa la marca
configurada y `getSiteUrl()`.

**Anterior:** iconos de marca reales (`npm run icons`, 0.32.0).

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
