import 'dart:convert';

/// Respuesta de `POST /api/auth/google` (`AuthResponse`).
class AuthResponse {
  const AuthResponse({
    required this.id,
    required this.email,
    required this.fullName,
    required this.role,
    required this.token,
    this.photoUrl,
  });

  final String id;
  final String email;
  final String fullName;
  final String role;
  final String token;
  final String? photoUrl;

  factory AuthResponse.fromJson(Map<String, dynamic> json) => AuthResponse(
    id: '${json['id']}',
    email: '${json['email']}',
    fullName: '${json['fullName']}',
    role: '${json['role']}',
    token: '${json['token']}',
    photoUrl: json['photoUrl'] as String?,
  );
}

/// Claims del JWT que interesan al cliente.
///
/// La firma la valida el backend; aquí solo se lee `exp` y el rol para no
/// lanzar peticiones condenadas a 401.
class JwtClaims {
  const JwtClaims({this.expiration, this.role});

  final DateTime? expiration;
  final String? role;

  bool get isExpired =>
      expiration != null && DateTime.now().toUtc().isAfter(expiration!);

  /// Decodifica el payload sin verificar la firma.
  factory JwtClaims.decode(String token) {
    final parts = token.split('.');
    if (parts.length != 3) return const JwtClaims();

    try {
      final payload = base64Url.normalize(parts[1]);
      final json = jsonDecode(utf8.decode(base64Url.decode(payload)));
      if (json is! Map<String, dynamic>) return const JwtClaims();

      const roleClaim =
          'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
      final role = json[roleClaim] ?? json['role'];

      final exp = json['exp'];
      final expiration = exp is num
          ? DateTime.fromMillisecondsSinceEpoch(exp.toInt() * 1000, isUtc: true)
          : null;

      return JwtClaims(
        expiration: expiration,
        role: role is String && role.isNotEmpty ? role : null,
      );
    } on FormatException {
      return const JwtClaims();
    }
  }
}
