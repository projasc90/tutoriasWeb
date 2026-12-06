import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../domain/availability.dart';

/// Agenda del tutor autenticado.
class AvailabilityApi {
  const AvailabilityApi(this._client);

  final ApiClient _client;

  /// `null` si el usuario no tiene perfil de tutor (404).
  Future<AvailabilitySettings?> get() async {
    try {
      return await _client.get(
        '/api/tutors/me/availability',
        decode: (json) =>
            AvailabilitySettings.fromJson(json as Map<String, dynamic>),
      );
    } on NotFoundException {
      return null;
    }
  }

  /// Reemplazo completo de la agenda (no hay PATCH parcial).
  Future<void> replace(AvailabilitySettings settings) {
    return _client.put<void>(
      '/api/tutors/me/availability',
      body: settings.toJson(),
      decode: (_) {},
    );
  }
}
