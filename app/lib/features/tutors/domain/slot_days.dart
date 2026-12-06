import 'tutor.dart';

/// Días con cupos libres, agrupados desde los slots del tutor.
///
/// Lógica pura (sin Flutter) para poder testearla aislada.
class SlotDay {
  const SlotDay({required this.key, required this.date, required this.slots});

  final String key;
  final DateTime date;
  final List<Slot> slots;

  String get label => key.substring(8);
}

/// Agrupa los slots por día local de Costa Rica, ordenados por fecha.
List<SlotDay> groupSlotsByDay(List<Slot> slots) {
  final byKey = <String, List<Slot>>{};

  for (final slot in slots) {
    // Clave por día en hora de Costa Rica (UTC−6), no en UTC.
    final local = slot.startAt.toUtc().subtract(const Duration(hours: 6));
    final key =
        '${local.year.toString().padLeft(4, '0')}-'
        '${local.month.toString().padLeft(2, '0')}-'
        '${local.day.toString().padLeft(2, '0')}';
    byKey.putIfAbsent(key, () => []).add(slot);
  }

  final days = byKey.entries.map((entry) {
    final sorted = [...entry.value]
      ..sort((a, b) => a.startAt.compareTo(b.startAt));
    return SlotDay(key: entry.key, date: sorted.first.startAt, slots: sorted);
  }).toList()..sort((a, b) => a.date.compareTo(b.date));

  return days;
}

/// Franja del día según la hora local (UTC−6): mañana (<12), tarde (<18), noche.
String dayPartLabel(DateTime utcStart) {
  final local = utcStart.toUtc().subtract(const Duration(hours: 6));
  if (local.hour < 12) return 'Mañana';
  if (local.hour < 18) return 'Tarde';
  return 'Noche';
}
