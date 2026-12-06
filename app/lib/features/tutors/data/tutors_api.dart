import '../../../core/network/api_client.dart';
import '../domain/tutor.dart';

/// Acceso al directorio de tutores y a sus slots.
class TutorsApi {
  const TutorsApi(this._client);

  final ApiClient _client;

  Future<TutorPage> search(TutorFilters filters, int page, int pageSize) {
    return _client.get(
      '/api/tutors',
      query: filters.toQuery(page, pageSize),
      decode: (json) => TutorPage.fromJson(json as Map<String, dynamic>),
    );
  }

  Future<Tutor> byId(String id) {
    return _client.get(
      '/api/tutors/$id',
      decode: (json) => Tutor.fromJson(json as Map<String, dynamic>),
    );
  }

  /// Slots reservables. Sin rango, la API usa el horizonte de `booking-rules`.
  Future<List<Slot>> slots(String tutorId, {DateTime? from, DateTime? to}) {
    return _client.get(
      '/api/tutors/$tutorId/slots',
      query: {
        if (from != null) 'from': from.toUtc().toIso8601String(),
        if (to != null) 'to': to.toUtc().toIso8601String(),
      },
      decode: (json) {
        if (json is! List) return const <Slot>[];
        return json
            .map((e) => Slot.fromJson(e as Map<String, dynamic>))
            .toList(growable: false);
      },
    );
  }
}
