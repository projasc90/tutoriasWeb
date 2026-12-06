import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../config/app_config.dart';
import 'api_exception.dart';
import 'error_copy.dart';

/// Obtiene el JWT vigente. `null` = petición anónima.
typedef TokenProvider = Future<String?> Function();

/// Re-emite el JWT cuando la API responde 401. Devuelve el token nuevo o
/// `null` si ya no hay sesión recuperable.
typedef TokenRefresher = Future<String?> Function();

/// Cliente HTTP único de la app.
///
/// 1. Adjunta `Authorization: Bearer` cuando hay sesión.
/// 2. Normaliza **cualquier** fallo a [ApiException] con copy en español.
/// 3. Ante un 401 pide **una sola** re-emisión de token (semáforo) y reintenta
///    la petición una vez. La API no tiene refresh token: el refresher repite
///    el login silencioso con Google.
class ApiClient {
  ApiClient({required this._tokenProvider, this._tokenRefresher, Dio? dio})
    : _dio = dio ?? Dio() {
    _dio.options = BaseOptions(
      baseUrl: AppConfig.apiBaseUrl,
      connectTimeout: const Duration(seconds: 15),
      receiveTimeout: const Duration(seconds: 30),
      sendTimeout: const Duration(seconds: 60),
      headers: const {'Accept': 'application/json'},
      // Se valida el status a mano para conservar el body con `{ error }`.
      validateStatus: (_) => true,
    );
  }

  final Dio _dio;
  final TokenProvider _tokenProvider;
  final TokenRefresher? _tokenRefresher;
  Future<String?>? _refreshInFlight;

  Future<T> get<T>(
    String path, {
    Map<String, dynamic>? query,
    required T Function(dynamic json) decode,
  }) async {
    final json = await _send(
      (headers) => _dio.get<dynamic>(
        path,
        queryParameters: query,
        options: Options(headers: headers),
      ),
    );
    return decode(json);
  }

  Future<T> post<T>(
    String path, {
    Object? body,
    required T Function(dynamic json) decode,
  }) async {
    final json = await _send(
      (headers) => _dio.post<dynamic>(
        path,
        data: body,
        options: Options(headers: headers),
      ),
    );
    return decode(json);
  }

  Future<T> put<T>(
    String path, {
    Object? body,
    required T Function(dynamic json) decode,
  }) async {
    final json = await _send(
      (headers) => _dio.put<dynamic>(
        path,
        data: body,
        options: Options(headers: headers),
      ),
    );
    return decode(json);
  }

  Future<T> patch<T>(
    String path, {
    Object? body,
    required T Function(dynamic json) decode,
  }) async {
    final json = await _send(
      (headers) => _dio.patch<dynamic>(
        path,
        data: body,
        options: Options(headers: headers),
      ),
    );
    return decode(json);
  }

  /// Multipart (comprobante SINPE, foto de perfil, documentos del tutor).
  Future<T> postMultipart<T>(
    String path, {
    required String fieldName,
    required List<int> bytes,
    required String fileName,
    String? contentType,
    Map<String, String>? fields,
    required T Function(dynamic json) decode,
  }) async {
    final form = FormData();
    form.files.add(
      MapEntry(
        fieldName,
        MultipartFile.fromBytes(
          bytes,
          filename: fileName,
          contentType: contentType == null
              ? null
              : DioMediaType.parse(contentType),
        ),
      ),
    );
    fields?.forEach((key, value) => form.fields.add(MapEntry(key, value)));

    final json = await _send(
      (headers) => _dio.post<dynamic>(
        path,
        data: form,
        options: Options(headers: headers),
      ),
    );
    return decode(json);
  }

