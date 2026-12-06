import '../../../core/json/api_json.dart';

/// Reglas de reserva (`GET /api/booking-rules`). `null` = sin definir por el
/// Admin; se usa el default de [BookingRules.fallback].
class BookingRules {
  const BookingRules({
    this.cancellationNoticeHours,
    this.paymentWindowMinutes,
    this.slotDurationMinutes,
    this.bookingHorizonDays,
    this.platformCommissionPercent,
  });

  final int? cancellationNoticeHours;
  final int? paymentWindowMinutes;
  final int? slotDurationMinutes;
  final int? bookingHorizonDays;
  final int? platformCommissionPercent;

  /// Espejo de `BOOKING_RULES_DEFAULTS` del web y del backend.
  static const BookingRules fallback = BookingRules(
    cancellationNoticeHours: 12,
    paymentWindowMinutes: 60,
    slotDurationMinutes: 60,
    bookingHorizonDays: 14,
    platformCommissionPercent: 10,
  );

  /// Anticipación de cancelación con crédito (default 12 h).
  int get noticeHours =>
      cancellationNoticeHours ?? fallback.cancellationNoticeHours!;

  /// Ventana para subir el comprobante (default 60 min).
  int get paymentWindow =>
      paymentWindowMinutes ?? fallback.paymentWindowMinutes!;

  /// Horizonte de reserva (default 14 días).
  int get horizonDays => bookingHorizonDays ?? fallback.bookingHorizonDays!;

  /// ¿Cancelar ahora acredita el monedero?
  bool creditsWallet(DateTime startAtUtc, {DateTime? now}) {
    final reference = (now ?? DateTime.now().toUtc());
    return startAtUtc.difference(reference).inHours >= noticeHours;
  }

  factory BookingRules.fromJson(Map<String, dynamic> json) => BookingRules(
    cancellationNoticeHours: (json['cancellationNoticeHours'] as num?)?.toInt(),
    paymentWindowMinutes: (json['paymentWindowMinutes'] as num?)?.toInt(),
    slotDurationMinutes: (json['slotDurationMinutes'] as num?)?.toInt(),
    bookingHorizonDays: (json['bookingHorizonDays'] as num?)?.toInt(),
    platformCommissionPercent: (json['platformCommissionPercent'] as num?)
        ?.toInt(),
  );
}

/// Saldo del monedero (`WalletBalanceDto`).
class WalletBalance {
  const WalletBalance({required this.balanceCrc});

  final int balanceCrc;

  factory WalletBalance.fromJson(Map<String, dynamic> json) =>
      WalletBalance(balanceCrc: (json['balanceCrc'] as num?)?.toInt() ?? 0);
}

/// Giro recibido por el tutor (`TutorPayoutBatchDto`).
class TutorPayoutBatch {
  const TutorPayoutBatch({
    required this.id,
    required this.totalCrc,
    required this.sessionCount,
    required this.hasComprobante,
    required this.createdAt,
    this.confirmationNumber,
    this.amountCrc,
    this.phone,
    this.notes,
  });

  final String id;
  final int totalCrc;
  final int sessionCount;
  final bool hasComprobante;
  final DateTime createdAt;
  final String? confirmationNumber;
  final int? amountCrc;
  final String? phone;
  final String? notes;

  factory TutorPayoutBatch.fromJson(Map<String, dynamic> json) =>
      TutorPayoutBatch(
        id: '${json['id']}',
        totalCrc: (json['totalCrc'] as num?)?.toInt() ?? 0,
        sessionCount: (json['sessionCount'] as num?)?.toInt() ?? 0,
        hasComprobante: json['hasComprobante'] == true,
        createdAt: parseUtcRequired(json['createdAt']),
        confirmationNumber: json['confirmationNumber'] as String?,
        amountCrc: (json['amountCrc'] as num?)?.toInt(),
        phone: json['phone'] as String?,
        notes: json['notes'] as String?,
      );
}

/// Ganancias del tutor (`TutorEarningsDto`).
class TutorEarnings {
  const TutorEarnings({
    required this.pendingCrc,
    required this.settledCrc,
    required this.balanceCrc,
    required this.payouts,
  });

  final int pendingCrc;
  final int settledCrc;
  final int balanceCrc;
  final List<TutorPayoutBatch> payouts;

  factory TutorEarnings.fromJson(Map<String, dynamic> json) {
    final payouts = json['payouts'];
    return TutorEarnings(
      pendingCrc: (json['pendingCrc'] as num?)?.toInt() ?? 0,
      settledCrc: (json['settledCrc'] as num?)?.toInt() ?? 0,
      balanceCrc: (json['balanceCrc'] as num?)?.toInt() ?? 0,
      payouts: payouts is List
          ? payouts
                .map(
                  (e) => TutorPayoutBatch.fromJson(e as Map<String, dynamic>),
                )
                .toList(growable: false)
          : const [],
    );
  }
}
