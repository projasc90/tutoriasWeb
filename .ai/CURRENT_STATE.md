---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-09 · **web:** 0.35.0 · **app:** 0.1.1 · **api:** .NET 10 (489 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 489 tests xUnit pasando (8 de integración omitidos sin `AURALEARN_TEST_POSTGRES`). Cuenta SINPE editable en BD, temas de sesión y perfil de tutor configurable. **Pizarra: backend listo** (salas + cierre), transporte RTDB pendiente de service account. |
| `web/` | Activo. 37 rutas en build (`/meet/sidepanel` nueva). Buscador de portada con filtros reales, perfil sin datos inventados, checkout con foto, SINPE configurable y contador real. **Add-on de Meet en Fase 0** (stub, sin pizarra). |
| `app/` | Activo. 49 tests. **Pendiente**: alinear checkout con `/api/sinpe-account` y exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.35.0 — 2026-12-09)

**Add-on de pizarra para Google Meet: Fase 0 validada y backend (Fase 1) listo.**

*Fase 0 (web, ✅ probado dentro de Meet):* `next.config.ts` ya no emite
`X-Frame-Options` en `/meet` (regla general `/((?!meet).*)`) y esa ruta recibe su
propia CSP `frame-ancestors` **enforzada**. Rutas `/meet` y `/meet/sidepanel` con un
stub que crea la sesión del SDK. En una reunión real el panel mostró
«Add-on cargado correctamente · Marco: SIDE_PANEL · Proyecto 537291541236».

*Fase 1 (api):* `IWhiteboardRoomStore` + `FirebaseRealtimeDatabaseClient` (JWT RS256
de service account + REST, **sin NuGet nuevo**), `WhiteboardRoomService`
(apertura con *grant* y `finalize` idempotente), `WhiteboardController`
(`POST/GET /api/whiteboard/rooms`, `POST .../finalize`), tabla
`whiteboard_sessions` (log en `jsonb`) y `firebase/database.rules.json` versionado.
27 tests nuevos.

**Falta** para que la pizarra dibuje: service account en Vercel, reglas desplegadas
y el canvas + `startActivity` (Fase 2).

**Anterior:** buscador, perfil y checkout honestos (0.34.0).

## Pendientes inmediatos

1. **Pizarra (Fases 2–3)**: service account en `Firebase__ServiceAccountJson`
   (proyecto `api` de Vercel) + `firebase deploy --only database` + canvas en el main
   stage con `startActivity`. La Fase 0 ya está validada dentro de Meet.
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
