import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/providers.dart';
import '../../../core/storage/session_store.dart';
import '../data/auth_api.dart';
import '../data/auth_gateway.dart';
import '../domain/auth_models.dart';

/// Estado de autenticación.
class AuthState {
  const AuthState({this.status = AuthStatus.loading, this.session, this.error});

  final AuthStatus status;
  final UserSession? session;
  final String? error;

  bool get isAuthenticated =>
      status == AuthStatus.authenticated && session != null;

  AuthState copyWith({
    AuthStatus? status,
    UserSession? session,
    String? error,
    bool clearSession = false,
    bool clearError = false,
  }) {
    return AuthState(
      status: status ?? this.status,
      session: clearSession ? null : (session ?? this.session),
      error: clearError ? null : (error ?? this.error),
    );
  }
}

enum AuthStatus { loading, authenticated, anonymous }

/// Orquesta la sesión: restauración, login, re-emisión silenciosa y logout.
class AuthController extends Notifier<AuthState> {
  late final SessionStore _store;
  late final AuthApi _api;
  late final AuthGateway _gateway;

  @override
  AuthState build() {
    _store = ref.watch(sessionStoreProvider);
    _api = ref.watch(authApiProvider);
    _gateway = ref.watch(authGatewayProvider);

    // Restauración diferida: no bloquear el primer frame.
    Future<void>.microtask(restore);
    return const AuthState();
  }

  /// Carga la sesión guardada y descarta tokens ya vencidos.
  Future<void> restore() async {
    try {
      final stored = await _store.read();
      if (stored == null) {
        state = state.copyWith(
          status: AuthStatus.anonymous,
          clearSession: true,
        );
        return;
      }

      final claims = JwtClaims.decode(stored.token);
      if (claims.isExpired) {
        // Intento de re-emisión silenciosa; si falla, a login.
        final refreshed = await _silentRefresh();
        if (refreshed != null) {
          state = AuthState(
            status: AuthStatus.authenticated,
            session: refreshed,
          );
          return;
        }
        await _store.clear();
        state = const AuthState(status: AuthStatus.anonymous);
        return;
      }

      state = AuthState(status: AuthStatus.authenticated, session: stored);
    } on Exception {
      state = const AuthState(status: AuthStatus.anonymous);
    }
  }

  /// Abre el flujo de Google y canjea el ID token en la API.
  Future<bool> signInWithGoogle() async {
    state = state.copyWith(status: AuthStatus.loading, clearError: true);
    try {
      final credential = await _gateway.signIn();
      final response = await _api.googleLogin(credential.idToken);
      final session = await _toSession(response, credential.photoUrl);
      await _store.write(session);
      state = AuthState(status: AuthStatus.authenticated, session: session);
      return true;
    } on ApiBusinessError catch (error) {
      state = AuthState(status: AuthStatus.anonymous, error: error.message);
      return false;
    } on ApiException catch (error) {
      state = AuthState(status: AuthStatus.anonymous, error: error.message);
      return false;
    }
  }

  /// Cierra sesión y borra la sesión persistida.
  Future<void> signOut() async {
    await _store.clear();
    try {
      await _gateway.signOut();
    } on Exception {
      // El logout local ya se hizo; un fallo de Google no debe bloquear.
    }
    state = const AuthState(status: AuthStatus.anonymous);
  }

  /// Re-emite el JWT cuando la API responde 401. Lo invoca el [ApiClient].
  Future<String?> refreshToken() async {
    final current = state.session;
    if (current == null) return null;

    final refreshed = await _silentRefresh(fallback: current);
    if (refreshed == null) {
      await _store.clear();
      state = const AuthState(status: AuthStatus.anonymous);
      return null;
    }

    state = AuthState(status: AuthStatus.authenticated, session: refreshed);
    return refreshed.token;
  }

  /// Ajusta la foto del usuario tras subirla (perfil de tutor).
  Future<void> updatePhotoUrl(String? photoUrl) async {
    final session = state.session;
    if (session == null || photoUrl == null) return;

    final updated = session.copyWith(photoUrl: photoUrl);
    await _store.write(updated);
    state = state.copyWith(session: updated);
  }

  Future<UserSession?> _silentRefresh({UserSession? fallback}) async {
    if (!_gateway.isAvailable) return null;

    try {
      final credential = await _gateway.signInSilently();
      if (credential == null) return null;

      final response = await _api.googleLogin(credential.idToken);
      final session = await _toSession(
        response,
        credential.photoUrl ?? fallback?.photoUrl,
      );
      await _store.write(session);
      return session;
    } on Exception {
      return null;
    }
  }

  Future<UserSession> _toSession(
    AuthResponse response,
    String? fallbackPhoto,
  ) async {
    final claims = JwtClaims.decode(response.token);
    final expiration =
        claims.expiration ??
        DateTime.now().toUtc().add(const Duration(hours: 8));

    return UserSession(
      id: response.id,
      email: response.email,
      fullName: response.fullName,
      role: claims.role ?? response.role,
      token: response.token,
      expiresAt: expiration,
      photoUrl: response.photoUrl ?? fallbackPhoto,
    );
  }
}

final authControllerProvider = NotifierProvider<AuthController, AuthState>(
  AuthController.new,
);

/// Solo la sesión, para widgets que no necesitan el status.
final currentSessionProvider = Provider<UserSession?>((ref) {
  return ref.watch(authControllerProvider).session;
});

/// Token vigente para el [ApiClient].
final authTokenProvider = FutureProvider<String?>((ref) async {
  final session = ref.watch(currentSessionProvider);
  return session?.token;
});

/// Cliente autenticado: inyecta el token y el refresher de la sesión.
final authenticatedApiClientProvider = Provider<ApiClient>((ref) {
  return ApiClient(
    tokenProvider: () async => ref.read(currentSessionProvider)?.token,
    tokenRefresher: () =>
        ref.read(authControllerProvider.notifier).refreshToken(),
  );
});

/// `true` si Firebase quedó configurado en esta compilación.
final firebaseAvailableProvider = Provider<bool>((ref) {
  return ref.watch(authGatewayProvider).isAvailable;
});
