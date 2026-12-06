import '../../../core/json/api_json.dart';

/// Estado de una reserva (`ReservationStatus` de la API, serializado como string).
enum ReservationStatus {
  pendingPayment('PendingPayment', 'Esperando pago'),
  confirmed('Confirmed', 'Confirmada'),
  rejected('Rejected', 'Rechazada'),
  expired('Expired', 'Expirada'),
  cancelled('Cancelled', 'Cancelada'),
  completed('Completed', 'Completada');

  const ReservationStatus(this.apiValue, this.label);

  /// Valor exacto del JSON del backend.
  final String apiValue;
  final String label;

  static ReservationStatus fromApi(Object? value) {
    final raw = '$value';
    return ReservationStatus.values.firstWhere(
      (s) => s.apiValue == raw,
      orElse: () => ReservationStatus.cancelled,
    );
  }

  /// Estados en los que ya no hay acciones posibles.
  bool get isTerminal =>
      this == rejected || this == expired || this == cancelled;
}

/// Información de pago SINPE devuelta al crear la reserva.
class PaymentInfo {
  const PaymentInfo({
    required this.receptorPhone,
    required this.amountCrc,
    required this.currency,
    required this.expiresAt,
  });

  final String receptorPhone;
  final int amountCrc;
  final String currency;
  final DateTime expiresAt;

  factory PaymentInfo.fromJson(Map<String, dynamic> json) => PaymentInfo(
    receptorPhone: '${json['receptorPhone']}',
    amountCrc: (json['amountCrc'] as num?)?.toInt() ?? 0,
    currency: '${json['currency']}',
    expiresAt: parseUtcRequired(json['expiresAt']),
  );
}

/// Grupo de reservas creado con `POST /api/reservations/block`.
class BookingGroup {
  const BookingGroup({
    required this.groupId,
    required this.reservationIds,
    required this.startAt,
    required this.endAt,
    required this.sessionCount,
    required this.totalCrc,
  });

  final String groupId;
  final List<String> reservationIds;
  final DateTime startAt;
  final DateTime endAt;
  final int sessionCount;
  final int totalCrc;

  factory BookingGroup.fromJson(Map<String, dynamic> json) {
    final ids = json['reservationIds'];
    return BookingGroup(
      groupId: '${json['groupId']}',
      reservationIds: ids is List ? ids.map((e) => '$e').toList() : const [],
      startAt: parseUtcRequired(json['startAt']),
      endAt: parseUtcRequired(json['endAt']),
      sessionCount: (json['sessionCount'] as num?)?.toInt() ?? 1,
      totalCrc: (json['totalCrc'] as num?)?.toInt() ?? 0,
    );
  }
}

/// Reserva (`ReservationDto`).
class Reservation {
  const Reservation({
    required this.id,
    required this.slotId,
    required this.tutorId,
    required this.tutorName,
    required this.studentName,
    required this.startAt,
    required this.endAt,
    required this.status,
    required this.priceCrc,
    required this.createdAt,
    this.expiresAt,
    this.confirmationNumber,
    this.decisionReason,
    this.meetLink,
    this.paymentInfo,
    this.bookingGroupId,
    this.subject,
    this.group,
  });

  final String id;
  final String slotId;
  final String tutorId;
  final String tutorName;
  final String studentName;
  final DateTime startAt;
  final DateTime endAt;
  final ReservationStatus status;
  final int priceCrc;
  final DateTime createdAt;
  final DateTime? expiresAt;
  final String? confirmationNumber;
  final String? decisionReason;
  final String? meetLink;
  final PaymentInfo? paymentInfo;
  final String? bookingGroupId;
  final String? subject;
  final BookingGroup? group;

  /// Ya terminó (necesario para calificar sin `Completed`).
  bool get ended => endAt.isBefore(DateTime.now().toUtc());

