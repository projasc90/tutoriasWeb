import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/core/network/api_client.dart';
import 'package:tuthoras_app/core/network/api_exception.dart';

/// Dio falso que devuelve respuestas preparadas, para probar el mapeo de errores
/// sin tocar la red.
class _FakeAdapter implements HttpClientAdapter {
  _FakeAdapter(this.statusCode, this.body);

  final int statusCode;
  final Object? body;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    return ResponseBody.fromString(
      body is String ? body! as String : '{}',
      statusCode,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

ApiClient _client({int status = 200, Object? body = '{}'}) {
  final dio = Dio()..httpClientAdapter = _FakeAdapter(status, body);
  return ApiClient(tokenProvider: () async => null, dio: dio);
}

void main() {
  group('ApiClient · mapeo de errores', () {
    test('200 deserializa con el decode provisto', () async {
      final client = _client(status: 200, body: '{"balanceCrc": 12500}');

      final value = await client.get<int>(
        '/api/wallet',
        decode: (json) => (json! as Map<String, dynamic>)['balanceCrc'] as int,
      );

      expect(value, 12500);
    });

    test('422 con {error} produce ApiBusinessError con el código', () async {
      final client = _client(
        status: 422,
        body: '{"error":"SLOT_IN_PAST_OR_SELF_BOOKING"}',
      );

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(
          isA<ApiBusinessError>().having(
            (e) => e.code,
            'code',
            'SLOT_IN_PAST_OR_SELF_BOOKING',
          ),
        ),
      );
    });

    test('404 produce NotFoundException', () async {
      final client = _client(status: 404, body: '');

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(isA<NotFoundException>()),
      );
    });

    test('403 con body vacío sigue siendo ForbiddenException', () async {
      // `Forbid()` sin esquema de challenge devuelve 403 sin cuerpo.
      final client = _client(status: 403, body: '');

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(isA<ForbiddenException>()),
      );
    });

    test('401 produce UnauthorizedException sin refresher', () async {
      final client = _client(status: 401, body: '');

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(isA<UnauthorizedException>()),
      );
    });

    test('500 produce ServerException', () async {
      final client = _client(status: 500, body: '{"title":"boom"}');

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(isA<ServerException>()),
      );
    });

    test('409 con error en ProblemDetails.extensions', () async {
      final client = _client(
        status: 409,
        body: '{"title":"Conflicto","extensions":{"error":"REVIEW_ALREADY_EXISTS"}}',
      );

      await expectLater(
        client.get<void>('/api/x', decode: (_) {}),
        throwsA(
          isA<ApiBusinessError>().having(
            (e) => e.code,
            'code',
            'REVIEW_ALREADY_EXISTS',
          ),
        ),
      );
    });
  });
}
