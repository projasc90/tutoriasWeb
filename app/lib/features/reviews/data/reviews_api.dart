import '../../../core/network/api_client.dart';
import '../domain/review.dart';

/// Reseñas de tutores.
class ReviewsApi {
  const ReviewsApi(this._client);

  final ApiClient _client;

  Future<ReviewPage> forTutor(
    String tutorId, {
    int page = 1,
    int pageSize = 5,
  }) {
    return _client.get(
      '/api/reviews/tutor/$tutorId',
      query: {'page': page, 'pageSize': pageSize},
      decode: (json) => ReviewPage.fromJson(json as Map<String, dynamic>),
    );
  }

  Future<List<MyReview>> mine() => _client.get(
    '/api/reviews/mine',
    decode: (json) {
      if (json is! List) return const <MyReview>[];
      return json
          .map((e) => MyReview.fromJson(e as Map<String, dynamic>))
          .toList(growable: false);
    },
  );

  Future<MyReview> create({
    required String reservationId,
    required int stars,
    String? comment,
  }) {
    return _client.post(
      '/api/reviews',
      body: {
        'reservationId': reservationId,
        'stars': stars,
        if (comment != null && comment.isNotEmpty) 'comment': comment,
      },
      decode: (json) => MyReview.fromJson(json as Map<String, dynamic>),
    );
  }

  Future<MyReview> update({
    required String reviewId,
    required int stars,
    String? comment,
  }) {
    return _client.put(
      '/api/reviews/$reviewId',
      body: {
        'stars': stars,
        if (comment != null && comment.isNotEmpty) 'comment': comment,
      },
      decode: (json) => MyReview.fromJson(json as Map<String, dynamic>),
    );
  }
}
