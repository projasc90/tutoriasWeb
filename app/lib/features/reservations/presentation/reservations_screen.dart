import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/router/app_router.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../auth/presentation/auth_controller.dart';
import '../../checkout/presentation/checkout_screen.dart';
import '../../reviews/domain/review.dart';
import '../../reviews/presentation/reviews_providers.dart';
import '../../reviews/presentation/review_sheet.dart';
import '../../wallet/domain/wallet.dart';
import '../../wallet/presentation/wallet_providers.dart';
import '../data/reservations_api.dart';
import '../domain/reservation.dart';
import '../domain/session_groups.dart';
import 'status_tone.dart';

final myReservationsProvider = FutureProvider<List<Reservation>>((ref) {
  return ReservationsApi(ref.watch(authenticatedApiClientProvider)).mine();
});

/// Reservas del estudiante agrupadas por bloque, con acciones disponibles.
class ReservationsScreen extends ConsumerWidget {
  const ReservationsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final reservations = ref.watch(myReservationsProvider);
    final myReviews = ref.watch(myReviewsProvider).valueOrNull ?? const {};
    final rules =
        ref.watch(bookingRulesProvider).valueOrNull ?? BookingRules.fallback;

    return Scaffold(
      appBar: AppBar(title: const Text('Mis tutorías')),
      body: reservations.when(
        loading: () => const LoadingView(message: 'Cargando tus tutorías…'),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tus reservas.',
          onRetry: () => ref.invalidate(myReservationsProvider),
        ),
        data: (items) {
          if (items.isEmpty) {
            return EmptyView(
              icon: Icons.event_note_rounded,
              title: 'Aún no tienes tutorías',
              description: 'Busca un tutor y reserva tu primera sesión.',
              action: FilledButton(
                onPressed: () => context.go(Routes.tutors),
                child: const Text('Buscar tutores'),
              ),
            );
          }

          final groups = groupSessions(
            items,
            isTutor: false,
            reviewIdByReservation: {
              for (final entry in myReviews.entries) entry.key: entry.value.id,
            },
          );

          return RefreshIndicator(
            onRefresh: () async {
              ref.invalidate(myReservationsProvider);
              ref.invalidate(myReviewsProvider);
            },
            child: ListView(
              padding: const EdgeInsets.fromLTRB(20, 8, 20, 28),
              children: [
                for (final block in SessionBlock.values) ...[
                  if (groups.any((g) => g.block == block))
                    _BlockSection(
                      block: block,
                      entries: groups.where((g) => g.block == block).toList(),
                      rules: rules,
                      reviews: myReviews,
                    ),
                ],
              ],
            ),
          );
        },
      ),
    );
  }
}

class _BlockSection extends ConsumerWidget {
  const _BlockSection({
    required this.block,
    required this.entries,
    required this.rules,
    required this.reviews,
  });

  final SessionBlock block;
  final List<SessionEntry> entries;
  final BookingRules rules;
  final Map<String, MyReview> reviews;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(2, 18, 2, 10),
          child: Row(
            children: [
              Text(block.label, style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(width: 8),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 2),
                decoration: BoxDecoration(
                  color: AppColors.surfaceContainer,
                  borderRadius: BorderRadius.circular(AppRadii.xs),
                ),
                child: Text(
                  '${entries.length}',
                  style: const TextStyle(
                    fontSize: 11,
                    fontWeight: FontWeight.w600,
                    fontFamily: AppFonts.numeric,
                  ),
                ),
              ),
            ],
          ),
        ),
        for (final entry in entries) ...[
          _ReservationCard(
            entry: entry,
            rules: rules,
            review: reviews[entry.reservation.id],
          ),
          const SizedBox(height: 12),
        ],
      ],
    );
  }
}

class _ReservationCard extends ConsumerStatefulWidget {
  const _ReservationCard({
    required this.entry,
    required this.rules,
    this.review,
  });

  final SessionEntry entry;
  final BookingRules rules;
  final MyReview? review;

  @override
  ConsumerState<_ReservationCard> createState() => _ReservationCardState();
}

class _ReservationCardState extends ConsumerState<_ReservationCard> {
  bool _busy = false;

  Reservation get reservation => widget.entry.reservation;

