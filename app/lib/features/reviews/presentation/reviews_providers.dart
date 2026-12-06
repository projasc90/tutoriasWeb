import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../auth/presentation/auth_controller.dart';
import '../data/reviews_api.dart';
import '../domain/review.dart';

final reviewsApiProvider = Provider<ReviewsApi>((ref) {
  return ReviewsApi(ref.watch(authenticatedApiClientProvider));
});

/// Reseñas propias, indexadas por `reservationId` para saber qué falta calificar.
final myReviewsProvider = FutureProvider<Map<String, MyReview>>((ref) async {
  final reviews = await ref.watch(reviewsApiProvider).mine();
  return {for (final review in reviews) review.reservationId: review};
});
