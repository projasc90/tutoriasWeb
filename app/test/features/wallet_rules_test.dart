import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/features/wallet/domain/wallet.dart';

void main() {
  group('BookingRules', () {
    test('usa los defaults cuando el backend no define nada', () {
      const rules = BookingRules();
      expect(rules.noticeHours, 12);
      expect(rules.paymentWindow, 60);
      expect(rules.horizonDays, 14);
    });

    test('respeta los valores definidos', () {
      const rules = BookingRules(
        cancellationNoticeHours: 24,
        paymentWindowMinutes: 90,
        bookingHorizonDays: 30,
      );
      expect(rules.noticeHours, 24);
      expect(rules.paymentWindow, 90);
      expect(rules.horizonDays, 30);
    });

    test('creditsWallet compara con la anticipación configurada', () {
      final now = DateTime.utc(2026, 12, 6, 12);
      const rules = BookingRules(cancellationNoticeHours: 12);

      expect(
        rules.creditsWallet(now.add(const Duration(hours: 13)), now: now),
        isTrue,
      );
      expect(
        rules.creditsWallet(now.add(const Duration(hours: 11)), now: now),
        isFalse,
      );
    });

    test('fromJson tolera valores null', () {
      final rules = BookingRules.fromJson(const {
        'cancellationNoticeHours': null,
        'paymentWindowMinutes': 30,
      });

      expect(rules.cancellationNoticeHours, isNull);
      expect(rules.noticeHours, 12);
      expect(rules.paymentWindow, 30);
    });
  });
}
