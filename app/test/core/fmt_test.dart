import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tuthoras_app/core/formatters/fmt.dart';

void main() {
  setUpAll(() async {
    await initializeDateFormatting('es_CR');
  });

  group('Fmt (Costa Rica)', () {
    test('formatea colones sin decimales ni espacio fino', () {
      final formatted = Fmt.crc(12500);
      expect(formatted.contains('12'), isTrue);
      expect(formatted.contains('500'), isTrue);
      expect(formatted.contains(','), isFalse);
    });

    test('convierte UTC a hora de Costa Rica (UTC-6)', () {
      // 20:30 UTC = 14:30 en Costa Rica.
      expect(Fmt.time(DateTime.utc(2026, 12, 6, 20, 30)), '14:30');
    });

    test('dayKey usa el día local de Costa Rica', () {
      // 02:00 UTC del día 7 = 20:00 del día 6 en CR.
      expect(Fmt.dayKey(DateTime.utc(2026, 12, 7, 2, 0)), '2026-12-06');
    });

    test('minutesLeft describe la ventana de pago', () {
      final now = DateTime.utc(2026, 12, 6, 12, 0);
      expect(
        Fmt.minutesLeft(now.add(const Duration(minutes: 45)), now: now),
        '45m',
      );
      expect(
        Fmt.minutesLeft(now.add(const Duration(minutes: 90)), now: now),
        '1h 30m',
      );
      expect(
        Fmt.minutesLeft(now.subtract(const Duration(minutes: 1)), now: now),
        'Vencido',
      );
    });
  });
}
