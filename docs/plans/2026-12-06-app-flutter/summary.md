---
id: app-flutter-summary
plan: 2026-12-06-app-flutter
type: summary
---

# Summary — App Flutter TutHoras

## Qué cambió

### `api/` — catálogos de plataforma (ADR-023)

| Archivo | Rol |
|---|---|
| `AuraLearn.Domain/Entities/PlatformCatalog.cs` | Fila única (`SingletonId …003`) con `Content` JSON. |
| `AuraLearn.Application/Dto/CatalogsDto.cs` | Contrato: instituciones, niveles, disponibilidades, valoraciones, zonas horarias, materias, rango de precio, `maxBlockSessions`, `crcPerUsd`. |
| `AuraLearn.Application/Dto/CatalogsJson.cs` | Opciones camelCase, `TryDeserialize` y `Defaults` con los valores antes hardcodeados en `web/lib/data/*.ts`. |
| `AuraLearn.Application/Interfaces/ICatalogsRepository.cs` + `Infrastructure/Persistence/CatalogsRepository.cs` | Puerto + upsert sobre la fila única. |
| `AuraLearn.Application/Services/CatalogsService.cs` | Lectura con fallback a defaults (fila ausente o JSON corrupto). |
| `AuraLearn.Api/Controllers/CatalogsController.cs` | `GET /api/catalogs` **anónimo**. |
| `Infrastructure/Migrations/20261206180323_AddPlatformCatalogs.cs` | Crea `platform_catalogs`; `// ROLLBACK MANUAL` documentado. Se eliminaron 24 `UpdateData` de drift sobre `tutors`. |
| `tests/AuraLearn.Tests/CatalogsServiceTests.cs` | 7 tests (defaults, fila persistida, JSON corrupto, round-trip). |

Registrados en `Program.cs`: `ICatalogsRepository` y `CatalogsService`.

### `app/` — cliente Flutter (nuevo)

- `core/`: `AppConfig` (`--dart-define=API_BASE_URL`), `ApiClient` (dio, Bearer, un
  solo refresco concurrente, mapeo a `ApiException`), `ErrorCopy` (códigos → copy
  es_CR), `SessionStore` (secure storage), `app_router` (guarda por rol),
  `app_theme` (tokens MD3 del web), `fmt` (CRC y hora CR), `api_json`
  (`DateOnly`/`TimeOnly`/normalización de materias).
- `features/`: `auth` (Google + controlador de sesión), `catalogs`, `shell`
  (NavigationBar por rol + aviso de Admin), `tutors` (búsqueda, filtros desde
  catálogos, detalle, motor de reserva), `reservations` (agrupación y sesiones del
  tutor), `checkout` (SINPE), `reviews`, `wallet`, `availability`, `profile`.
- `test/`: 49 tests (parseo, formato, agrupación de sesiones, slots por día, reglas
  de cancelación, mapeo de errores con adapter falso, contrato con respuestas reales).

### `web/`

- `lib/catalogs.ts`: tipo `PlatformCatalogs`, `CATALOGS_FALLBACK` y
  `normalizeCatalogs`.
- `hooks/use-catalogs.ts`: lectura del endpoint con IIFE async inline (GOTCHA-008) y
  fallback local.
- `app/tutores/page.tsx`: el `FilterSidebar` toma instituciones, niveles,
  valoraciones, disponibilidades y rango de precio de los catálogos.
- `package.json` → 0.29.0.

### Gobernanza

ADR-023 · `app.instructions.md` · skill `flutter-mobile` · gate de Flutter en
`PROTOCOLS.md` §1 y `copilot-instructions.md` §6 · nomenclatura Dart en
`CONVENTIONS.md` · `STACK.md` y `PROJECT_MAP.md` con `app/` · `.github/workflows/app-ci.yml`.

## Qué no cambió

- Contratos existentes de la API: ningún endpoint se modificó; `/api/catalogs` es
  aditivo.
- Autorización: la app no introduce reglas de negocio; `api/` sigue siendo la única
  autoridad (`[Authorize(Roles=…)]`).
- CORS y subida de archivos: no se tocó `Cors__Origins` ni `api/vercel.json`; la app
  usa los endpoints multipart que ya existían.
- Panel `/admin/*`, landing pública y wizard de postulación: fuera de alcance y sin
  cambios.

## Deuda y próximos pasos

1. **Firebase móvil**: `google-services.json` y `GoogleService-Info.plist` no están
   en el repo; sin ellos el login muestra el aviso de configuración pendiente.
2. **Editor de catálogos** en `/admin/configuracion`: hoy la fila se edita por SQL.
   `CatalogsRepository.UpsertAsync` ya existe para cuando se construya.
3. **Duplicación residual** en `web/lib/data/{institutions,tutors}.ts`: siguen
   existiendo como fallback de `CATALOGS_FALLBACK`. Se pueden eliminar cuando el
   editor exista y el endpoint sea la única fuente.
4. **Smoke E2E en emulador** (`verification.md`): los 9 pasos manuales quedan
   pendientes de ejecutar contra la API local.
5. **Sin tests de integración móvil** contra el backend real: solo unit y widget con
   adaptadores falsos.
6. **iOS**: `flutter build ios --no-codesign` no se ejecutó en esta sesión (requiere
   Xcode y Podfile con las dependencias de Firebase).
