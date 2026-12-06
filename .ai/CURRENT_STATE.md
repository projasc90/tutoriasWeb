---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-06 · **web:** 0.31.0 · **app:** 0.1.1 · **api:** .NET 10 (440 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 440 tests xUnit en verde. Fail-fast de configuración, rate limiting, exception handler, health JSON y filtro de disponibilidad por slots reales. |
| `web/` | Activo. 35 rutas en build. Env validado, SEO completo, cabeceras de seguridad y páginas legales (`/terminos`, `/privacidad`, `/ayuda`). |
| `app/` | Activo. 49 tests, `flutter analyze` limpio. `API_BASE_URL` obligatoria en release. |
| `portal/` | Reservado. |

## Último entregado (0.31.0 — 2026-12-06)

**Cierre funcional** (`docs/plans/2026-12-06-directory-completion/`): filtro de
disponibilidad por slots reales en hora CR, paginación real del directorio,
sitemap con perfiles de tutor, perfil sin doble fetch, filtro de nivel muerto
eliminado, páginas `/terminos` `/privacidad` `/ayuda` y copy ajustado (ya no
promete pizarra, grabación ni reembolso 100%).

**Anterior (ADR-024)** (`docs/plans/2026-12-06-config-closeout/`): fail-fast de
`BLOB_*`/`Sinpe__ReceptorPhone`/`Cors__Origins`, `ApiExceptionHandler`, rate
limiting, `RequestContextMiddleware`, `web/lib/env.ts` + `check-env`, headers +
SEO completo, dependabot/CodeQL/gitleaks/smoke.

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
- `idempotencyKey` de bloque: `block-<uuid4>` (columna `varchar(100)`).
- La app no cubre `/admin/*` ni el wizard de postulación de tutor.
