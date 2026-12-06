---
id: app-flutter-verification
plan: 2026-12-06-app-flutter
type: verification
---

# Verificación — App Flutter TutHoras

Ejecutado el 2026-12-06 en macOS (Flutter 3.47.5 / Dart 3.13.4, .NET SDK 10.0.401).

## Backend

```bash
cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet build   # 0 advertencias, 0 errores
cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet test    # 420/420 superadas
```

| Comprobación | Evidencia | Estado |
|---|---|---|
| Compila sin warnings nuevos | `Compilación correcta. 0 Advertencia(s) 0 Errores` | ✅ |
| Tests existentes intactos | 413 previos + 7 de catálogos = **420** | ✅ |
| `GET /api/catalogs` anónimo | 200 sin `Authorization` | ✅ |
| Contenido del contrato | 11 instituciones, 10 zonas horarias, `maxBlockSessions: 4`, `crcPerUsd: 520`, rango 0–25000 paso 1000 | ✅ |
| Fallback sin fila | Cubierto por `Get_sin_fila_devuelve_los_defaults` y `Get_con_json_corrupto_cae_a_los_defaults` | ✅ |
| Migración aplicada | `platform_catalogs` creada (`\d` verificado en `auralearn_dev`) | ✅ |
| `// ROLLBACK MANUAL` | Documentado en `Up`/`Down` de `20261206180323_AddPlatformCatalogs.cs` | ✅ |
| Sin drift en la migración | Se eliminaron 24 `UpdateData` espurios sobre el seed de `tutors` | ✅ |

Respuesta real verificada:

```json
{
  "institutions": 11, "institutionGroups": ["Universidad", "Colegio"],
  "levels": ["Todos", "Colegio (Secundaria)", "Bachillerato Internacional",
             "Examen de Admisión", "Grado", "Posgrado"],
  "timeZones": 10, "maxBlockSessions": 4, "crcPerUsd": 520,
  "priceMinCrc": 0, "priceMaxCrc": 25000, "priceStepCrc": 1000
}
```

## Flutter

```bash
cd app && dart format --set-exit-if-changed --output=none lib test
cd app && flutter analyze
cd app && flutter test
```

| Comprobación | Evidencia | Estado |
|---|---|---|
| Formato | `Formatted 62 files (0 changed)` | ✅ |
| Analizador | `No issues found!` | ✅ |
| Tests | `00:00 +49: All tests passed!` | ✅ |
| Contrato con la API real | `test/features/contract_test.dart` usa respuestas capturadas de `/api/catalogs`, `/api/tutors` y `/api/booking-rules` | ✅ |
| Mapeo de errores | 401/403 (body vacío)/404/409 (`ProblemDetails.extensions`)/422/500 con adapter Dio falso | ✅ |
| Build Android | `✓ Built build/app/outputs/flutter-apk/app-release.apk (60.2MB)` | ✅ |
| Build iOS | `flutter build ios --no-codesign` (Xcode 26.5) | en curso |

## Web

```bash
cd web && npx tsc --noEmit      # sin errores
cd web && npm run lint          # 0 errores (8 warnings preexistentes)
```

| Comprobación | Evidencia | Estado |
|---|---|---|
| Tipos | `tsc --noEmit` limpio | ✅ |
| Lint | `0 errors`, warnings de `material-icon.tsx` y `profile-form.tsx` (previos) | ✅ |
| Sidebar con catálogos | Las 4 listas y el rango de precio salen de `useCatalogs()` | ✅ |
| Fallback sin API | `CATALOGS_FALLBACK` mantiene los filtros operativos | ✅ |

## Riesgos residuales

1. **Build de Android**: el primer intento falló por `file_picker` 8.x compilando
   contra API 34 (ERR-FE en `.github/errors/frontend.md`). Resuelto actualizando a
   `file_picker: ^10.1.0` y fijando `compileSdk = 36`; el build release completó
   (`app-release.apk`, 60.2 MB). Flutter advierte que `file_picker` aplica el Kotlin
   Gradle Plugin: funcionará hasta que Flutter migre a Built-in Kotlin.
2. **Firebase móvil**: iOS **configurado** (`Runner/GoogleService-Info.plist` con
   `BUNDLE_ID = study.tuthoras.tutorasApp`, registrado como recurso en el pbxproj y con
   el `REVERSED_CLIENT_ID` como URL scheme en `Info.plist`). Falta el lado Android
   (`android/app/google-services.json`) y registrar las huellas SHA-1/SHA-256 del
   keystore. Ambos archivos están en `.gitignore`.
3. **Sin refresh token**: si Google revoca el consentimiento, la re-emisión silenciosa
   falla y hay que volver a iniciar sesión.
4. **Catálogos en solo lectura**: no hay editor en `/admin`; se actualizan con SQL en
   `platform_catalogs.content`.
5. **Sin tests de integración** contra un backend real: los 49 tests son unitarios o
   usan adaptadores falsos.
6. **Smoke E2E manual pendiente** (los 9 pasos de abajo) — no ejecutado en esta sesión.

## E2E manual pendiente (emulador Android contra API local)

1. Login Google → shell de estudiante.
2. Buscar tutor y filtrar por institución desde catálogos.
3. Reservar bloque de 2 h con materia → checkout SINPE con PDF.
4. `PendingPayment` → aprobar en `/admin/pagos` → el polling pasa a `Confirmed`.
5. Unirse a Meet.
6. Cuenta `Tutor` → «Por cerrar» → completar → el monedero refleja el devengo.
7. Editar disponibilidad → los slots del estudiante cambian.
8. Cuenta `Admin` → pantalla «usa el web».
9. JWT caducado → re-emisión silenciosa sin volver al login.
