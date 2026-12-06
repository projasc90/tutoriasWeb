import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../auth/presentation/auth_controller.dart';
import '../data/wallet_api.dart';
import '../domain/wallet.dart';

/// Monedero, reglas de reserva y liquidaciones del tutor.
final walletApiProvider = Provider<WalletApi>((ref) {
  return WalletApi(ref.watch(authenticatedApiClientProvider));
});

/// Saldo del monedero del usuario autenticado.
final walletBalanceProvider = FutureProvider<WalletBalance>((ref) {
  return ref.watch(walletApiProvider).balance();
});

/// Reglas de reserva vigentes (con fallback a los defaults del backend).
final bookingRulesProvider = FutureProvider<BookingRules>((ref) async {
  ref.keepAlive();
  return ref.watch(walletApiProvider).bookingRules();
});

/// Ganancias del tutor: devengado, girado, saldo e historial.
final tutorEarningsProvider = FutureProvider<TutorEarnings>((ref) {
  return ref.watch(walletApiProvider).earnings();
});
