import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/features/tutors/domain/slot_days.dart';
import 'package:tuthoras_app/features/tutors/domain/tutor.dart';

Slot _slot(
  String id,
  DateTime startUtc, {
  Duration length = const Duration(hours: 1),
}) {
  return Slot(
    id: id,
    tutorId: 'tutor-1',
    startAt: startUtc,
    endAt: startUtc.add(length),
  );
}

void main() {
  group('groupSlotsByDay', () {
    test('agrupa por día local de Costa Rica', () {
      final slots = [
        // 02:00 UTC del 7 → 20:00 del 6 en CR.
        _slot('a', DateTime.utc(2026, 12, 7, 2)),
        // 15:00 UTC del 7 → 09:00 del 7 en CR.
        _slot('b', DateTime.utc(2026, 12, 7, 15)),
      ];

      final days = groupSlotsByDay(slots);

      expect(days.length, 2);
      expect(days.first.key, '2026-12-06');
      expect(days[1].key, '2026-12-07');
    });

    test('ordena los slots dentro de un día por hora de inicio', () {
      final slots = [
        _slot('tarde', DateTime.utc(2026, 12, 7, 20)),
        _slot('manana', DateTime.utc(2026, 12, 7, 14)),
      ];

      final days = groupSlotsByDay(slots);

      expect(days.single.slots.first.id, 'manana');
      expect(days.single.slots.last.id, 'tarde');
    });

    test('ordena los días cronológicamente', () {
      final slots = [
        _slot('d3', DateTime.utc(2026, 12, 20, 15)),
        _slot('d1', DateTime.utc(2026, 12, 10, 15)),
      ];

      final days = groupSlotsByDay(slots);

      expect(days.first.key, '2026-12-10');
      expect(days.last.key, '2026-12-20');
    });

    test('lista vacía devuelve ningún día', () {
      expect(groupSlotsByDay(const []), isEmpty);
    });
  });

  group('dayPartLabel', () {
    test('clasifica en mañana, tarde y noche (hora CR)', () {
      // 14:00 UTC = 08:00 CR
      expect(dayPartLabel(DateTime.utc(2026, 12, 6, 14)), 'Mañana');
      // 20:00 UTC = 14:00 CR
      expect(dayPartLabel(DateTime.utc(2026, 12, 6, 20)), 'Tarde');
      // 02:00 UTC del 7 = 20:00 CR del 6
      expect(dayPartLabel(DateTime.utc(2026, 12, 7, 2)), 'Noche');
    });
  });

  group('Tutor', () {
    test('isNew cuando no hay reseñas', () {
      final tutor = Tutor.fromJson(const {
        'id': 't1',
        'name': 'Ana',
        'credentials': 'M.Sc.',
        'institution': 'UCR',
        'rating': 0,
        'reviews': 0,
        'subjects': ['Física'],
        'priceCrc': 12000,
        'bio': 'Bio',
        'featured': false,
      });

      expect(tutor.isNew, isTrue);
      expect(tutor.photoPath(), isNull);
    });

    test('parsea rating y próximo cupo', () {
      final tutor = Tutor.fromJson(const {
        'id': 't2',
        'name': 'Luis',
        'credentials': 'PhD',
        'institution': 'TEC',
        'rating': 4.7,
        'reviews': 12,
        'subjects': ['Cálculo'],
        'priceCrc': 15000,
        'bio': '',
        'featured': true,
        'nextSlotAt': '2026-12-07T15:00:00Z',
        'photoUrl': '/api/tutors/t2/photo',
      });

      expect(tutor.isNew, isFalse);
      expect(tutor.rating, 4.7);
      expect(tutor.nextSlotAt, isNotNull);
      expect(tutor.photoPath(), '/api/tutors/t2/photo');
    });
  });
}
