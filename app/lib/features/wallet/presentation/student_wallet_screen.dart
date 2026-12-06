import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import 'wallet_providers.dart';

/// Monedero del estudiante: saldo y cómo se acredita.
class StudentWalletScreen extends ConsumerWidget {
  const StudentWalletScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final balance = ref.watch(walletBalanceProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Monedero')),
      body: balance.when(
        loading: () => const LoadingView(),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tu saldo.',
          onRetry: () => ref.invalidate(walletBalanceProvider),
        ),
        data: (wallet) => ListView(
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 28),
          children: [
            SectionCard(
              accentColor: AppColors.success,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text(
                    'SALDO DISPONIBLE',
                    style: TextStyle(
                      fontSize: 11,
                      fontWeight: FontWeight.w600,
                      letterSpacing: 0.8,
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
                  const SizedBox(height: 8),
                  Text(
                    Fmt.crc(wallet.balanceCrc),
                    style: const TextStyle(
                      fontFamily: AppFonts.numeric,
                      fontSize: 34,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(height: 6),
                  const Text(
                    'Se aplica automáticamente al pagar una reserva.',
                    style: TextStyle(
                      fontSize: 12,
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 20),
            Text(
              '¿Cómo funciona?',
              style: Theme.of(context).textTheme.titleMedium,
            ),
            const SizedBox(height: 10),
            const _Bullet(
              icon: Icons.replay_rounded,
              text:
                  'Si cancelas con suficiente anticipación, el monto de la sesión '
                  'se acredita aquí como saldo a favor.',
            ),
            const _Bullet(
              icon: Icons.shopping_cart_checkout_rounded,
              text:
                  'Al reservar, puedes pagar total o parcialmente con el saldo '
                  'disponible.',
            ),
            const _Bullet(
              icon: Icons.block_rounded,
              text:
                  'El monedero no se recarga con dinero: solo recibe créditos por '
                  'cancelaciones con derecho a reembolso.',
            ),
          ],
        ),
      ),
    );
  }
}

class _Bullet extends StatelessWidget {
  const _Bullet({required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 14),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            padding: const EdgeInsets.all(8),
            decoration: const BoxDecoration(
              color: AppColors.surfaceContainerLow,
              shape: BoxShape.circle,
            ),
            child: Icon(icon, size: 16, color: AppColors.primary),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Text(
              text,
              style: Theme.of(context).textTheme.bodyMedium
                  ?.copyWith(height: 1.55),
            ),
          ),
        ],
      ),
    );
  }
}
