import 'package:dio/dio.dart';

import '../../../core/config/app_config.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../domain/auth_models.dart';

/// Login con Google.
///
/// Flujo: Google Sign-In obtiene el `idToken` → Firebase Auth lo canjea (para
/// mantener la sesión de Firebase viva) → la API valida el ID token y emite su
/// propio JWT de 8 h. No hay refresh token: el «refresco» es repetir este
/// mismo POST con un `idToken` fresco.
///
/// Usa un [Dio] **propio**, sin Bearer ni interceptor de reintento: si el
/// refresco pasara por el cliente autenticado, un 401 encadenaría refrescos
/// infinitos (o bloquearía el semáforo de re-emisión).
class AuthApi {
  AuthApi({Dio? dio})
    : _dio =
          dio ??
          Dio(
            BaseOptions(
              baseUrl: AppConfig.apiBaseUrl,
              connectTimeout: const Duration(seconds: 15),
              receiveTimeout: const Duration(seconds: 20),
              validateStatus: (_) => true,
            ),
          );

  final Dio _dio;

  Future<AuthResponse> googleLogin(String idToken) async {
    Response<dynamic> response;
    try {
      response = await _dio.post<dynamic>(
        '/api/auth/google',
        data: {'idToken': idToken},
      );
    } on DioException {
      throw const NetworkException();
    }

    final status = response.statusCode ?? 0;
    if (status >= 200 && status < 300) {
      return AuthResponse.fromJson(response.data as Map<String, dynamic>);
    }

    final code = _readCode(response.data);

    if (status == 401 || status == 403) {
      if (code == 'ACCOUNT_DISABLED') {
        throw ApiBusinessError(403, code!, 'Tu cuenta está desactivada.');
      }
      throw const UnauthorizedException(
        'No pudimos validar tu cuenta de Google.',
      );
    }

    throw ApiBusinessError(
      status,
      code ?? 'UNKNOWN',
      ErrorCopy.forStatus(status),
    );
  }

  String? _readCode(dynamic body) {
    if (body is Map) {
      final code = body['error'];
      if (code is String && code.isNotEmpty) return code;
    }
    return null;
  }
}