  Future<void> _cancel() async {
    final creditsWallet = widget.rules.creditsWallet(reservation.startAt);
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('¿Cancelar la reserva?'),
        content: Text(
          creditsWallet
              ? 'Cancelas con más de ${widget.rules.noticeHours} h de '
                    'anticipación: el monto se acredita a tu monedero.'
              : 'Cancelas con menos de ${widget.rules.noticeHours} h: '
                    'no hay reembolso ni crédito.',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Conservar'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Cancelar reserva'),
          ),
        ],
      ),
    );

    if (confirmed != true) return;

    setState(() => _busy = true);
    try {
      await ReservationsApi(ref.read(authenticatedApiClientProvider))
          .cancel(reservation.id);
      ref.invalidate(myReservationsProvider);
      ref.invalidate(walletBalanceProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            creditsWallet
                ? 'Reserva cancelada. Crédito acreditado al monedero.'
                : 'Reserva cancelada.',
          ),
        ),
      );
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _completePayment() async {
    final fresh = await ReservationsApi(
      ref.read(authenticatedApiClientProvider),
    ).byId(reservation.id);

    if (!mounted) return;
    await showDialog<void>(
      context: context,
      barrierDismissible: false,
      builder: (_) => CheckoutScreen(reservation: fresh),
    );
    ref.invalidate(myReservationsProvider);
  }

  Future<void> _review() async {
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppColors.surface,
      builder: (_) =>
          ReviewSheet(reservation: reservation, existing: widget.review),
    );
    ref.invalidate(myReviewsProvider);
    ref.invalidate(myReservationsProvider);
  }

  @override
  Widget build(BuildContext context) {
    final tone = statusTone(reservation.status);

    return SectionCard(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  reservation.tutorName,
                  style: Theme.of(context).textTheme.titleMedium,
                ),
              ),
              StatusBadge(
                label: tone.label,
                foreground: tone.fg,
                background: tone.bg,
              ),
            ],
          ),
          const SizedBox(height: 8),
          _InfoRow(
            icon: Icons.calendar_today_rounded,
            text: Fmt.longDate(reservation.startAt),
          ),
          const SizedBox(height: 4),
          _InfoRow(
            icon: Icons.schedule_rounded,
            text: Fmt.timeRange(reservation.startAt, reservation.endAt),
            numeric: true,
          ),
          if (reservation.subject?.isNotEmpty ?? false) ...[
            const SizedBox(height: 4),
            _InfoRow(icon: Icons.menu_book_rounded, text: reservation.subject!),
          ],
          if (reservation.group != null) ...[
            const SizedBox(height: 4),
            _InfoRow(
              icon: Icons.layers_rounded,
              text:
                  '${reservation.group!.sessionCount} horas · '
                  '${Fmt.crc(reservation.group!.totalCrc)}',
              numeric: true,
            ),
          ],
          const SizedBox(height: 12),
          Row(
            children: [
              Text(
                Fmt.crc(reservation.priceCrc),
                style: const TextStyle(
                  fontFamily: AppFonts.numeric,
                  fontSize: 16,
                  fontWeight: FontWeight.w700,
                ),
              ),
              const Spacer(),
              if (_busy)
                const SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              else
                ..._actions(context),
            ],
          ),
        ],
      ),
    );
  }

  List<Widget> _actions(BuildContext context) {
    final status = reservation.status;

    if (status == ReservationStatus.pendingPayment) {
      return [
        TextButton(onPressed: _cancel, child: const Text('Cancelar')),
        const SizedBox(width: 6),
        FilledButton(
          onPressed: _completePayment,
          style: FilledButton.styleFrom(minimumSize: const Size(0, 40)),
          child: const Text('Completar pago'),
        ),
      ];
    }

    if (status == ReservationStatus.confirmed) {
      return [
        if (reservation.canJoin)
          TextButton.icon(
            onPressed: () => launchUrl(
              Uri.parse(reservation.meetLink!),
              mode: LaunchMode.externalApplication,
            ),
            icon: const Icon(Icons.video_call_rounded, size: 18),
            label: const Text('Unirme'),
          ),
        if (reservation.canReview)
          widget.review == null
              ? FilledButton(
                  onPressed: _review,
                  style: FilledButton.styleFrom(minimumSize: const Size(0, 40)),
                  child: const Text('Calificar'),
                )
              : TextButton(
                  onPressed: widget.review!.isEditable ? _review : null,
                  child: Text(
                    widget.review!.isEditable ? 'Editar reseña' : 'Calificada',
                  ),
                ),
        if (!reservation.canJoin && !reservation.canReview)
          TextButton(onPressed: _cancel, child: const Text('Cancelar')),
      ];
    }

    if (status == ReservationStatus.completed) {
      return [
        widget.review == null
            ? FilledButton(
                onPressed: _review,
                style: FilledButton.styleFrom(minimumSize: const Size(0, 40)),
                child: const Text('Calificar'),
              )
            : TextButton(
                onPressed: widget.review!.isEditable ? _review : null,
                child: Text(
                  widget.review!.isEditable ? 'Editar reseña' : 'Calificada',
                ),
              ),
      ];
    }

    return const [];
  }
}

class _InfoRow extends StatelessWidget {
  const _InfoRow({
    required this.icon,
    required this.text,
    this.numeric = false,
  });

  final IconData icon;
  final String text;
  final bool numeric;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, size: 15, color: AppColors.onSurfaceVariant),
        const SizedBox(width: 8),
        Expanded(
          child: Text(
            text,
            style: TextStyle(
              fontSize: 13,
              fontFamily: numeric ? AppFonts.numeric : AppFonts.body,
              color: AppColors.onSurface,
            ),
          ),
        ),
      ],
    );
  }
}
