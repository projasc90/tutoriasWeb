---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-08 · **web:** 0.33.2 · **app:** 0.1.1 · **api:** .NET 10 (448 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 448 tests xUnit (8 de integración con PostgreSQL). Fail-fast de configuración, rate limiting, exception handler, health JSON y filtro de disponibilidad por slots reales. |
| `web/` | Activo. 35 rutas en build. Env validado, SEO completo, cabeceras de seguridad, páginas legales (`/terminos`, `/privacidad`, `/ayuda`) y iconos de marca reales (`npm run icons`). |
| `app/` | Activo. 49 tests, `flutter analyze` limpio. `API_BASE_URL` obligatoria en release. |
| `docs/manual/` | Activo. Manual de usuario: 28 capturas reales y PDF de 46 páginas con índice numerado. Paquete npm propio; regenerable con `capture.mjs` + `build-pdf.mjs`. |
| `portal/` | Reservado. |

## Último entregado (0.33.2 — 2026-12-08)

**PDF del manual: índice numerado y paginación sin huecos.** Dos pasadas con
`pdfjs-dist` leen la página real de cada título; el marcador que las localiza es
ASCII en blanco porque `opacity: 0` no llega a la capa de texto. Las capturas más
altas que una A4 se parten en tramos con solape, y el monograma de la portada se
deriva sin fondo desde `design/brand/`. El contenido ganó «Recorridos completos»,
«Preguntas de facturación» y un mapa de pantallas.

**Anterior:** manual de usuario con 28 capturas (0.33.1).

## Pendientes inmediatos

1. **`/checkout/<id>`**: crear una reserva y correr
   `node scripts/capture.mjs --only checkout` para cerrar el único hueco del manual.
2. **Despliegue real**: env de ambos proyectos Vercel + job `migrate` +
   `scripts/smoke.sh` (`docs/ops/deploy-runbook.md`).
3. **Email transaccional**: no hay confirmación de reserva por correo.
4. **Firebase en móvil**: `google-services.json`/`GoogleService-Info.plist`.
5. **CSP**: revisar `Report-Only` y endurecer.
6. **Editor de catálogos** en `/admin/configuracion` (hoy solo reglas de reserva).
7. **Guard server-side de rutas**: requiere cookie `httpOnly` (ADR pendiente).
8. Sin runner de tests en `web/` (gate = lint + tsc + build).
9. Roadmap P1: pizarra realtime, grabación, notificaciones.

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
