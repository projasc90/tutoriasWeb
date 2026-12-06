import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/date_symbol_data_local.dart';

import 'app.dart';
import 'core/config/app_config.dart';
import 'core/providers.dart';

/// Punto de entrada.
///
/// Firebase se inicializa **sin lanzar** si falta configuración: la app arranca
/// y la pantalla de login explica qué archivo falta (ADR-023). Los archivos
/// `google-services.json` / `GoogleService-Info.plist` no se versionan.
Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Datos de locale para fechas y moneda en es_CR (intl).
  await initializeDateFormatting(AppConfig.locale);

  final bootstrap = await initializeFirebaseSafely();

  runApp(
    ProviderScope(
      overrides: [firebaseBootstrapProvider.overrideWithValue(bootstrap)],
      child: const TutHorasApp(),
    ),
  );
}
