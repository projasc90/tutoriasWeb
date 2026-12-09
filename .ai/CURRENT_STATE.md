---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-08 · **web:** 0.34.0 · **app:** 0.1.1 · **api:** .NET 10 (470 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 462 tests xUnit pasando (8 de integración omitidos sin `AURALEARN_TEST_POSTGRES`). Cuenta SINPE editable en BD, temas de sesión y perfil de tutor configurable. |
| `web/` | Activo. 36 rutas en build. Buscador de portada con filtros reales, perfil sin datos inventados y checkout con foto, SINPE configurable y contador real. |
| `app/` | Activo. 49 tests. **Pendiente**: alinear checkout con `/api/sinpe-account` y exponer metodología/temas. |
| `docs/manual/` | Activo. PDF de 46 páginas; falta captura de `/checkout/<id>`. |
| `portal/` | Reservado. |

## Último entregado (0.34.0 — 2026-12-08)

**Buscador, perfil y checkout honestos.** El hero envía `query`/`availability` y
`/tutores` los aplica al aterrizar. El perfil público perdió los KPIs inventados
y ganó metodología configurable (título + 3 pasos) con interruptores para
ocultarla a ella y a las reseñas, además de la zona horaria real. El checkout
muestra la foto del tutor, cuenta la ventana de pago en segundos y publica el
SINPE de `sinpe_account` (número, titular y motivo editables en `/admin/sinpe`);
los temas del alumno se guardan y el tutor los ve en su panel.

**Anterior:** maquetación del índice del PDF (0.33.3).

## Pendientes inmediatos

1. **App Flutter**: `checkout_screen.dart` sigue con `88888888` y
   `AURALEARN-TUTORIA`; tampoco edita metodología ni muestra temas.
2. **Zona horaria**: la etiqueta es real, pero `booking-engine` y `lib/time.ts`
   siguen formateando en `America/Costa_Rica`.
3. **`/tutores` es dinámica** (lee `searchParams`): revisar impacto en Vercel.
4. **`/checkout/<id>`**: crear una reserva y `node scripts/capture.mjs --only checkout`.
5. Despliegue real: env de ambos proyectos Vercel + job `migrate` + `scripts/smoke.sh`.
6. Email transaccional de confirmación de reserva.
7. Firebase en móvil: `google-services.json` / `GoogleService-Info.plist`.
8. CSP: revisar `Report-Only` y endurecer.
9. Editor de catálogos en `/admin/configuracion`.
10. Guard server-side de rutas (cookie `httpOnly`, ADR pendiente).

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
