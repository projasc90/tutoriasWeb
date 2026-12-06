/// Perfil del tutor autenticado (`TutorProfileResponse`).
class TutorProfile {
  const TutorProfile({
    required this.id,
    required this.name,
    required this.credentials,
    required this.institution,
    required this.bio,
    required this.subjects,
    required this.priceCrc,
    required this.priceUsd,
    required this.verificationStatus,
    this.specialization,
    this.rejectionReason,
    this.photoUrl,
  });

  final String id;
  final String name;
  final String credentials;
  final String? specialization;
  final String institution;
  final String bio;
  final List<String> subjects;
  final int priceCrc;
  final int priceUsd;
  final String verificationStatus;
  final String? rejectionReason;
  final String? photoUrl;

  bool get isVerified => verificationStatus == 'Verified';
  bool get isRejected => verificationStatus == 'Rejected';

  String get verificationLabel {
    switch (verificationStatus) {
      case 'Verified':
        return 'Verificado';
      case 'Rejected':
        return 'Rechazado';
      case 'Pending':
      default:
        return 'En revisión';
    }
  }

  factory TutorProfile.fromJson(Map<String, dynamic> json) {
    final subjects = json['subjects'];
    return TutorProfile(
      id: '${json['id']}',
      name: '${json['name']}',
      credentials: '${json['credentials']}',
      specialization: json['specialization'] as String?,
      institution: '${json['institution']}',
      bio: '${json['bio']}',
      subjects: subjects is List
          ? subjects.map((s) => '$s').toList(growable: false)
          : const [],
      priceCrc: (json['priceCrc'] as num?)?.toInt() ?? 0,
      priceUsd: (json['priceUsd'] as num?)?.toInt() ?? 0,
      verificationStatus: '${json['verificationStatus']}',
      rejectionReason: json['rejectionReason'] as String?,
      photoUrl: json['photoUrl'] as String?,
    );
  }
}

/// Cuerpo de `PUT /api/tutors/me/profile`.
///
/// `priceUsd` es obligatorio en el contrato pero invisible en la UI: se deriva
/// de `priceCrc` con el tipo de cambio de los catálogos.
class UpdateTutorProfilePayload {
  const UpdateTutorProfilePayload({
    required this.credentials,
    required this.institution,
    required this.bio,
    required this.subjects,
    required this.priceCrc,
    required this.priceUsd,
    this.specialization,
  });

  final String credentials;
  final String? specialization;
  final String institution;
  final String bio;
  final List<String> subjects;
  final int priceCrc;
  final int priceUsd;

  Map<String, dynamic> toJson() => {
    'credentials': credentials,
    'specialization': specialization,
    'institution': institution,
    'bio': bio,
    'subjects': subjects,
    'priceCrc': priceCrc,
    'priceUsd': priceUsd,
  };

  /// Construye el payload desde el perfil, recalculando el precio de referencia.
  factory UpdateTutorProfilePayload.from({
    required TutorProfile profile,
    required String credentials,
    required String? specialization,
    required String institution,
    required String bio,
    required List<String> subjects,
    required int priceCrc,
    required int crcPerUsd,
  }) {
    final usd = crcPerUsd <= 0
        ? 1
        : (priceCrc / crcPerUsd).round().clamp(1, 100);
    return UpdateTutorProfilePayload(
      credentials: credentials,
      specialization: specialization,
      institution: institution,
      bio: bio,
      subjects: subjects,
      priceCrc: priceCrc,
      priceUsd: usd,
    );
  }
}
