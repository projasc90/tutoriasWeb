import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../auth/presentation/auth_controller.dart';
import '../data/reservations_api.dart';
import '../domain/reservation.dart';
import '../domain/session_groups.dart';
import 'status_tone.dart';

final tutorSessionsProvider = FutureProvider<List<Reservation>>((ref) {
  return ReservationsApi(ref.watch(authenticatedApiClientProvider))
      .tutorSessions();
});

/// Bandeja de sesiones del tutor, con el bloque «Por cerrar» y el cierre manual.
class TutorSessionsScreen extends ConsumerWidget {
  const TutorSessionsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final sessions = ref.watch(tutorSessionsProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Sesiones')),
      body: sessions.when(
        loading: () => const LoadingView(message: 'Cargando sesiones…'),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tus sesiones.',
          onRetry: () => ref.invalidate(tutorSessionsProvider),
        ),
        data: (items) {
          if (items.isEmpty) {
            return const EmptyView(
              icon: Icons.view_agenda_rounded,
              title: 'Sin sesiones todavía',
              description: 'Cuando un estudiante reserve contigo, la sesión aparecerá aquí.',
            );
          }

          final groups = groupSessions(items, isTutor: true);

          return RefreshIndicator(
            onRefresh: () async => ref.invalidate(tutorSessionsProvider),
            child: ListView(
              padding: const EdgeInsets.fromLTRB(20, 8, 20, 28),
              children: [
                for (final block in SessionBlock.values)
                  if (groups.any((g) => g.block == block))
                    _Group(
                      block: block,
                      sessions: groups
                          .where((g) => g.block == block)
                          .map((g) => g.reservation)
                          .toList(),
                    ),
              ],
            ),
          );
        },
      ),
    );
  }
}

class _Group extends StatelessWidget {
  const _Group({required this.block, required this.sessions});

  final SessionBlock block;
  final List<Reservation> sessions;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(2, 18, 2, 10),
          child: Text(
            block.label,
            style: Theme.of(context).textTheme.titleMedium,
          ),
        ),
        for (final session in sessions) ...[
          _SessionCard(session: session, block: block),
          const SizedBox(height: 12),
        ],
      ],
    );
  }
}

class _SessionCard extends ConsumerStatefulWidget {
  const _SessionCard({required this.session, required this.block});

  final Reservation session;
  final SessionBlock block;

  @override
  ConsumerState<_SessionCard> createState() => _SessionCardState();
}

class _SessionCardState extends ConsumerState<_SessionCard> {
  bool _busy = false;

  Reservation get session => widget.session;

  Future<void> _complete() async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('¿Cerrar la sesión?'),
        content: const Text(
          'Confirma que la sesión ya terminó. Esto habilita el devengo en tu '
          'monedero y permite al estudiante calificarte.',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Todavía no'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Cerrar sesión'),
          ),
        ],
      ),
    );

    if (confirmed != true) return;

    setState(() => _busy = true);
    try {
      await ReservationsApi(ref.read(authenticatedApiClientProvider))
          .complete(session.id);
      ref.invalidate(tutorSessionsProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Sesión cerrada. Devengo registrado.')),
      );
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _retryMeet() async {
    setState(() => _busy = true);
    try {
      await ReservationsApi(ref.read(authenticatedApiClientProvider))
          .retryMeet(session.id);
      ref.invalidate(tutorSessionsProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enlace de la sesión actualizado.')),
      );
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final tone = statusTone(session.status);

    return SectionCard(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  session.studentName,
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
          Text(
            '${Fmt.longDate(session.startAt)} · '
            '${Fmt.timeRange(session.startAt, session.endAt)}',
            style: const TextStyle(fontSize: 13, fontFamily: AppFonts.numeric),
          ),
          if (session.subject?.isNotEmpty ?? false) ...[
            const SizedBox(height: 4),
            Text(
              session.subject!,
              style: Theme.of(context).textTheme.bodyMedium,
            ),
          ],
          const SizedBox(height: 12),
          Row(
            children: [
              Text(
                Fmt.crc(session.priceCrc),
                style: const TextStyle(
                  fontFamily: AppFonts.numeric,
                  fontWeight: FontWeight.w700,
                  fontSize: 15,
                ),
              ),
              const Spacer(),
              if (_busy)
                const SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              else if (widget.block == SessionBlock.toClose)
                FilledButton(
                  onPressed: _complete,
                  style: FilledButton.styleFrom(minimumSize: const Size(0, 40)),
                  child: const Text('Cerrar sesión'),
                )
              else
                Wrap(
                  spacing: 4,
                  children: [
                    if (session.canJoin)
                      TextButton.icon(
                        onPressed: () => launchUrl(
                          Uri.parse(session.meetLink!),
                          mode: LaunchMode.externalApplication,
                        ),
                        icon: const Icon(Icons.video_call_rounded, size: 18),
                        label: const Text('Entrar'),
                      ),
                    if (session.status == ReservationStatus.confirmed &&
                        session.meetLink?.isEmpty != false)
                      TextButton(
                        onPressed: _retryMeet,
                        child: const Text('Generar enlace'),
                      ),
                  ],
                ),
            ],
          ),
        ],
      ),
    );
  }
}