  /// Se puede calificar: `Completed`, o `Confirmed` una hora después del fin.
  bool get canReview =>
      status == ReservationStatus.completed ||
      (status == ReservationStatus.confirmed &&
          DateTime.now().toUtc().isAfter(endAt.add(const Duration(hours: 1))));

  /// Enlace de Meet utilizable (solo en confirmadas/completadas).
  bool get canJoin =>
      meetLink != null &&
      meetLink!.isNotEmpty &&
      (status == ReservationStatus.confirmed ||
          status == ReservationStatus.completed);

  factory Reservation.fromJson(Map<String, dynamic> json) {
    final payment = json['paymentInfo'];
    final group = json['group'];
    return Reservation(
      id: '${json['id']}',
      slotId: '${json['slotId']}',
      tutorId: '${json['tutorId']}',
      tutorName: '${json['tutorName']}',
      studentName: '${json['studentName']}',
      startAt: parseUtcRequired(json['startAt']),
      endAt: parseUtcRequired(json['endAt']),
      status: ReservationStatus.fromApi(json['status']),
      priceCrc: (json['priceCrc'] as num?)?.toInt() ?? 0,
      createdAt: parseUtcRequired(json['createdAt']),
      expiresAt: parseUtc(json['expiresAt']),
      confirmationNumber: json['confirmationNumber'] as String?,
      decisionReason: json['decisionReason'] as String?,
      meetLink: json['meetLink'] as String?,
      paymentInfo: payment is Map<String, dynamic>
          ? PaymentInfo.fromJson(payment)
          : null,
      bookingGroupId: json['bookingGroupId'] as String?,
      subject: json['subject'] as String?,
      group: group is Map<String, dynamic>
          ? BookingGroup.fromJson(group)
          : null,
    );
  }
}

/// Cuerpo de `POST /api/reservations/block`.
class CreateBlockPayload {
  const CreateBlockPayload({
    required this.slotIds,
    required this.idempotencyKey,
    this.subject,
    this.useWalletBalance = false,
  });

  final List<String> slotIds;

  /// **Longitud fija** `block-<uuid4>`: la columna es `varchar(100)`.
  final String idempotencyKey;
  final String? subject;
  final bool useWalletBalance;

  Map<String, dynamic> toJson() => {
    'slotIds': slotIds,
    'idempotencyKey': idempotencyKey,
    'useWalletBalance': useWalletBalance,
    if (subject != null && subject!.isNotEmpty) 'subject': subject,
  };
}

/// Cuerpo de `POST /api/reservations/{id}/comprobante`.
class SubmitComprobantePayload {
  const SubmitComprobantePayload({
    required this.confirmationNumber,
    required this.amountCrc,
    this.phone,
    this.comprobante,
  });

  final String confirmationNumber;
  final int amountCrc;
  final String? phone;

  /// Metadatos del archivo ya subido por `/comprobante/file`.
  final ComprobanteAttachment? comprobante;

  Map<String, dynamic> toJson() => {
    'confirmationNumber': confirmationNumber,
    'amountCrc': amountCrc,
    if (phone != null && phone!.isNotEmpty) 'phone': phone,
    if (comprobante != null) 'comprobante': comprobante!.toJson(),
  };
}

/// Referencia del archivo subido (`ComprobanteAttachmentRequest`).
class ComprobanteAttachment {
  const ComprobanteAttachment({
    required this.storagePath,
    required this.fileName,
    required this.contentType,
    required this.sizeBytes,
  });

  final String storagePath;
  final String fileName;
  final String contentType;
  final int sizeBytes;

  factory ComprobanteAttachment.fromJson(Map<String, dynamic> json) =>
      ComprobanteAttachment(
        storagePath: '${json['storagePath']}',
        fileName: '${json['fileName']}',
        contentType: '${json['contentType']}',
        sizeBytes: (json['sizeBytes'] as num?)?.toInt() ?? 0,
      );

  Map<String, dynamic> toJson() => {
    'storagePath': storagePath,
    'fileName': fileName,
    'contentType': contentType,
    'sizeBytes': sizeBytes,
  };
}
