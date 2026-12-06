import '../../../core/json/api_json.dart';

/// Reseña pública (`ReviewDto`).
class Review {
  const Review({
    required this.id,
    required this.tutorId,
    required this.stars,
    required this.createdAt,
    this.comment,
    this.studentDisplayName,
    this.updatedAt,
  });

  final String id;
  final String tutorId;
  final int stars;
  final DateTime createdAt;
  final String? comment;
  final String? studentDisplayName;
  final DateTime? updatedAt;

  factory Review.fromJson(Map<String, dynamic> json) => Review(
    id: '${json['id']}',
    tutorId: '${json['tutorId']}',
    stars: (json['stars'] as num?)?.toInt() ?? 0,
    createdAt: parseUtcRequired(json['createdAt']),
    comment: json['comment'] as String?,
    studentDisplayName: json['studentDisplayName'] as String?,
    updatedAt: parseUtc(json['updatedAt']),
  );
}

/// Reseña propia (`MyReviewDto`): permite saber qué sesiones ya calificó.
class MyReview {
  const MyReview({
    required this.id,
    required this.reservationId,
    required this.tutorId,
    required this.stars,
    required this.createdAt,
    this.comment,
    this.updatedAt,
  });

  final String id;
  final String reservationId;
  final String tutorId;
  final int stars;
  final DateTime createdAt;
  final String? comment;
  final DateTime? updatedAt;

  /// Se puede editar dentro de las 24 h desde su creación.
  bool get isEditable =>
      DateTime.now().toUtc().isBefore(createdAt.add(const Duration(hours: 24)));

  factory MyReview.fromJson(Map<String, dynamic> json) => MyReview(
    id: '${json['id']}',
    reservationId: '${json['reservationId']}',
    tutorId: '${json['tutorId']}',
    stars: (json['stars'] as num?)?.toInt() ?? 0,
    createdAt: parseUtcRequired(json['createdAt']),
    comment: json['comment'] as String?,
    updatedAt: parseUtc(json['updatedAt']),
  );
}

/// Página de reseñas públicas.
class ReviewPage {
  const ReviewPage({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
  });

  final List<Review> items;
  final int page;
  final int pageSize;
  final int totalCount;

  bool get hasMore => page * pageSize < totalCount;

  factory ReviewPage.fromJson(Map<String, dynamic> json) {
    final items = json['items'];
    return ReviewPage(
      items: items is List
          ? items
                .map((e) => Review.fromJson(e as Map<String, dynamic>))
                .toList(growable: false)
          : const [],
      page: (json['page'] as num?)?.toInt() ?? 1,
      pageSize: (json['pageSize'] as num?)?.toInt() ?? 5,
      totalCount: (json['totalCount'] as num?)?.toInt() ?? 0,
    );
  }
}
