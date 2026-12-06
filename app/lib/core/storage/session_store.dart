import 'dart:convert';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import '../config/app_config.dart';

/// Sesión autenticada del usuario, tal como la devuelve `POST /api/auth/google`.
class UserSession {
  const UserSession({
    required this.id,
    required this.email,
    required this.fullName,
    required this.role,
    required this.token,
    required this.expiresAt,
    this.photoUrl,
  });

  final String id;
  final String email;
  final String fullName;

  /// `Estudiante` | `Tutor` | `Admin` (rol del JWT).
  final String role;
  final String token;

  /// Expiración del JWT (la API lo emite por 8 h).
  final DateTime expiresAt;
  final String? photoUrl;

  bool get isExpired => DateTime.now().toUtc().isAfter(expiresAt);

  bool get isStudent => role == 'Estudiante';
  bool get isTutor => role == 'Tutor';
  bool get isAdmin => role == 'Admin';

  /// Iniciales para el avatar cuando no hay foto.
  String get initials {
    final parts = fullName
        .trim()
        .split(RegExp(r'\s+'))
        .where((p) => p.isNotEmpty)
        .toList();
    if (parts.isEmpty) return '?';
    if (parts.length == 1) return parts.first.substring(0, 1).toUpperCase();
    return (parts.first.substring(0, 1) + parts[1].substring(0, 1))
        .toUpperCase();
  }

  UserSession copyWith({
    String? token,
    DateTime? expiresAt,
    String? fullName,
    String? photoUrl,
  }) {
    return UserSession(
      id: id,
      email: email,
      fullName: fullName ?? this.fullName,
      role: role,
      token: token ?? this.token,
      expiresAt: expiresAt ?? this.expiresAt,
      photoUrl: photoUrl ?? this.photoUrl,
    );
  }

  Map<String, dynamic> toJson() => {
    'id': id,
    'email': email,
    'fullName': fullName,
    'role': role,
    'token': token,
    'expiresAt': expiresAt.toIso8601String(),
    'photoUrl': photoUrl,
  };

  factory UserSession.fromJson(Map<String, dynamic> json) => UserSession(
    id: json['id'] as String,
    email: json['email'] as String,
    fullName: json['fullName'] as String,
    role: json['role'] as String,
    token: json['token'] as String,
    expiresAt: DateTime.parse(json['expiresAt'] as String).toUtc(),
    photoUrl: json['photoUrl'] as String?,
  );
}

/// Persistencia de la sesión en el llavero/keystore del dispositivo.
class SessionStore {
  SessionStore([FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  final FlutterSecureStorage _storage;

  Future<UserSession?> read() async {
    final raw = await _storage.read(key: AppConfig.sessionStorageKey);
    if (raw == null || raw.isEmpty) return null;

    try {
      return UserSession.fromJson(jsonDecode(raw) as Map<String, dynamic>);
    } on FormatException {
      await clear();
      return null;
    } on TypeError {
      await clear();
      return null;
    }
  }

  Future<void> write(UserSession session) => _storage.write(
    key: AppConfig.sessionStorageKey,
    value: jsonEncode(session.toJson()),
  );

  Future<void> clear() => _storage.delete(key: AppConfig.sessionStorageKey);
}
