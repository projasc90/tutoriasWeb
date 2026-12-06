import '../../reservations/domain/reservation.dart';

/// Bloque de la lista de sesiones, en el orden de `web/lib/session-order.ts`.
enum SessionBlock {
  pendingPayment('Por pagar'),
  toClose('Por cerrar'),
  upcoming('Próximas sesiones'),
  past('Sesiones anteriores'),
  closed('Canceladas y expiradas');

  const SessionBlock(this.label);

  final String label;
}

/// Una entrada de la lista: reserva + si tiene reseña/acciones disponibles.
class SessionEntry {
  const SessionEntry({
    required this.reservation,
    required this.block,
    this.reviewId,
  });

  final Reservation reservation;
  final SessionBlock block;
  final String? reviewId;

  bool get hasReview => reviewId != null;
}

/// Agrupa y ordena sesiones en bloques estables.
///
/// Reglas portadas del web:
/// - `PendingPayment` con ventana vencida cae en `closed` (expiración perezosa).
/// - `toClose` solo existe para el tutor.
/// - `upcoming` ascendente por inicio; `past` descendente por fin.
List<SessionEntry> groupSessions(
  List<Reservation> reservations, {
  required bool isTutor,
  Map<String, String> reviewIdByReservation = const {},
  DateTime? now,
}) {
  final reference = (now ?? DateTime.now().toUtc());

  bool windowExpired(Reservation r) {
    final expiresAt = r.expiresAt;
    return expiresAt != null && expiresAt.isBefore(reference);
  }

  final pending = <Reservation>[];
  final toClose = <Reservation>[];
  final upcoming = <Reservation>[];
  final past = <Reservation>[];
  final closed = <Reservation>[];

  for (final reservation in reservations) {
    switch (reservation.status) {
      case ReservationStatus.pendingPayment:
        if (windowExpired(reservation)) {
          closed.add(reservation);
        } else {
          pending.add(reservation);
        }
      case ReservationStatus.confirmed:
        final ended = !reservation.endAt.isAfter(reference);
        if (ended && isTutor) {
          toClose.add(reservation);
        } else if (ended) {
          past.add(reservation);
        } else {
          upcoming.add(reservation);
        }
      case ReservationStatus.completed:
        past.add(reservation);
      case ReservationStatus.rejected:
      case ReservationStatus.expired:
      case ReservationStatus.cancelled:
        closed.add(reservation);
    }
  }

  pending.sort(
    (a, b) => (a.expiresAt ?? a.startAt).compareTo(b.expiresAt ?? b.startAt),
  );
  toClose.sort((a, b) => b.endAt.compareTo(a.endAt));
  upcoming.sort((a, b) => a.startAt.compareTo(b.startAt));
  past.sort((a, b) => b.endAt.compareTo(a.endAt));
  closed.sort((a, b) => b.endAt.compareTo(a.endAt));

  SessionEntry entry(Reservation r, SessionBlock block) => SessionEntry(
    reservation: r,
    block: block,
    reviewId: reviewIdByReservation[r.id],
  );

  return [
    for (final r in pending) entry(r, SessionBlock.pendingPayment),
    for (final r in toClose) entry(r, SessionBlock.toClose),
    for (final r in upcoming) entry(r, SessionBlock.upcoming),
    for (final r in past) entry(r, SessionBlock.past),
    for (final r in closed) entry(r, SessionBlock.closed),
  ];
}
