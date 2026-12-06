import '../../../core/json/api_json.dart';

/// Franja semanal de disponibilidad (`AvailabilityRuleDto`).
class AvailabilityRule {
  const AvailabilityRule({
    required this.weekday,
    required this.startMinutes,
    required this.endMinutes,
    this.isRecurring = true,
    this.anchorDate,
    this.weeklyEnabled = true,
  });

  /// 0 = domingo … 6 = sábado (igual que la API).
  final int weekday;
  final int startMinutes;
  final int endMinutes;
  final bool isRecurring;

  /// Solo si la franja no es recurrente (`yyyy-MM-dd`).
  final DateTime? anchorDate;
  final bool weeklyEnabled;

  AvailabilityRule copyWith({
    int? startMinutes,
    int? endMinutes,
    bool? isRecurring,
    bool? weeklyEnabled,
  }) {
    return AvailabilityRule(
      weekday: weekday,
      startMinutes: startMinutes ?? this.startMinutes,
      endMinutes: endMinutes ?? this.endMinutes,
      isRecurring: isRecurring ?? this.isRecurring,
      anchorDate: anchorDate,
      weeklyEnabled: weeklyEnabled ?? this.weeklyEnabled,
    );
  }

  factory AvailabilityRule.fromJson(Map<String, dynamic> json) =>
      AvailabilityRule(
        weekday: (json['weekday'] as num?)?.toInt() ?? 0,
        startMinutes: parseTimeOnlyMinutes(json['startLocal']) ?? 8 * 60,
        endMinutes: parseTimeOnlyMinutes(json['endLocal']) ?? 18 * 60,
        isRecurring: json['isRecurring'] != false,
        anchorDate: parseDateOnly(json['anchorDate']),
        weeklyEnabled: json['weeklyEnabled'] != false,
      );

  Map<String, dynamic> toJson() => {
    'weekday': weekday,
    'startLocal': formatTimeOnly(startMinutes),
    'endLocal': formatTimeOnly(endMinutes),
    'isRecurring': isRecurring,
    'anchorDate': anchorDate == null ? null : formatDateOnly(anchorDate!),
    'weeklyEnabled': weeklyEnabled,
  };
}

/// Día de excepción (`AvailabilityExceptionDto`).
class AvailabilityException {
  const AvailabilityException({required this.date, this.reason});

  final DateTime date;
  final String? reason;

  factory AvailabilityException.fromJson(Map<String, dynamic> json) =>
      AvailabilityException(
        date: parseDateOnly(json['date']) ?? DateTime.now(),
        reason: json['reason'] as String?,
      );

  Map<String, dynamic> toJson() => {
    'date': formatDateOnly(date),
    'reason': reason,
  };
}

/// Configuración completa de la agenda (`AvailabilitySettingsDto`).
class AvailabilitySettings {
  const AvailabilitySettings({
    required this.timeZoneId,
    required this.weeklyEnabled,
    required this.rules,
    required this.exceptions,
  });

  final String timeZoneId;
  final bool weeklyEnabled;
  final List<AvailabilityRule> rules;
  final List<AvailabilityException> exceptions;

  static const List<String> weekdays = [
    'Domingo',
    'Lunes',
    'Martes',
    'Miércoles',
    'Jueves',
    'Viernes',
    'Sábado',
  ];

  List<AvailabilityRule> rulesFor(int weekday) =>
      rules.where((r) => r.weekday == weekday).toList(growable: false);

  AvailabilitySettings copyWith({
    String? timeZoneId,
    bool? weeklyEnabled,
    List<AvailabilityRule>? rules,
    List<AvailabilityException>? exceptions,
  }) {
    return AvailabilitySettings(
      timeZoneId: timeZoneId ?? this.timeZoneId,
      weeklyEnabled: weeklyEnabled ?? this.weeklyEnabled,
      rules: rules ?? this.rules,
      exceptions: exceptions ?? this.exceptions,
    );
  }

  Map<String, dynamic> toJson() => {
    'timeZoneId': timeZoneId,
    'weeklyEnabled': weeklyEnabled,
    'rules': rules.map((r) => r.toJson()).toList(growable: false),
    'exceptions': exceptions.map((e) => e.toJson()).toList(growable: false),
  };

  factory AvailabilitySettings.fromJson(Map<String, dynamic> json) {
    final rules = json['rules'];
    final exceptions = json['exceptions'];
    return AvailabilitySettings(
      timeZoneId: '${json['timeZoneId']}',
      weeklyEnabled: json['weeklyEnabled'] != false,
      rules: rules is List
          ? rules
                .map(
                  (e) => AvailabilityRule.fromJson(e as Map<String, dynamic>),
                )
                .toList()
          : const [],
      exceptions: exceptions is List
          ? exceptions
                .map(
                  (e) =>
                      AvailabilityException.fromJson(e as Map<String, dynamic>),
                )
                .toList()
          : const [],
    );
  }
}
