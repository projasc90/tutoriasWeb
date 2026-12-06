/// Utilidades de fecha/hora que la API expone como UTC y el dominio compara.
library;

/// Convierte ISO-8601 de la API (UTC) a `DateTime` UTC.
DateTime? parseUtc(Object? value) {
  if (value is! String || value.isEmpty) return null;
  return DateTime.tryParse(value)?.toUtc();
}

/// Convierte ISO-8601 obligatorio; lanza si viene malformado.
DateTime parseUtcRequired(Object? value) {
  final parsed = parseUtc(value);
  if (parsed == null) {
    throw FormatException('Fecha inválida: $value');
  }
  return parsed;
}

/// `DateOnly` de la API (`2026-12-25`) a `DateTime` a medianoche local.
DateTime? parseDateOnly(Object? value) {
  if (value is! String || value.isEmpty) return null;
  final parts = value.split('-');
  if (parts.length != 3) return null;
  final year = int.tryParse(parts[0]);
  final month = int.tryParse(parts[1]);
  final day = int.tryParse(parts[2]);
  if (year == null || month == null || day == null) return null;
  return DateTime(year, month, day);
}

/// `DateOnly` a texto ISO (`yyyy-MM-dd`) para enviar a la API.
String formatDateOnly(DateTime date) {
  final month = date.month.toString().padLeft(2, '0');
  final day = date.day.toString().padLeft(2, '0');
  return '${date.year}-$month-$day';
}

/// `TimeOnly` de la API (`08:00:00` o `08:00`) a minutos desde medianoche.
int? parseTimeOnlyMinutes(Object? value) {
  if (value is! String || value.isEmpty) return null;
  final parts = value.split(':');
  if (parts.length < 2) return null;
  final hour = int.tryParse(parts[0]);
  final minute = int.tryParse(parts[1]);
  if (hour == null || minute == null) return null;
  if (hour < 0 || hour > 23 || minute < 0 || minute > 59) return null;
  return hour * 60 + minute;
}

/// Minutos desde medianoche a `TimeOnly` (`HH:mm:ss`) para la API.
String formatTimeOnly(int minutes) {
  final hour = (minutes ~/ 60).toString().padLeft(2, '0');
  final minute = (minutes % 60).toString().padLeft(2, '0');
  return '$hour:$minute:00';
}

/// Minutos desde medianoche a etiqueta corta `HH:mm`.
String minutesToLabel(int minutes) {
  final hour = (minutes ~/ 60).toString().padLeft(2, '0');
  final minute = (minutes % 60).toString().padLeft(2, '0');
  return '$hour:$minute';
}

/// Normaliza una materia para comparar con `tutor.subjects` (igual que el
/// backend: recorta y compara sin distinguir mayúsculas ni acentos).
String normalizeSubject(String value) {
  const accented = 'áàäâãéèëêíìïîóòöôõúùüûñç';
  const plain = 'aaaaaeeeeiiiiooooouuuunc';

  final lowered = value.trim().toLowerCase();
  final buffer = StringBuffer();

  for (final rune in lowered.runes) {
    final char = String.fromCharCode(rune);
    final index = accented.indexOf(char);
    buffer.write(index >= 0 ? plain[index] : char);
  }

  return buffer
      .toString()
      .replaceAll(RegExp(r'\s+'), ' ')
      .replaceAll(RegExp(r'[.,;:!¡¿?"“”]'), '');
}
