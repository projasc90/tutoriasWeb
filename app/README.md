# TutHoras — App Flutter (estudiantes y tutores)

Cliente nativo **Android + iOS** para estudiantes y docentes. Consume la API .NET
de `../api`. Decisiones de arquitectura en **ADR-023** (`.ai/ADR_LOG.md`).

## Requisitos

- Flutter 3.47+ / Dart 3.13+
- Android SDK (API 34+) y/o Xcode 16+
- La API corriendo (ver `api/` y `appsettings.Development.json`)

## Ejecutar en desarrollo

```bash
cd app
flutter pub get

# Emulador Android (10.0.2.2 apunta al host)
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5037

# Simulador iOS
flutter run --dart-define=API_BASE_URL=http://localhost:5037
```

Sin `--dart-define`, la app usa `http://10.0.2.2:5037` en Android y
`http://localhost:5037` en iOS.

## Configuración de Firebase (obligatoria para el login)

El login es **solo Google** (`google_sign_in` → `firebase_auth` →
`POST /api/auth/google`). Los archivos de configuración **no se versionan**
(ver `.gitignore`).

1. En la consola de Firebase del proyecto `tuthoras`:
   - Añade una app **Android** con el package `study.tuthoras.tuthoras_app`.
   - Añade una app **iOS** con el bundle id `study.tuthoras.tutorasApp`.
2. Coloca los archivos:
   - `android/app/google-services.json`
   - `ios/Runner/GoogleService-Info.plist`
3. El plist de iOS **debe estar registrado como recurso** en el proyecto Xcode
   (pestaña *Build Phases → Copy Bundle Resources*). Ya está hecho en
   `Runner.xcodeproj`; si se regenera el proyecto, hay que volver a añadirlo o
   `Firebase.initializeApp()` fallará con «configuration not found».
4. El `REVERSED_CLIENT_ID` del plist tiene que aparecer como URL scheme en
   `ios/Runner/Info.plist` (`CFBundleURLTypes`), si no el retorno del login de
   Google se pierde y la app queda en el selector de cuentas.
3. En Android, registra las huellas SHA-1 y SHA-256 del keystore de depuración:
   ```bash
   keytool -list -v -keystore ~/.android/debug.keystore \
     -alias androiddebugkey -storepass android -keypass android
   ```
4. Habilita el proveedor **Google** en *Authentication → Sign-in method*.

Si faltan estos archivos, la app **arranca igual**: la pantalla de login muestra
un aviso de configuración pendiente en vez de fallar.

## Estructura

```
lib/
├── main.dart            # init de intl + Firebase tolerante a fallos
├── app.dart             # MaterialApp.router, tema MD3, locale es_CR
├── core/
│   ├── config/          # AppConfig (API_BASE_URL, claves de storage)
│   ├── network/         # ApiClient (dio), ApiException, ErrorCopy
│   ├── storage/         # UserSession + SessionStore (secure storage)
│   ├── router/          # go_router con guarda por rol
│   ├── theme/           # tokens MD3 de web/app/globals.css
│   ├── formatters/      # CRC y horas en America/Costa_Rica
│   ├── json/            # parseo de DateOnly / TimeOnly / normalización
│   ├── widgets/         # LoadingView, ErrorView, EmptyView, SectionCard
│   └── providers.dart   # session store, auth gateway, bootstrap de Firebase
└── features/
    ├── auth/            # login Google + controlador de sesión
    ├── catalogs/        # catálogos de plataforma (GET /api/catalogs)
    ├── shell/           # NavigationBar por rol + aviso de Admin
    ├── tutors/          # búsqueda, detalle y motor de reserva
    ├── reservations/    # reservas agrupadas y sesiones del tutor
    ├── checkout/        # SINPE: comprobante, timer y polling
    ├── reviews/         # calificar y editar reseñas
    ├── wallet/          # monedero del estudiante y ganancias del tutor
    ├── availability/    # matriz semanal de disponibilidad
    └── profile/         # perfil y foto del tutor
```

## Notas de build Android

- `compileSdk = 36` fijado en `android/app/build.gradle.kts`. El valor del scaffold
  (`flutter.compileSdkVersion`) puede apuntar más bajo y romper el build: varios
  plugins (`file_picker` 10.x → `flutter_plugin_android_lifecycle`) exigen 36.
- No bajar `file_picker` a la serie 8.x: compila contra API 34 y el `assembleRelease`
  falla aunque `flutter analyze` y `flutter test` estén en verde (ERR-FE en
  `.github/errors/frontend.md`).

## Puertas de calidad

```bash
dart format --set-exit-if-changed --output=none lib test
flutter analyze
flutter test
flutter build apk --release --dart-define=API_BASE_URL=<url>
flutter build ios --no-codesign --dart-define=API_BASE_URL=<url>
```

## Reglas que el cliente no puede romper

- `idempotencyKey` del bloque: `block-<uuid4>` (la columna es `varchar(100)`).
- `subject` obligatorio y presente en `tutor.subjects`.
- Bloques de 1 a `catalogs.maxBlockSessions` horas **consecutivas**.
- Los catálogos (instituciones, niveles, zonas horarias…) vienen de
  `GET /api/catalogs`; **nunca** se hardcodean aquí.
- Subida de archivos por los endpoints **multipart** existentes, no Vercel Blob.
