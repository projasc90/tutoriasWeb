---
applyTo: "app/**"
description: Reglas para la app Flutter nativa de TutHoras (estudiantes y tutores)
---

# App Flutter — TutHoras (app/)

## Rol

Cliente **nativo** Flutter (Android + iOS) para **estudiantes y tutores**. Presenta datos y captura entradas; **no** contiene reglas de negocio, **no** accede a la base de datos y **no** valida pagos. Toda autorización real la aplica `api/` (`[Authorize(Roles=…)]`).

## Stack obligatorio

| Pieza | Elección |
|-------|----------|
| Estado | `flutter_riverpod` (Notifier/AsyncNotifier) |
| Navegación | `go_router` con `redirect` declarativo por rol |
| HTTP | `dio` con interceptor Bearer |
| Modelos | `freezed` + `json_serializable` (`dart run build_runner build`) |
| Sesión | `flutter_secure_storage` |
| Auth | `firebase_auth` + `google_sign_in` → `POST /api/auth/google` |
| i18n | `flutter_localizations` + ARB, locale único `es_CR` |

No añadir paquetes fuera de esta lista sin justificación + ADR.

## Reglas de código

1. **Idioma:** identificadores y nombres de archivo en inglés; comentarios y copy de UI en español (`es_CR`).
2. **Nomenclatura Dart:** archivos `snake_case.dart`, tipos `PascalCase`, miembros `camelCase`, constantes `UPPER_SNAKE`.
3. **Feature-first:** `lib/features/<feature>/{data,domain,presentation}`. Máx ~300 líneas por archivo de UI.
4. **Prohibido** `catch {}` vacío, mocks persistentes fuera de `test/`, secretos en el repo, código comentado.
5. **Nunca** hardcodear URL del API ni claves de Firebase: `--dart-define=API_BASE_URL=…` y archivos de configuración de Firebase fuera de git.
6. **Nunca** duplicar constantes de negocio ya servidas por `GET /api/catalogs` (instituciones, niveles, disponibilidades, zonas horarias, materias). Si falta un valor, se añade al catálogo en `api/`, no en Dart.

## Contrato con la API

- Base: `{API_BASE_URL}/api/...` (sin prefijo de versión).
- Enums llegan como **string** (`"PendingPayment"`), JSON **camelCase**, fechas **UTC ISO-8601**.
- Dinero: `int` en **CRC**. Formatear con `₡` y separador de miles, sin decimales.
- `DateOnly` → `"yyyy-MM-dd"`; `TimeOnly` → `"HH:mm:ss"`. Parseo manual.
- Errores: `{ "error": "CODE" }` con 400/409/422; a veces `ProblemDetails`. **403 puede llegar con body vacío** → mapear por status.
- JWT dura **8 h** y **no hay refresh token**: re-emitir con un idToken fresco de Google.
- Reservas: `idempotencyKey = "block-<uuid4>"` (longitud fija, la columna es `varchar(100)`), `subject` obligatorio.

## Uploads

Usar los endpoints **multipart** existentes (`POST /api/tutors/me/photo`, `/documents`, `/reservations/{id}/comprobante/file`). **No** usar Vercel Blob ni tokens de subida directa.

## Design system

Tokens Material 3 extraídos de `web/app/globals.css`:

- primary `#3525cd` · primary-container `#4f46e5` · surface `#f8f9ff` · on-surface `#0b1c30` · on-surface-variant `#464555` · outline-variant `#c7c4d8` · error `#ba1a1a` · success `#146c2e`.
- Tipografía: **Plus Jakarta Sans** (texto) y **JetBrains Mono** (cifras, horarios, montos) empaquetadas en `assets/fonts`.
- Cards: `rounded-xl`, fondo `surface-container-lowest`, `shadow-sm`. Sin dark mode en fase 1.

Referencia visual: `design/stitch/screens/01-directorio.png` … `05-panel-disponibilidad.png`.

## Testing gate

```bash
cd app && dart format --set-exit-if-changed lib test
cd app && flutter analyze
cd app && flutter test
```

Build de humo cuando el riesgo lo amerite: `flutter build apk --release` y `flutter build ios --no-codesign`.

## Prohibiciones específicas

- ❌ Importar código de `web/` o `portal/` (excepto copiar lógica de dominio con adaptación y test propio).
- ❌ Compilar a Flutter Web en fase 1 (implicaría CORS y cambiar el modelo de subida).
- ❌ Implementar el panel `/admin` ni el wizard de postulación de tutor.
- ❌ Asumir que `403` trae body.