  /// Descarga binaria autenticada (comprobante de giro, foto de tutor).
  Future<List<int>> getBytes(String path) async {
    final headers = await _authHeaders();

    Response<List<int>> response;
    try {
      response = await _dio.get<List<int>>(
        path,
        options: Options(headers: headers, responseType: ResponseType.bytes),
      );
    } on DioException catch (error) {
      throw _networkError(error);
    }

    final status = response.statusCode ?? 0;

    if (status == 401) {
      final refreshed = await _tryRefresh();
      if (refreshed) {
        return getBytes(path);
      }
      throw const UnauthorizedException();
    }
    if (status < 200 || status >= 300) {
      throw _mapHttpError(status, response.data);
    }

    return response.data ?? const [];
  }

  Future<Map<String, String>> _authHeaders() async {
    final token = await _tokenProvider();
    return {
      if (token != null && token.isNotEmpty) 'Authorization': 'Bearer $token',
    };
  }

  Future<dynamic> _send(
    Future<Response<dynamic>> Function(Map<String, String> headers) request, {
    bool isRetry = false,
  }) async {
    late Response<dynamic> response;

    try {
      response = await request(await _authHeaders());
    } on DioException catch (error) {
      throw _networkError(error);
    }

    final status = response.statusCode ?? 0;

    if (status == 401) {
      if (!isRetry && await _tryRefresh()) {
        return _send(request, isRetry: true);
      }
      throw const UnauthorizedException();
    }

    if (status >= 200 && status < 300) {
      return response.data;
    }

    throw _mapHttpError(status, response.data);
  }

  /// Dispara la re-emisión (o se une a la que ya está en vuelo).
  /// Devuelve `true` si se obtuvo un token nuevo.
  Future<bool> _tryRefresh() async {
    if (_tokenRefresher == null) return false;

    final fresh = await (_refreshInFlight ??= _tokenRefresher().whenComplete(
      () => _refreshInFlight = null,
    ));

    return fresh != null && fresh.isNotEmpty;
  }

  ApiException _networkError(DioException error) {
    if (error.type == DioExceptionType.badResponse) {
      return _mapHttpError(
        error.response?.statusCode ?? 500,
        error.response?.data,
      );
    }
    if (error.type == DioExceptionType.connectionTimeout ||
        error.type == DioExceptionType.receiveTimeout ||
        error.type == DioExceptionType.sendTimeout) {
      return const NetworkException(
        'El servidor tardó demasiado en responder.',
      );
    }
    return const NetworkException();
  }

  ApiException _mapHttpError(int status, dynamic body) {
    final code = _readErrorCode(body);

    switch (status) {
      case 401:
        return const UnauthorizedException();
      case 403:
        // El body puede venir vacío: se decide por el status.
        final copy = ErrorCopy.forCode(
          code ?? 'FORBIDDEN',
          const {},
          'No tienes permiso.',
        );
        return ForbiddenException(copy);
      case 404:
        return const NotFoundException();
      default:
        if (status >= 500) {
          return ServerException(status, ErrorCopy.forStatus(status));
        }
        return ApiBusinessError(
          status,
          code ?? 'UNKNOWN',
          ErrorCopy.forStatus(status),
        );
    }
  }

  /// Extrae `error` del body, venga como `{error}` o dentro de `ProblemDetails`.
  String? _readErrorCode(dynamic body) {
    if (body == null) return null;

    if (body is String) {
      if (body.isEmpty) return null;
      try {
        return _readErrorCode(jsonDecode(body));
      } on FormatException {
        return null;
      }
    }

    if (body is Map) {
      final direct = body['error'];
      if (direct is String && direct.isNotEmpty) return direct;

      final extensions = body['extensions'];
      if (extensions is Map) {
        final nested = extensions['error'];
        if (nested is String && nested.isNotEmpty) return nested;
      }
    }

    return null;
  }
}

/// Cliente por defecto (anónimo). La capa de auth lo sustituye con los
/// callbacks reales de sesión.
final apiClientProvider = Provider<ApiClient>((ref) {
  return ApiClient(tokenProvider: () async => null);
});
