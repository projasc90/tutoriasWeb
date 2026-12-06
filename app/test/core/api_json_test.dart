import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/core/json/api_json.dart';

void main() {
  group('parseUtc', () {
    test('convierte ISO-8601 con Z a UTC', () {
      final value = parseUtc('2026-12-06T14:30:00Z');
      expect(value, isNotNull);
      expect(value!.isUtc, isTrue);
      expect(value.hour, 14);
    });

    test('devuelve null con valores inválidos', () {
      expect(parseUtc(null), isNull);
      expect(parseUtc(''), isNull);
      expect(parseUtc('no-es-fecha'), isNull);
      expect(parseUtc(42), isNull);
    });
  });

  group('parseTimeOnlyMinutes', () {
    test('parsea HH:mm:ss y HH:mm', () {
      expect(parseTimeOnlyMinutes('08:00:00'), 480);
      expect(parseTimeOnlyMinutes('18:30'), 1110);
    });

    test('rechaza horas imposibles', () {
      expect(parseTimeOnlyMinutes('25:00:00'), isNull);
      expect(parseTimeOnlyMinutes('08:70:00'), isNull);
      expect(parseTimeOnlyMinutes('sin-hora'), isNull);
    });

    test('formatTimeOnly y minutesToLabel son inversas', () {
      expect(formatTimeOnly(480), '08:00:00');
      expect(minutesToLabel(480), '08:00');
      expect(parseTimeOnlyMinutes(formatTimeOnly(1110)), 1110);
    });
  });

  group('parseDateOnly', () {
    test('parsea yyyy-MM-dd', () {
      final date = parseDateOnly('2026-12-25');
      expect(date, isNotNull);
      expect(date!.year, 2026);
      expect(date.month, 12);
      expect(date.day, 25);
    });

    test('formatDateOnly devuelve el formato de la API', () {
      expect(formatDateOnly(DateTime(2026, 1, 5)), '2026-01-05');
    });

    test('devuelve null con formato inválido', () {
      expect(parseDateOnly('2026/12/25'), isNull);
      expect(parseDateOnly(null), isNull);
    });
  });

  group('normalizeSubject', () {
    test('ignora mayúsculas, acentos y espacios extra', () {
      expect(
        normalizeSubject('  Cálculo   Diferencial '),
        'calculo diferencial',
      );
      expect(normalizeSubject('MATEMATICAS'), normalizeSubject('matemáticas'));
    });

    test('elimina puntuación final', () {
      expect(normalizeSubject('Física I.'), 'fisica i');
    });

    test('no altera materias ya normalizadas', () {
      expect(normalizeSubject('python'), 'python');
    });
  });
}
