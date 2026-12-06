import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/features/reservations/domain/reservation.dart';
import 'package:tuthoras_app/features/reservations/domain/session_groups.dart';

Reservation _reservation({
  required String id,
  required ReservationStatus status,
  DateTime? startAt,
  DateTime? endAt,
  DateTime? expiresAt,
}) {
  final start = startAt ?? DateTime.utc(2026, 12, 10, 15);
  final end = endAt ?? start.add(const Duration(hours: 1));
  return Reservation(
    id: id,
    slotId: 'slot-$id',
    tutorId: 'tutor-1',
    tutorName: 'Tutora Uno',
    studentName: 'Estudiante',
    startAt: start,
    endAt: end,
    status: status,
    priceCrc: 12000,
    createdAt: start.subtract(const Duration(days: 1)),
    expiresAt: expiresAt,
  );
}

void main() {
  final now = DateTime.utc(2026, 12, 6, 12);

  group('groupSessions', () {
    test('pendingPayment con ventana vencida cae en closed', () {
      final sessions = [
        _reservation(
          id: 'vencida',
          status: ReservationStatus.pendingPayment,
          startAt: DateTime.utc(2026, 12, 7, 15),
          expiresAt: now.subtract(const Duration(minutes: 5)),
        ),
      ];

      final groups = groupSessions(sessions, isTutor: false, now: now);

      expect(groups.single.block, SessionBlock.closed);
    });

    test('pendingPayment vigente va primero y ordena por expiración', () {
      final sessions = [
        _reservation(
          id: 'a',
          status: ReservationStatus.pendingPayment,
          startAt: DateTime.utc(2026, 12, 8, 15),
          expiresAt: now.add(const Duration(minutes: 50)),
        ),
        _reservation(
          id: 'b',
          status: ReservationStatus.pendingPayment,
          startAt: DateTime.utc(2026, 12, 9, 15),
          expiresAt: now.add(const Duration(minutes: 20)),
        ),
        _reservation(
          id: 'c',
          status: ReservationStatus.confirmed,
          startAt: DateTime.utc(2026, 12, 11, 15),
        ),
      ];

      final groups = groupSessions(sessions, isTutor: false, now: now);

      expect(groups.first.reservation.id, 'b');
      expect(groups[1].reservation.id, 'a');
      expect(groups[2].reservation.id, 'c');
      expect(groups[2].block, SessionBlock.upcoming);
    });

    test('toClose solo existe para el tutor', () {
      final ended = _reservation(
        id: 'terminada',
        status: ReservationStatus.confirmed,
        startAt: now.subtract(const Duration(hours: 2)),
        endAt: now.subtract(const Duration(hours: 1)),
      );

      final asStudent = groupSessions([ended], isTutor: false, now: now);
      final asTutor = groupSessions([ended], isTutor: true, now: now);

      expect(asStudent.single.block, SessionBlock.past);
      expect(asTutor.single.block, SessionBlock.toClose);
    });

    test('upcoming ascendente y past descendente', () {
      final sessions = [
        _reservation(
          id: 'lejana',
          status: ReservationStatus.confirmed,
          startAt: now.add(const Duration(days: 5)),
        ),
        _reservation(
          id: 'cercana',
          status: ReservationStatus.confirmed,
          startAt: now.add(const Duration(days: 1)),
        ),
        _reservation(
          id: 'vieja',
          status: ReservationStatus.completed,
          startAt: now.subtract(const Duration(days: 5)),
          endAt: now
              .subtract(const Duration(days: 5))
              .add(const Duration(hours: 1)),
        ),
        _reservation(
          id: 'reciente',
          status: ReservationStatus.completed,
          startAt: now.subtract(const Duration(days: 1)),
          endAt: now
              .subtract(const Duration(days: 1))
              .add(const Duration(hours: 1)),
        ),
      ];

      final groups = groupSessions(sessions, isTutor: false, now: now);

      expect(groups[0].reservation.id, 'cercana');
      expect(groups[1].reservation.id, 'lejana');
      expect(groups[2].reservation.id, 'reciente');
      expect(groups[3].reservation.id, 'vieja');
    });

    test('adjunta el id de reseña cuando existe', () {
      final sessions = [
        _reservation(
          id: 'r1',
          status: ReservationStatus.completed,
          startAt: now.subtract(const Duration(days: 1)),
          endAt: now.subtract(const Duration(hours: 23)),
        ),
      ];

      final groups = groupSessions(
        sessions,
        isTutor: false,
        now: now,
        reviewIdByReservation: const {'r1': 'review-1'},
      );

      expect(groups.single.hasReview, isTrue);
      expect(groups.single.reviewId, 'review-1');
    });
  });
}
