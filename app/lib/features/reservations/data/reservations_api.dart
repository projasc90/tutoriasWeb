import '../../../core/network/api_client.dart';
import '../domain/reservation.dart';

/// Acceso a reservas del estudiante y del tutor.
class ReservationsApi {
  const ReservationsApi(this._client);

  final ApiClient _client;

  /// Reservas del estudiante autenticado.
  Future<List<Reservation>> mine() =>
      _client.get('/api/reservations', decode: _decodeList);

  /// Sesiones del tutor autenticado (incluye el bloque «Por cerrar»).
  Future<List<Reservation>> tutorSessions() =>
      _client.get('/api/reservations/tutor-sessions', decode: _decodeList);

  Future<Reservation> byId(String id) => _client.get(
    '/api/reservations/$id',
    decode: (json) => Reservation.fromJson(json as Map<String, dynamic>),
  );

  /// Crea un bloque de 1–4 horas consecutivas con un único pago.
  Future<Reservation> createBlock(CreateBlockPayload payload) => _client.post(
    '/api/reservations/block',
    body: payload.toJson(),
    decode: (json) => Reservation.fromJson(json as Map<String, dynamic>),
  );

  Future<Reservation> cancel(String id) => _client.patch(
    '/api/reservations/$id/cancel',
    decode: (json) => Reservation.fromJson(json as Map<String, dynamic>),
  );

  /// El tutor cierra la sesión; dispara la liquidación.
  Future<void> complete(String id) =>
      _client.patch('/api/reservations/$id/complete', decode: (_) {});

  /// Reintenta crear el evento de Google Meet.
  Future<Reservation> retryMeet(String id) => _client.post(
    '/api/reservations/$id/meet',
    decode: (json) => Reservation.fromJson(json as Map<String, dynamic>),
  );

  /// Sube el archivo del comprobante (multipart) y devuelve su referencia.
  Future<ComprobanteAttachment> uploadComprobanteFile({
    required String reservationId,
    required List<int> bytes,
    required String fileName,
    required String contentType,
  }) {
    return _client.postMultipart(
      '/api/reservations/$reservationId/comprobante/file',
      fieldName: 'file',
      bytes: bytes,
      fileName: fileName,
      contentType: contentType,
      decode: (json) =>
          ComprobanteAttachment.fromJson(json as Map<String, dynamic>),
    );
  }

  /// Registra el número de referencia y el comprobante ya subido.
  Future<Reservation> submitComprobante(
    String reservationId,
    SubmitComprobantePayload payload,
  ) {
    return _client.post(
      '/api/reservations/$reservationId/comprobante',
      body: payload.toJson(),
      decode: (json) => Reservation.fromJson(json as Map<String, dynamic>),
    );
  }

  List<Reservation> _decodeList(dynamic json) {
    if (json is! List) return const [];
    return json
        .map((e) => Reservation.fromJson(e as Map<String, dynamic>))
        .toList(growable: false);
  }
}
