---
id: current-state
priority: 1
loadWhen: siempre
maxLines: 60
---

# Estado actual — TutHoras

**Fecha:** 2026-12-06 · **web:** 0.29.0 · **app:** 0.1.0 · **api:** .NET 10 (420 tests)

## Componentes

| Componente | Estado |
|------------|--------|
| `api/` | Activo. 420 tests xUnit en verde. Nuevo `GET /api/catalogs` (ADR-023). |
| `web/` | Activo. 26 rutas. El directorio consume catálogos con fallback local. |
| `app/` | **Nuevo** — Flutter nativo Android + iOS. 49 tests, `flutter analyze` limpio. |
| `portal/` | Reservado. |

## Último entregado (ADR-023, 2026-12-06)

- **`app/`**: cliente Flutter para estudiantes y tutores. Login Google
  (`POST /api/auth/google`), shell por rol, búsqueda con filtros, detalle con
  reseñas, motor de reserva (bloques 1–4 h contiguas), checkout SINPE con
  comprobante y polling, reservas agrupadas, reseñas, monederos (estudiante y
  tutor), disponibilidad semanal y perfil del tutor.
- **`api/`**: entidad `PlatformCatalog` (fila única JSON) + `GET /api/catalogs`
  anónimo con fallback a `CatalogsJson.Defaults`. Migración
  `AddPlatformCatalogs` con `// ROLLBACK MANUAL` aplicada.
- **`web/`**: `lib/catalogs.ts` + `hooks/use-catalogs.ts`; el sidebar del
  directorio toma instituciones, niveles, valoraciones, disponibilidades y rango
  de precio del endpoint, con `CATALOGS_FALLBACK` si la API no responde.
- **Gobernanza**: `.github/instructions/app.instructions.md`, skill
  `flutter-mobile`, gate `cd app && flutter analyze && flutter test` en
  `PROTOCOLS.md` §1, `.github/workflows/app-ci.yml`.

## Pendientes inmediatos

1. **Firebase en móvil**: colocar `google-services.json` y
   `GoogleService-Info.plist` (no versionados) y registrar SHA-1/SHA-256.
2. **Editor de catálogos** en `/admin/configuracion` (hoy se editan por SQL).
3. Sin runner de tests en `web/` (gate = lint + tsc + build).
4. Smoke manual de liquidaciones y de revocación de JWT.
5. Pasos manuales de Google Meet (`GoogleCalendar__*`).
6. Despliegue real: Vercel (web + api) + Blob + Neon (la migración de catálogos
   ya viaja en `api/AuraLearn.Infrastructure/Migrations/`).
7. Pizarra digital realtime y notificaciones (P1).

## Reglas vivas

- Toda regla de negocio y validación vive en `api/`. Los clientes solo presentan.
- Catálogos: **nunca** hardcodear en `web/` ni en `app/`; usar `/api/catalogs`.
- `idempotencyKey` de bloque: `block-<uuid4>` (columna `varchar(100)`).
- La app no cubre `/admin/*` ni el wizard de postulación de tutor.
