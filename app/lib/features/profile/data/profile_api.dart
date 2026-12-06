import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../domain/tutor_profile.dart';

/// Perfil propio del tutor y su foto.
class ProfileApi {
  const ProfileApi(this._client);

  final ApiClient _client;

  /// `null` si el usuario no tiene perfil de tutor (404).
  Future<TutorProfile?> get() async {
    try {
      return await _client.get(
        '/api/tutors/me/profile',
        decode: (json) => TutorProfile.fromJson(json as Map<String, dynamic>),
      );
    } on NotFoundException {
      return null;
    }
  }

  Future<TutorProfile> update(UpdateTutorProfilePayload payload) {
    return _client.put(
      '/api/tutors/me/profile',
      body: payload.toJson(),
      decode: (json) => TutorProfile.fromJson(json as Map<String, dynamic>),
    );
  }

  /// Sube la foto (multipart) y devuelve su URL pública.
  Future<String?> uploadPhoto({
    required List<int> bytes,
    required String fileName,
    required String contentType,
  }) {
    return _client.postMultipart(
      '/api/tutors/me/photo',
      fieldName: 'file',
      bytes: bytes,
      fileName: fileName,
      contentType: contentType,
      decode: (json) {
        final photoUrl = (json as Map<String, dynamic>)['photoUrl'];
        return photoUrl is String ? photoUrl : null;
      },
    );
  }
}
