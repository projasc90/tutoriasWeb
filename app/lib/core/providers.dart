import 'package:firebase_core/firebase_core.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/storage/session_store.dart';
import '../features/auth/data/auth_api.dart';
import '../features/auth/data/auth_gateway.dart';

/// Persistencia segura de la sesión.
final sessionStoreProvider = Provider<SessionStore>((ref) => SessionStore());

/// API de autenticación (Dio propio, sin Bearer).
final authApiProvider = Provider<AuthApi>((ref) => AuthApi());

/// Resultado de intentar arrancar Firebase al inicio.
///
/// `firebase_options.dart` y los archivos `google-services.json` /
/// `GoogleService-Info.plist` **no se versionan** (ADR-023). Si faltan, la app
/// arranca igual y el login muestra un mensaje accionable en lugar de crashear.
class FirebaseBootstrap {
  const FirebaseBootstrap({required this.available, this.error});

  final bool available;
  final String? error;
}

/// `true` una vez que Firebase se inicializó correctamente.
final firebaseBootstrapProvider = Provider<FirebaseBootstrap>((ref) {
  throw UnimplementedError('Se sobrescribe en main() tras initializeApp.');
});

/// Gateway de autenticación con Google.
final authGatewayProvider = Provider<AuthGateway>((ref) {
  final bootstrap = ref.watch(firebaseBootstrapProvider);
  return FirebaseAuthGateway(isAvailable: bootstrap.available);
});

/// ¿Firebase está operativo en esta compilación?
final isFirebaseReadyProvider = Provider<bool>((ref) {
  return ref.watch(firebaseBootstrapProvider).available;
});

/// Mensaje de configuración pendiente (para la pantalla de login).
final firebaseIssueProvider = Provider<String?>((ref) {
  return ref.watch(firebaseBootstrapProvider).error;
});

/// Inicializa Firebase sin lanzar si falta configuración.
Future<FirebaseBootstrap> initializeFirebaseSafely() async {
  try {
    if (Firebase.apps.isEmpty) {
      await Firebase.initializeApp();
    }
    return const FirebaseBootstrap(available: true);
  } on Exception catch (error) {
    return FirebaseBootstrap(
      available: false,
      error:
          'Firebase no está configurado: ${error.runtimeType}. '
          'Agrega google-services.json / GoogleService-Info.plist (ver README de app/).',
    );
  }
}
