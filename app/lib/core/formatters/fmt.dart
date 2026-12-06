import 'package:intl/intl.dart';

import '../config/app_config.dart';

/// Formateo de montos y fechas con las convenciones de Costa Rica.
abstract final class Fmt {
  static final NumberFormat _crc = NumberFormat.currency(
    locale: 'es_CR',
    symbol: '₡',
    decimalDigits: 0,
  );

  static final DateFormat _dayMonth = DateFormat('d MMM', 'es_CR');
  static final DateFormat _fullDate = DateFormat("EEEE d 'de' MMMM", 'es_CR');
  static final DateFormat _time = DateFormat('HH:mm', 'es_CR');
  static final DateFormat _dayMonthTime = DateFormat('d MMM · HH:mm', 'es_CR');

  /// Monto en colones sin decimales: `₡12 500`.
  static String crc(int amount) => _crc.format(amount);

  /// Fecha corta en hora de Costa Rica: `6 dic`.
  static String shortDate(DateTime utc) => _dayMonth.format(_toCr(utc));

  /// Fecha larga: `sábado 6 de diciembre`.
  static String longDate(DateTime utc) => _fullDate.format(_toCr(utc));

  /// Hora en formato 24 h: `14:30`.
  static String time(DateTime utc) => _time.format(_toCr(utc));

  /// Fecha y hora compactas: `6 dic · 14:30`.
  static String dayMonthTime(DateTime utc) => _dayMonthTime.format(_toCr(utc));

  /// Rango horario de una sesión: `14:30 – 15:30`.
  static String timeRange(DateTime startUtc, DateTime endUtc) =>
      '${time(startUtc)} – ${time(endUtc)}';

  /// Clave de día local (`2026-12-06`) para agrupar slots por día.
  static String dayKey(DateTime utc) {
    final local = _toCr(utc);
    return '${local.year.toString().padLeft(4, '0')}-'
        '${local.month.toString().padLeft(2, '0')}-'
        '${local.day.toString().padLeft(2, '0')}';
  }

  /// Inicio del día local (medianoche de Costa Rica) en UTC.
  static DateTime startOfLocalDay(DateTime utc) {
    final local = _toCr(utc);
    return DateTime(local.year, local.month, local.day);
  }

  /// Convierte una fecha UTC a hora de Costa Rica.
  static DateTime _toCr(DateTime utc) => utc.toUtc().add(_crOffset);

  /// Costa Rica no aplica horario de verano: UTC−6 todo el año.
  static const Duration _crOffset = Duration(hours: -6);

  /// Etiqueta de días restantes para la ventana de pago.
  static String minutesLeft(DateTime expiresAtUtc, {DateTime? now}) {
    final reference = (now ?? DateTime.now().toUtc());
    final remaining = expiresAtUtc.difference(reference);
    if (remaining.isNegative) return 'Vencido';
    final minutes = remaining.inMinutes;
    if (minutes >= 60) {
      final hours = minutes ~/ 60;
      final rest = minutes % 60;
      return rest == 0 ? '${hours}h' : '${hours}h ${rest}m';
    }
    return '${minutes}m';
  }

  /// Nombre del locale expuesto para `MaterialApp`.
  static String get locale => AppConfig.locale;
}
