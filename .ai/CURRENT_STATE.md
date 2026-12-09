---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-09 · **web:** 0.35.0 · **app:** 0.1.1 · **api:** .NET 10 (470 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 462 tests xUnit pasando (8 de integración omitidos sin `AURALEARN_TEST_POSTGRES`). Cuenta SINPE editable en BD, temas de sesión y perfil de tutor configurable. |
| `web/` | Activo. 37 rutas en build (`/meet/sidepanel` nueva). Buscador de portada con filtros reales, perfil sin datos inventados, checkout con foto, SINPE configurable y contador real. **Add-on de Meet en Fase 0** (stub, sin pizarra). |
| `app/` | Activo. 49 tests. **Pendiente**: alinear checkout con `/api/sinpe-account` y exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.35.0 — 2026-12-09)

**Andamiaje del add-on de pizarra para Google Meet (Fase 0).** `web/next.config.ts`
ya no emite `X-Frame-Options` en `/meet` (regla general `/((?!meet).*)`), y esa ruta
recibe su propia CSP `frame-ancestors` **enforzada**: es lo que permite que Meet
incruste el panel. Nuevas rutas `/meet` y `/meet/sidepanel` con un stub que crea la
sesión del SDK oficial. **No hay pizarra todavía**: ni canvas, ni RTDB, ni
`startActivity` (fases 1–3 del plan `2026-12-09-pizarra-meet`).

**Anterior:** buscador, perfil y checkout honestos (0.34.0).

## Pendientes inmediatos

1. **Add-on de Meet**: definir `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER` en Vercel,
   crear el deployment en Google Cloud (Marketplace SDK + Workspace add-ons API) e
   instalar el add-on para validar el panel dentro de una reunión.
2. **App Flutter**: `checkout_screen.dart` sigue con `88888888` y
   `AURALEARN-TUTORIA`; tampoco edita metodología ni muestra temas.
3. **Zona horaria**: la etiqueta es real, pero `booking-engine` y `lib/time.ts`
   siguen formateando en `America/Costa_Rica`.
4. **`/tutores` es dinámica** (lee `searchParams`): revisar impacto en Vercel.
5. **`/checkout/<id>`**: crear una reserva y `node scripts/capture.mjs --only checkout`.
6. Despliegue real: env de ambos proyectos Vercel + job `migrate` + `scripts/smoke.sh`.
7. Email transaccional de confirmación de reserva.
8. Firebase en móvil: `google-services.json` / `GoogleService-Info.plist`.
9. CSP: revisar `Report-Only` y endurecer (en `/meet` ya va enforzada).
10. Editor de catálogos en `/admin/configuracion`.
11. Guard server-side de rutas (cookie `httpOnly`, ADR pendiente).

## Reglas vivas

- Toda regla de negocio y validación vive en `api/`. Los clientes solo presentan.
- Variables de entorno del web se leen **solo** desde `web/lib/env.ts`.
- Catálogos: **nunca** hardcodear en `web/` ni en `app/`; usar `/api/catalogs`.
- Configuración crítica es **fail-fast**: no arrancar > servir datos incorrectos.
- Config editable por Admin = **fila singleton en BD** (`booking_rules`,
  `landing_settings`, `platform_catalogs`, `sinpe_account`) + validador explícito.
- El contrato de error del API es `{ error }` (+ `traceId` en 500).
- Filtros del directorio se validan **en el backend**; el copy solo promete lo implementado.
- Con `EnableRetryOnFailure` **nunca** `BeginTransactionAsync` a mano: usar `ReliableTransaction`.
- Ninguna FK depende de un id inexistente: persistir primero, cobrar después, misma transacción.
- `idempotencyKey` de bloque: `block-<uuid4>` (columna `varchar(100)`).
- Records posicionales: campos nuevos como `{ get; init; }` o al final con default.
- La app no cubre `/admin/*` ni el wizard de postulación de tutor.
- Tests de integración: `AURALEARN_TEST_POSTGRES`; sin él se **omiten**, nunca pasan en silencio.
