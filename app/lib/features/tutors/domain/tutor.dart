import '../../../core/json/api_json.dart';

/// Tutor del directorio (`TutorDto` de la API).
class Tutor {
  const Tutor({
    required this.id,
    required this.name,
    required this.credentials,
    required this.institution,
    required this.rating,
    required this.reviews,
    required this.subjects,
    required this.priceCrc,
    required this.bio,
    required this.featured,
    this.specialization,
    this.nextSlotAt,
    this.photoUrl,
  });

  final String id;
  final String name;
  final String credentials;
  final String institution;
  final double rating;
  final int reviews;
  final List<String> subjects;
  final int priceCrc;
  final String bio;
  final bool featured;
  final String? specialization;
  final DateTime? nextSlotAt;

  /// Ruta relativa (`/api/tutors/{id}/photo`) o URL absoluta.
  final String? photoUrl;

  /// Sin reseñas se muestra «Nuevo» en lugar de la valoración.
  bool get isNew => reviews == 0;

  /// URL absoluta de la foto, o `null` si el tutor no tiene.
  String? photoPath() {
    final path = photoUrl;
    if (path == null || path.isEmpty) return null;
    return path;
  }

  factory Tutor.fromJson(Map<String, dynamic> json) {
    final subjects = json['subjects'];
    return Tutor(
      id: '${json['id']}',
      name: '${json['name']}',
      credentials: '${json['credentials']}',
      institution: '${json['institution']}',
      rating: (json['rating'] as num?)?.toDouble() ?? 0,
      reviews: (json['reviews'] as num?)?.toInt() ?? 0,
      subjects: subjects is List
          ? subjects.map((s) => '$s').toList(growable: false)
          : const [],
      priceCrc: (json['priceCrc'] as num?)?.toInt() ?? 0,
      bio: '${json['bio']}',
      featured: json['featured'] == true,
      specialization: json['specialization'] as String?,
      nextSlotAt: parseUtc(json['nextSlotAt']),
      photoUrl: json['photoUrl'] as String?,
    );
  }
}

/// Página de resultados del directorio (`PagedResult<TutorDto>`).
class TutorPage {
  const TutorPage({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
  });

  final List<Tutor> items;
  final int page;
  final int pageSize;
  final int totalCount;

  bool get hasMore => page * pageSize < totalCount;

  factory TutorPage.fromJson(Map<String, dynamic> json) {
    final items = json['items'];
    return TutorPage(
      items: items is List
          ? items
                .map((e) => Tutor.fromJson(e as Map<String, dynamic>))
                .toList(growable: false)
          : const [],
      page: (json['page'] as num?)?.toInt() ?? 1,
      pageSize: (json['pageSize'] as num?)?.toInt() ?? 12,
      totalCount: (json['totalCount'] as num?)?.toInt() ?? 0,
    );
  }
}

/// Filtros del directorio. Solo `institution`, `minRating` y rango de precio
/// filtran en el servidor; `level`/`availability` y el orden se aplican en el
/// cliente (igual que el web).
class TutorFilters {
  const TutorFilters({
    this.query = '',
    this.institution,
    this.minRating,
    this.priceMin,
    this.priceMax,
    this.level,
    this.availability,
    this.sort = TutorSort.relevance,
  });

  final String query;
  final String? institution;
  final double? minRating;
  final int? priceMin;
  final int? priceMax;
  final String? level;
  final String? availability;
  final TutorSort sort;

  TutorFilters copyWith({
    String? query,
    String? institution,
    double? minRating,
    int? priceMin,
    int? priceMax,
    String? level,
    String? availability,
    TutorSort? sort,
    bool clearInstitution = false,
    bool clearMinRating = false,
    bool clearPrice = false,
    bool clearLevel = false,
    bool clearAvailability = false,
  }) {
    return TutorFilters(
      query: query ?? this.query,
      institution: clearInstitution ? null : (institution ?? this.institution),
      minRating: clearMinRating ? null : (minRating ?? this.minRating),
      priceMin: clearPrice ? null : (priceMin ?? this.priceMin),
      priceMax: clearPrice ? null : (priceMax ?? this.priceMax),
      level: clearLevel ? null : (level ?? this.level),
      availability: clearAvailability
          ? null
          : (availability ?? this.availability),
      sort: sort ?? this.sort,
    );
  }

  Map<String, dynamic> toQuery(int page, int pageSize) => {
    if (query.trim().isNotEmpty) 'query': query.trim(),
    if (institution != null && institution!.isNotEmpty)
      'institution': institution,
    if (minRating != null) 'minRating': minRating,
    if (priceMin != null) 'priceMin': priceMin,
    if (priceMax != null) 'priceMax': priceMax,
    'page': page,
    'pageSize': pageSize,
  };
}

enum TutorSort {
  relevance('Relevancia'),
  rating('Mejor valorados'),
  reviews('Más reseñas'),
  priceAsc('Precio: menor a mayor'),
  priceDesc('Precio: mayor a menor');

  const TutorSort(this.label);

  final String label;
}

/// Slot reservable (`SlotDto`).
class Slot {
  const Slot({
    required this.id,
    required this.tutorId,
    required this.startAt,
    required this.endAt,
  });

  final String id;
  final String tutorId;
  final DateTime startAt;
  final DateTime endAt;

  factory Slot.fromJson(Map<String, dynamic> json) => Slot(
    id: '${json['id']}',
    tutorId: '${json['tutorId']}',
    startAt: parseUtcRequired(json['startAt']),
    endAt: parseUtcRequired(json['endAt']),
  );
}
