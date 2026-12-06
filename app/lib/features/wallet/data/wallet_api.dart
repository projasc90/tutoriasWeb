import '../../../core/network/api_client.dart';
import '../domain/wallet.dart';

/// Monedero, reglas de reserva y liquidaciones.
class WalletApi {
  const WalletApi(this._client);

  final ApiClient _client;

  Future<WalletBalance> balance() => _client.get(
    '/api/wallet',
    decode: (json) => WalletBalance.fromJson(json as Map<String, dynamic>),
  );

  Future<BookingRules> bookingRules() => _client.get(
    '/api/booking-rules',
    decode: (json) {
      if (json is! Map<String, dynamic>) return BookingRules.fallback;
      return BookingRules.fromJson(json);
    },
  );

  Future<TutorEarnings> earnings() => _client.get(
    '/api/tutors/me/payouts',
    decode: (json) => TutorEarnings.fromJson(json as Map<String, dynamic>),
  );

  /// Comprobante del giro (binario, requiere Bearer).
  Future<List<int>> payoutComprobante(String payoutId) =>
      _client.getBytes('/api/tutors/me/payouts/$payoutId/comprobante');
}
