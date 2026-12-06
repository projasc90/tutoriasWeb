---
id: app-flutter-plan
plan: 2026-12-06-app-flutter
type: plan
---

# Plan — App Flutter TutHoras

## Fases y tareas atómicas

### F0 · Gobernanza (previa)

- [x] `docs/plans/2026-12-06-app-flutter/{context,plan,verification,summary}.md`
- [x] ADR-023 en `.ai/ADR_LOG.md` (cliente Flutter + catálogos en API)
- [x] `.github/instructions/app.instructions.md` (`applyTo: app/**`)
- [x] `.github/skills/flutter-mobile/SKILL.md`
- [x] Registrar en `copilot-instructions.md` §3 y §4
- [x] `.ai/PROTOCOLS.md` §1: gate `cd app && flutter analyze && flutter test`
- [x] `.ai/CONVENTIONS.md`: nomenclatura Dart + desambiguar `app/` vs `web/app/`
- [x] `.ai/STACK.md` y `.ai/PROJECT_MAP.md`

### F1 · Backend: catálogos

- [x] `PlatformCatalog` (entidad singleton, `content` JSON) en `AuraLearn.Domain/Entities/`
- [x] Configuración EF en `AuraLearnDbContext` (patrón `LandingSettings`)
- [x] `PlatformCatalogDefaults` con el JSON por defecto (instituciones, niveles, disponibilidades, valoraciones, zonas horarias, materias, límites)
- [x] `ICatalogsRepository` + `CatalogsRepository`
- [x] `CatalogsDto` + `CatalogsService` (fallback a defaults si no hay fila)
- [x] `CatalogsController` → `GET /api/catalogs` anónimo
- [x] Registro en `Program.cs`
- [x] Migración EF + `// ROLLBACK MANUAL`
- [x] Tests xUnit (defaults, fallback, JSON inválido)

Criterios de aceptación:
- `GET /api/catalogs` responde 200 anónimo con las 11 instituciones, 10 zonas horarias y `maxBlockSessions: 4`.
- Con la tabla vacía devuelve exactamente los defaults.
- `dotnet build && dotnet test` en verde.

### F2 · Fundación Flutter

- [x] `flutter create` en `app/` (android, ios)
- [x] `pubspec.yaml`: riverpod, go_router, dio, freezed, secure_storage, firebase_auth, google_sign_in, intl, file_picker, url_launcher, flutter_localizations
- [x] `analysis_options.yaml` estricto
- [x] `core/config` (API_BASE_URL por `--dart-define`)
- [x] `core/network` (dio + interceptor Bearer + mapeo de errores)
- [x] `core/storage` (secure storage de sesión)
- [x] `core/theme` (MD3 desde tokens del web, fuentes empaquetadas)
- [x] `core/formatters` (CRC, hora CR)
- [x] `core/router` (go_router con guard por rol)
- [x] `features/auth` (Google → `/api/auth/google`, re-emisión silenciosa)
- [x] `features/shell` (NavigationBar por rol)
- [x] `features/catalogs` (provider cacheado)

### F3 · Estudiante

- [x] Búsqueda con filtros desde catálogos + orden client-side
- [x] Detalle de tutor + reseñas paginadas
- [x] Hoja de reserva (días, franjas, contigüidad, materia, monedero)
- [x] Checkout SINPE (timer, comprobante, polling, vistas terminales)
- [x] Reservas agrupadas + acciones (cancelar, pagar, Meet, calificar)
- [x] Monedero

### F4 · Tutor

- [x] Sesiones + completar + reintentar Meet
- [x] Disponibilidad (matriz semanal, zona horaria, excepciones)
- [x] Monedero (devengado, girado, historial, comprobante)
- [x] Perfil + foto

### F5 · Cierre

- [x] Tests unitarios y de widget
- [x] `.github/workflows/app-ci.yml`
- [x] `flutter analyze` y `flutter test` en verde (49 tests)
- [x] Actualizar `.ai/` y `summary.md`

## Archivos esperados

```
app/
  pubspec.yaml
  analysis_options.yaml
  lib/main.dart
  lib/app.dart
  lib/core/{config,network,storage,router,theme,formatters,widgets,json}
  lib/features/{auth,catalogs,shell,tutors,reservations,checkout,wallet,reviews,profile}
  test/
```
