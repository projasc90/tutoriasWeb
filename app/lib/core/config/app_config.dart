import 'dart:io' show Platform;

import 'package:flutter/foundation.dart';

/// Configuración de entorno de la app.
///
/// La URL del API se inyecta por `--dart-define=API_BASE_URL=...` para no meter
/// entornos en el código. En desarrollo usa el host del emulador de Android
/// (`10.0.2.2`) o `localhost` en el simulador de iOS.
///
/// En release (`kReleaseMode`) la URL es **obligatoria**: sin ella el APK se
/// generaba apuntando en silencio a `10.0.2.2:5037` (el emulador del
/// desarrollador) y en el teléfono del usuario no había forma de entender por
/// qué no conectaba. `app-ci.yml` también falla si `APP_API_BASE_URL` está vacía.
abstract final class AppConfig {
  /// URL base del API .NET (sin `/api` final).
  static String get apiBaseUrl {
    const fromEnvironment = String.fromEnvironment('API_BASE_URL');
    if (fromEnvironment.isNotEmpty) return fromEnvironment;

    if (kReleaseMode) {
      throw StateError(
        'API_BASE_URL no definida en un build de release. Compila con '
        '--dart-define=API_BASE_URL=https://<api-publica> (el CI lo toma de '
        'la variable APP_API_BASE_URL).',
      );
    }

    if (kIsWeb) return 'http://localhost:5037';
    return Platform.isAndroid
        ? 'http://10.0.2.2:5037'
        : 'http://localhost:5037';
  }

  /// Locale único de la app (copy del producto en español de Costa Rica).
  static const String locale = 'es_CR';

  /// Zona horaria de presentación de fechas y horarios.
  static const String displayTimeZone = 'America/Costa_Rica';

  /// Clave del JWT en el almacenamiento seguro.
  static const String tokenStorageKey = 'tuthoras.jwt';

  /// Clave del resto de datos de sesión en el almacenamiento seguro.
  static const String sessionStorageKey = 'tuthoras.session';
}
