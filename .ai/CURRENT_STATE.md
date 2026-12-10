---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-09 · **web:** 0.36.1 · **app:** 0.1.1 · **api:** .NET 10 (500 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 500 tests xUnit pasando (8 de integración omitidos sin `AURALEARN_TEST_POSTGRES`). Cuenta SINPE editable en BD, temas de sesión y perfil de tutor configurable. **Pizarra: backend completo** (salas + cierre), transporte RTDB configurado y verificado en el arranque. |
| `web/` | Activo. 38 rutas en build (`/meet/mainstage` y `/meet/sidepanel`). Buscador de portada con filtros reales, perfil sin datos inventados, checkout con foto, SINPE configurable y contador real. **Pizarra (Fase 2)**: canvas colaborativo sobre RTDB. |
| `app/` | Activo. 49 tests. **Pendiente**: alinear checkout con `/api/sinpe-account` y exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.36.0 — 2026-12-09)

**Pizarra colaborativa dentro de Google Meet: fases 0, 1 y 2 completas.**

*Fase 0 (✅ probada en Meet):* `next.config.ts` deja de emitir `X-Frame-Options` en
`/meet` (regla general `/((?!meet).*)`) y esa ruta recibe su CSP `frame-ancestors`
**enforzada**. El panel mostró «Add-on cargado correctamente · SIDE_PANEL ·
537291541236».

*Fase 1 (api):* `FirebaseRealtimeDatabaseClient` (JWT RS256 + REST, sin NuGet
nuevo), `WhiteboardRoomService`, `WhiteboardController`, tabla
`whiteboard_sessions` (log en `jsonb`) y `firebase/database.rules.json`.

*Fase 2 (web):* `hooks/use-whiteboard` (transporte sobre RTDB), `whiteboard-canvas`
(trazos con `seq` y volcado cada 100 ms), `main-stage` (lee el `roomId` del estado
de la actividad y no vuelve a loguear) y `side-panel` (login Google, lista de
sesiones en ventana y `startActivity`). 38 rutas.

**Falta** para probarlo de punta a punta: `firebase deploy --only database`,
`dotnet ef database update` en dev y el trazo real entre dos participantes.

**Anterior:** add-on Fase 0 + backend Fase 1 (0.35.0).

## Último entregado (0.36.1 — 2026-12-09)

**Fix del 400 al abrir la sala de pizarra: dos causas superpuestas.**

1. `CreateWhiteboardRoomRequest` era un **record posicional** → System.Text.Json no
   enlaza por nombre. Ahora es `sealed class` con `{ get; init; }`.
2. El identificador era `Guid?`, pero el `roomId` que emite **el propio API** es
   `ToString("N")` y el convertidor de `Guid` de System.Text.Json **solo acepta `"D"`**.
   Ahora los alias son `string?` normalizados con `Guid.TryParse` (`D`/`N`/`B`/`P`).
   **Este segundo fallo habría roto la apertura desde el escenario principal en el
   siguiente deploy.**

Además `InvalidModelStateResponseFactory` para que el 400 respete `{ error }`
(no `ProblemDetails`), y `WhiteboardRequestBindingTests` (9 casos): los tests de
controller y servicio no cubren el *model binding*, que es donde vivía el bug.


## Pendientes inmediatos

1. **Pizarra (pendientes de despliegue)**: `firebase deploy --only database` para
   activar las reglas, `dotnet ef database update` en dev (tabla
   `whiteboard_sessions`) y la prueba de trazo entre dos participantes.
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
