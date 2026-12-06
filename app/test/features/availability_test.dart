import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/features/availability/domain/availability.dart';

void main() {
  group('AvailabilityRule', () {
    test('serializa tiempos al formato TimeOnly de la API', () {
      const rule = AvailabilityRule(
        weekday: 1,
        startMinutes: 8 * 60,
        endMinutes: 12 * 60,
      );

      final json = rule.toJson();

      expect(json['startLocal'], '08:00:00');
      expect(json['endLocal'], '12:00:00');
      expect(json['weekday'], 1);
      expect(json['isRecurring'], isTrue);
    });

    test('round-trip desde JSON de la API', () {
      final rule = AvailabilityRule.fromJson(const {
        'weekday': 3,
        'startLocal': '14:00:00',
        'endLocal': '18:00:00',
        'isRecurring': true,
        'weeklyEnabled': true,
      });

      expect(rule.weekday, 3);
      expect(rule.startMinutes, 14 * 60);
      expect(rule.endMinutes, 18 * 60);
    });
  });

  group('AvailabilitySettings', () {
    test('rulesFor filtra por día', () {
      const settings = AvailabilitySettings(
        timeZoneId: 'America/Costa_Rica',
        weeklyEnabled: true,
        rules: [
          AvailabilityRule(weekday: 1, startMinutes: 480, endMinutes: 720),
          AvailabilityRule(weekday: 1, startMinutes: 780, endMinutes: 1080),
          AvailabilityRule(weekday: 3, startMinutes: 480, endMinutes: 720),
        ],
        exceptions: [],
      );

      expect(settings.rulesFor(1).length, 2);
      expect(settings.rulesFor(3).length, 1);
      expect(settings.rulesFor(0), isEmpty);
    });

    test('serializa el documento completo para el PUT', () {
      const settings = AvailabilitySettings(
        timeZoneId: 'UTC',
        weeklyEnabled: false,
        rules: [
          AvailabilityRule(weekday: 0, startMinutes: 540, endMinutes: 660),
        ],
        exceptions: [],
      );

      final json = settings.toJson();

      expect(json['timeZoneId'], 'UTC');
      expect(json['weeklyEnabled'], isFalse);
      expect((json['rules']! as List).length, 1);
      expect(json['exceptions'], isEmpty);
    });

    test('los nombres de los días empiezan en domingo (0)', () {
      expect(AvailabilitySettings.weekdays.first, 'Domingo');
      expect(AvailabilitySettings.weekdays.length, 7);
    });
  });
}
