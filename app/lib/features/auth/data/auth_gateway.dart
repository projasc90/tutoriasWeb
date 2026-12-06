import 'package:firebase_auth/firebase_auth.dart';
import 'package:google_sign_in/google_sign_in.dart';

import '../../../core/network/api_exception.dart';

/// Resultado del intercambio con Google/Firebase.
class GoogleCredential {
  const GoogleCredential({
    required this.idToken,
    this.displayName,
    this.email,
    this.photoUrl,
  });

  /// ID token de **Firebase**, que es lo que valida `POST /api/auth/google`.
  final String idToken;
  final String? displayName;
  final String? email;
  final String? photoUrl;
}

/// Puerto de autenticación con Google.
///
/// Se abstrae para poder testear la app sin Firebase real.
abstract interface class AuthGateway {
  /// `true` si Firebase quedó inicializado con configuración válida.
  bool get isAvailable;

  /// Abre el selector de cuentas de Google y devuelve el ID token de Firebase.
  Future<GoogleCredential> signIn();

  /// Intenta re-emitir un ID token **sin** mostrar UI. `null` si no hay cuenta
  /// con sesión previa o si requiere interacción (la API no tiene refresh token).
  Future<GoogleCredential?> signInSilently();

  /// Cierra la sesión de Google y de Firebase.
  Future<void> signOut();
}

/// Implementación con `google_sign_in` + `firebase_auth` (ADR-013).
class FirebaseAuthGateway implements AuthGateway {
  FirebaseAuthGateway({required this.isAvailable, GoogleSignIn? googleSignIn})
    : _googleSignIn = googleSignIn ?? GoogleSignIn(scopes: const ['email']);

  @override
  final bool isAvailable;

  final GoogleSignIn _googleSignIn;

  @override
  Future<GoogleCredential> signIn() async {
    if (!isAvailable) {
      throw const ApiBusinessError(
        424,
        'FIREBASE_NOT_CONFIGURED',
        'Falta configurar Firebase en esta compilación.',
      );
    }

    final GoogleSignInAccount? account;
    try {
      account = await _googleSignIn.signIn();
    } on Exception {
      throw const ApiBusinessError(
        424,
        'GOOGLE_SIGN_IN_FAILED',
        'No pudimos abrir tu cuenta de Google.',
      );
    }

    if (account == null) {
      throw const ApiBusinessError(
        499,
        'GOOGLE_SIGN_IN_CANCELLED',
        'Cancelaste el inicio de sesión.',
      );
    }

    final authentication = await account.authentication;
    final googleIdToken = authentication.idToken;
    if (googleIdToken == null || googleIdToken.isEmpty) {
      throw const ApiBusinessError(
        424,
        'GOOGLE_SIGN_IN_FAILED',
        'Google no devolvió un token válido.',
      );
    }

    // Canjea el token de Google por un ID token de Firebase (lo que valida la API).
    final credential = GoogleAuthProvider.credential(idToken: googleIdToken);
    final userCredential = await FirebaseAuth.instance.signInWithCredential(
      credential,
    );
    final firebaseIdToken = await userCredential.user?.getIdToken();

    if (firebaseIdToken == null || firebaseIdToken.isEmpty) {
      throw const ApiBusinessError(
        424,
        'FIREBASE_TOKEN_MISSING',
        'No pudimos obtener el token de sesión.',
      );
    }

    final profile = userCredential.user;
    return GoogleCredential(
      idToken: firebaseIdToken,
      displayName: profile?.displayName ?? account.displayName,
      email: profile?.email ?? account.email,
      photoUrl: profile?.photoURL ?? account.photoUrl,
    );
  }

  @override
  Future<GoogleCredential?> signInSilently() async {
    if (!isAvailable) return null;

    try {
      final account = await _googleSignIn.signInSilently();
      if (account == null) return null;

      final authentication = await account.authentication;
      final googleIdToken = authentication.idToken;
      if (googleIdToken == null || googleIdToken.isEmpty) return null;

      final credential = GoogleAuthProvider.credential(idToken: googleIdToken);
      final userCredential = await FirebaseAuth.instance.signInWithCredential(
        credential,
      );
      final firebaseIdToken = await userCredential.user?.getIdToken(true);

      if (firebaseIdToken == null || firebaseIdToken.isEmpty) return null;

      return GoogleCredential(
        idToken: firebaseIdToken,
        displayName: userCredential.user?.displayName,
        email: userCredential.user?.email,
        photoUrl: userCredential.user?.photoURL,
      );
    } on Exception {
      return null;
    }
  }

  @override
  Future<void> signOut() async {
    await _googleSignIn.signOut();
    if (isAvailable) {
      await FirebaseAuth.instance.signOut();
    }
  }
}
