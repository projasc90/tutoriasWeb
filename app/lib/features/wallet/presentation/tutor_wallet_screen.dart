import 'dart:io';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:path_provider/path_provider.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../domain/wallet.dart';
import 'wallet_providers.dart';

/// Ganancias del tutor: devengado, girado, saldo e historial de liquidaciones.
class TutorWalletScreen extends ConsumerWidget {
  const TutorWalletScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final earnings = ref.watch(tutorEarningsProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Ganancias')),
      body: earnings.when(
        loading: () => const LoadingView(),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tus ganancias.',
          onRetry: () => ref.invalidate(tutorEarningsProvider),
        ),
        data: (data) => RefreshIndicator(
          onRefresh: () async => ref.invalidate(tutorEarningsProvider),
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 12, 20, 28),
            children: [
              Row(
                children: [
                  Expanded(
                    child: _SaldoCard(
                      label: 'DEVENGADO',
                      amount: data.pendingCrc,
                      accent: AppColors.tertiaryContainer,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: _SaldoCard(
                      label: 'GIRADO',
                      amount: data.settledCrc,
                      accent: AppColors.success,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              SectionCard(
                accentColor: AppColors.primary,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      'SALDO EN MONEDERO',
                      style: TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.w600,
                        letterSpacing: 0.8,
                        color: AppColors.onSurfaceVariant,
                      ),
                    ),
                    const SizedBox(height: 6),
                    Text(
                      Fmt.crc(data.balanceCrc),
                      style: const TextStyle(
                        fontFamily: AppFonts.numeric,
                        fontSize: 28,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 24),
              Text(
                'Historial de liquidaciones',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 10),
              if (data.payouts.isEmpty)
                SectionCard(
                  child: Text(
                    'Aún no tienes giros registrados. El equipo administrativo '
                    'los procesa por SINPE Móvil.',
                    style: Theme.of(context).textTheme.bodyMedium
                        ?.copyWith(height: 1.5),
                  ),
                )
              else
                for (final payout in data.payouts) ...[
                  _PayoutTile(payout: payout),
                  const SizedBox(height: 10),
                ],
            ],
          ),
        ),
      ),
    );
  }
}

class _SaldoCard extends StatelessWidget {
  const _SaldoCard({
    required this.label,
    required this.amount,
    required this.accent,
  });

  final String label;
  final int amount;
  final Color accent;

  @override
  Widget build(BuildContext context) {
    return SectionCard(
      accentColor: accent,
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            label,
            style: const TextStyle(
              fontSize: 10,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.8,
              color: AppColors.onSurfaceVariant,
            ),
          ),
          const SizedBox(height: 6),
          FittedBox(
            child: Text(
              Fmt.crc(amount),
              style: const TextStyle(
                fontFamily: AppFonts.numeric,
                fontSize: 20,
                fontWeight: FontWeight.w700,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _PayoutTile extends ConsumerStatefulWidget {
  const _PayoutTile({required this.payout});

  final TutorPayoutBatch payout;

  @override
  ConsumerState<_PayoutTile> createState() => _PayoutTileState();
}

class _PayoutTileState extends ConsumerState<_PayoutTile> {
  bool _opening = false;

  Future<void> _openComprobante() async {
    setState(() => _opening = true);
    try {
      final bytes = await ref
          .read(walletApiProvider)
          .payoutComprobante(widget.payout.id);

      final dir = await getTemporaryDirectory();
      final file = File('${dir.path}/giro-${widget.payout.id}.pdf');
      await file.writeAsBytes(bytes, flush: true);

      await launchUrl(
        Uri.file(file.path),
        mode: LaunchMode.externalApplication,
      );
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _opening = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final payout = widget.payout;

    return SectionCard(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  Fmt.crc(payout.totalCrc),
                  style: const TextStyle(
                    fontFamily: AppFonts.numeric,
                    fontSize: 18,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ),
              Text(
                Fmt.shortDate(payout.createdAt),
                style: Theme.of(context).textTheme.labelSmall,
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            '${payout.sessionCount} sesiones'
            '${payout.confirmationNumber == null ? '' : ' · Ref. ${payout.confirmationNumber}'}',
            style: Theme.of(context).textTheme.bodyMedium,
          ),
          if (payout.hasComprobante) ...[
            const SizedBox(height: 8),
            Align(
              alignment: Alignment.centerLeft,
              child: TextButton.icon(
                onPressed: _opening ? null : _openComprobante,
                icon: _opening
                    ? const SizedBox(
                        width: 14,
                        height: 14,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : const Icon(Icons.receipt_long_rounded, size: 16),
                label: const Text('Ver comprobante'),
              ),
            ),
          ],
        ],
      ),
    );
  }
}
