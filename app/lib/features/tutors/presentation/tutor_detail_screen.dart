import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/router/app_router.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../reviews/domain/review.dart';
import '../../reviews/presentation/tutor_reviews_provider.dart';
import '../domain/tutor.dart';
import 'booking_sheet.dart';
import 'tutor_card.dart';
import 'tutors_providers.dart';

/// Perfil del tutor con materias, reseñas y acceso al motor de reserva.
class TutorDetailScreen extends ConsumerWidget {
  const TutorDetailScreen({required this.tutorId, super.key});

  final String tutorId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final tutorAsync = ref.watch(tutorDetailProvider(tutorId));

    return Scaffold(
      appBar: AppBar(
        title: const Text('Perfil del tutor'),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back_rounded),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(Routes.tutors),
        ),
      ),
      body: tutorAsync.when(
        loading: () => const LoadingView(message: 'Cargando perfil…'),
        error: (error, _) => ErrorView(
          message:
              '${error is Exception ? error : 'No pudimos cargar el perfil.'}',
          onRetry: () => ref.invalidate(tutorDetailProvider(tutorId)),
        ),
        data: (tutor) => _TutorDetailBody(tutor: tutor),
      ),
    );
  }
}

class _TutorDetailBody extends ConsumerWidget {
  const _TutorDetailBody({required this.tutor});

  final Tutor tutor;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final reviewsAsync = ref.watch(tutorReviewsProvider(tutor.id));

    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
      children: [
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            TutorAvatar(tutor: tutor, size: 72),
            const SizedBox(width: 16),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    tutor.name,
                    style: Theme.of(context).textTheme.headlineSmall,
                  ),
                  const SizedBox(height: 4),
                  Text(
                    '${tutor.credentials} · ${tutor.institution}',
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                  const SizedBox(height: 8),
                  Wrap(
                    spacing: 8,
                    runSpacing: 6,
                    children: [
                      const _Pill(
                        icon: Icons.verified_rounded,
                        label: 'Verificado',
                        color: AppColors.success,
                      ),
                      _Pill(
                        icon: Icons.star_rounded,
                        label: tutor.isNew
                            ? 'Nuevo'
                            : '${tutor.rating.toStringAsFixed(1)} (${tutor.reviews})',
                        color: AppColors.tertiary,
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
        const SizedBox(height: 20),
        SectionCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Tarifa', style: Theme.of(context).textTheme.labelSmall),
              const SizedBox(height: 4),
              Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Text(
                    Fmt.crc(tutor.priceCrc),
                    style: const TextStyle(
                      fontFamily: AppFonts.numeric,
                      fontSize: 28,
                      fontWeight: FontWeight.w700,
                      color: AppColors.onSurface,
                    ),
                  ),
                  const SizedBox(width: 6),
                  const Padding(
                    padding: EdgeInsets.only(bottom: 4),
                    child: Text(
                      '/ hora',
                      style: TextStyle(color: AppColors.onSurfaceVariant),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 14),
              FilledButton.icon(
                onPressed: () => _openBooking(context),
                icon: const Icon(Icons.event_available_rounded, size: 20),
                label: const Text('Reservar una sesión'),
              ),
            ],
          ),
        ),
        if (tutor.bio.isNotEmpty) ...[
          const SizedBox(height: 20),
          Text(
            'Enfoque pedagógico',
            style: Theme.of(context).textTheme.titleMedium,
          ),
          const SizedBox(height: 8),
          Text(
            tutor.bio,
            style: Theme.of(context).textTheme.bodyMedium
                ?.copyWith(height: 1.6),
          ),
        ],
        const SizedBox(height: 24),
        Text('Materias', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 10),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final subject in tutor.subjects)
              Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: 12,
                  vertical: 7,
                ),
                decoration: BoxDecoration(
                  color: AppColors.surfaceContainerLow,
                  borderRadius: BorderRadius.circular(AppRadii.md),
                ),
                child: Text(subject, style: const TextStyle(fontSize: 13)),
              ),
          ],
        ),
        const SizedBox(height: 24),
        Text('Reseñas', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 10),
        reviewsAsync.when(
          loading: () => const Padding(
            padding: EdgeInsets.symmetric(vertical: 20),
            child: Center(child: CircularProgressIndicator(strokeWidth: 2)),
          ),
          error: (_, __) => const Text('No pudimos cargar las reseñas.'),
          data: (page) {
            if (page.items.isEmpty) {
              return SectionCard(
                child: Text(
                  'Este tutor todavía no tiene reseñas.',
                  style: Theme.of(context).textTheme.bodyMedium,
                ),
              );
            }
            return Column(
              children: [
                for (final review in page.items) ...[
                  _ReviewTile(review: review),
                  const SizedBox(height: 10),
                ],
                if (page.hasMore)
                  Text(
                    'Mostrando ${page.items.length} de ${page.totalCount}',
                    style: Theme.of(context).textTheme.labelSmall,
                  ),
              ],
            );
          },
        ),
      ],
    );
  }

  void _openBooking(BuildContext context) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppColors.surface,
      builder: (_) => BookingSheet(tutor: tutor),
    );
  }
}

class _ReviewTile extends StatelessWidget {
  const _ReviewTile({required this.review});

  final Review review;

  @override
  Widget build(BuildContext context) {
    return SectionCard(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              StarsDisplay(stars: review.stars, size: 15),
              const Spacer(),
              Text(
                Fmt.shortDate(review.createdAt),
                style: Theme.of(context).textTheme.labelSmall,
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            review.studentDisplayName ?? 'Estudiante',
            style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
          ),
          if (review.comment?.isNotEmpty ?? false) ...[
            const SizedBox(height: 6),
            Text(
              review.comment!,
              style: Theme.of(context).textTheme.bodyMedium
                  ?.copyWith(height: 1.5),
            ),
          ],
        ],
      ),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill({required this.icon, required this.label, required this.color});

  final IconData icon;
  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 4),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.10),
        borderRadius: BorderRadius.circular(AppRadii.sm),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 13, color: color),
          const SizedBox(width: 4),
          Text(
            label,
            style: TextStyle(
              fontSize: 11,
              fontWeight: FontWeight.w600,
              color: color,
            ),
          ),
        ],
      ),
    );
  }
}
