import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../domain/review.dart';
import 'reviews_providers.dart';

/// Reseñas públicas de un tutor, paginadas.
final tutorReviewsProvider = FutureProvider.family<ReviewPage, String>((
  ref,
  tutorId,
) {
  return ref.watch(reviewsApiProvider).forTutor(tutorId);
});
