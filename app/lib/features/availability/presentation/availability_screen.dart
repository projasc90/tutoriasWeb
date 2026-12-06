import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/json/api_json.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../auth/presentation/auth_controller.dart';
import '../../catalogs/presentation/catalogs_providers.dart';
import '../data/availability_api.dart';
import '../domain/availability.dart';

final availabilityApiProvider = Provider<AvailabilityApi>((ref) {
  return AvailabilityApi(ref.watch(authenticatedApiClientProvider));
});

final availabilityProvider = FutureProvider<AvailabilitySettings?>((ref) async {
  ref.keepAlive();
  return ref.watch(availabilityApiProvider).get();
});

/// Editor de la agenda semanal: zona horaria, franjas por día y excepciones.
class AvailabilityScreen extends ConsumerWidget {
  const AvailabilityScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final settings = ref.watch(availabilityProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Mi agenda')),
      body: settings.when(
        loading: () => const LoadingView(message: 'Cargando tu agenda…'),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tu agenda.',
          onRetry: () => ref.invalidate(availabilityProvider),
        ),
        data: (data) {
          if (data == null) {
            return const EmptyView(
              icon: Icons.person_off_rounded,
              title: 'Sin perfil de docente',
              description:
                  'Tu cuenta no tiene perfil de tutor. Completa tu postulación '
                  'desde el sitio web para gestionar tu agenda aquí.',
            );
          }
          return _AvailabilityEditor(initial: data);
        },
      ),
    );
  }
}

class _AvailabilityEditor extends ConsumerStatefulWidget {
  const _AvailabilityEditor({required this.initial});

  final AvailabilitySettings initial;

  @override
  ConsumerState<_AvailabilityEditor> createState() =>
      _AvailabilityEditorState();
}

class _AvailabilityEditorState extends ConsumerState<_AvailabilityEditor> {
  late AvailabilitySettings _settings = widget.initial;
  bool _saving = false;
  String? _error;

  void _update(AvailabilitySettings next) => setState(() {
    _settings = next;
    _error = null;
  });

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(availabilityApiProvider).replace(_settings);
      ref.invalidate(availabilityProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(const SnackBar(content: Text('Agenda guardada.')));
    } on ApiBusinessError catch (error) {
      if (!mounted) return;
      setState(() {
        _error = ErrorCopy.forCode(
          error.code,
          ErrorCopy.availability,
          error.message,
        );
      });
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() => _error = error.message);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _editRule(AvailabilityRule? rule, int weekday) async {
    final result = await showDialog<AvailabilityRule?>(
      context: context,
      builder: (_) => _RuleDialog(rule: rule, weekday: weekday),
    );

    if (result == null) return;

    final rules = [..._settings.rules]
      ..removeWhere(
        (r) =>
            r.weekday == weekday &&
            r.startMinutes == (rule?.startMinutes ?? -1),
      )
      ..add(result);

    _update(_settings.copyWith(rules: rules));
  }

  void _removeRule(AvailabilityRule rule) {
    _update(
      _settings.copyWith(
        rules: _settings.rules
            .where(
              (r) =>
                  !(r.weekday == rule.weekday &&
                      r.startMinutes == rule.startMinutes),
            )
            .toList(),
      ),
    );
  }

  void _copyDay(int fromWeekday) {
    final rules = _settings.rulesFor(fromWeekday);
    if (rules.isEmpty) return;

    final next = _settings.rules
        .where((r) => r.weekday != fromWeekday)
        .toList();
    // Copia a todos los días que no tienen franjas propias.
    for (var weekday = 0; weekday < 7; weekday++) {
      if (weekday == fromWeekday) continue;
      if (_settings.rulesFor(weekday).isNotEmpty) continue;
      for (final rule in rules) {
        next.add(
          AvailabilityRule(
            weekday: weekday,
            startMinutes: rule.startMinutes,
            endMinutes: rule.endMinutes,
          ),
        );
      }
    }

    _update(_settings.copyWith(rules: next));
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(
          'Copiado ${AvailabilitySettings.weekdays[fromWeekday]} a los días '
          'vacíos.',
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final catalogs = ref.watch(catalogsProvider).valueOrNull;

    return Column(
      children: [
        Expanded(
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 12, 20, 24),
            children: [
              SectionCard(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    SwitchListTile.adaptive(
                      contentPadding: EdgeInsets.zero,
                      value: _settings.weeklyEnabled,
                      onChanged: (value) =>
                          _update(_settings.copyWith(weeklyEnabled: value)),
                      title: const Text('Agenda semanal activa'),
                      subtitle: const Text(
                        'Al desactivarla no se generan horarios reservables.',
                      ),
                    ),
                    const Divider(height: 24),
                    DropdownButtonFormField<String>(
                      initialValue: _settings.timeZoneId,
                      decoration: const InputDecoration(
                        labelText: 'Zona horaria',
                      ),
                      items: [
                        for (final timeZone
                            in catalogs?.timeZones ?? [_settings.timeZoneId])
                          DropdownMenuItem(
                            value: timeZone,
                            child: Text(timeZone),
                          ),
                      ],
                      onChanged: (value) {
                        if (value == null) return;
                        _update(_settings.copyWith(timeZoneId: value));
                      },
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 20),
              Text(
                'Franjas por día',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 4),
              Text(
                'Las horas deben ser exactas. Los estudiantes solo verán los '
                'espacios libres dentro de estas franjas.',
                style: Theme.of(context).textTheme.bodyMedium,
              ),
              const SizedBox(height: 12),
              for (var weekday = 0; weekday < 7; weekday++)
                _DayCard(
                  weekday: weekday,
                  rules: _settings.rulesFor(weekday),
                  onAdd: () => _editRule(null, weekday),
                  onEdit: (rule) => _editRule(rule, weekday),
                  onRemove: _removeRule,
                  onCopy: () => _copyDay(weekday),
                ),
              if (_error != null) ...[
                const SizedBox(height: 12),
                Text(
                  _error!,
                  style: const TextStyle(color: AppColors.error, fontSize: 13),
                ),
              ],
            ],
          ),
        ),
        SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(20, 8, 20, 12),
            child: FilledButton(
              onPressed: _saving ? null : _save,
              child: _saving
                  ? const SizedBox(
                      width: 20,
                      height: 20,
                      child: CircularProgressIndicator(
                        strokeWidth: 2,
                        color: Colors.white,
                      ),
                    )
                  : const Text('Guardar agenda'),
            ),
          ),
        ),
      ],
    );
  }
}

class _DayCard extends StatelessWidget {
  const _DayCard({
    required this.weekday,
    required this.rules,
    required this.onAdd,
    required this.onEdit,
    required this.onRemove,
    required this.onCopy,
  });

  final int weekday;
  final List<AvailabilityRule> rules;
  final VoidCallback onAdd;
  final ValueChanged<AvailabilityRule> onEdit;
  final ValueChanged<AvailabilityRule> onRemove;
  final VoidCallback onCopy;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: SectionCard(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Text(
                  AvailabilitySettings.weekdays[weekday],
                  style: const TextStyle(
                    fontWeight: FontWeight.w600,
                    fontSize: 14,
                  ),
                ),
                const Spacer(),
                if (rules.isNotEmpty)
                  IconButton(
                    tooltip: 'Copiar a días vacíos',
                    visualDensity: VisualDensity.compact,
                    icon: const Icon(Icons.copy_all_rounded, size: 18),
                    onPressed: onCopy,
                  ),
                IconButton(
                  tooltip: 'Añadir franja',
                  visualDensity: VisualDensity.compact,
                  icon: const Icon(Icons.add_circle_outline_rounded, size: 20),
                  onPressed: onAdd,
                ),
              ],
            ),
            if (rules.isEmpty)
              const Padding(
                padding: EdgeInsets.only(top: 2),
                child: Text(
                  'Sin disponibilidad',
                  style: TextStyle(
                    fontSize: 12,
                    color: AppColors.onSurfaceVariant,
                  ),
                ),
              )
            else
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  for (final rule in rules)
                    InputChip(
                      label: Text(
                        '${minutesToLabel(rule.startMinutes)} – '
                        '${minutesToLabel(rule.endMinutes)}',
                        style: const TextStyle(
                          fontFamily: AppFonts.numeric,
                          fontSize: 12,
                        ),
                      ),
                      onPressed: () => onEdit(rule),
                      onDeleted: () => onRemove(rule),
                      deleteIcon: const Icon(Icons.close_rounded, size: 15),
                    ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}

/// Diálogo para crear o editar una franja horaria.
class _RuleDialog extends StatefulWidget {
  const _RuleDialog({required this.rule, required this.weekday});

  final AvailabilityRule? rule;
  final int weekday;

  @override
  State<_RuleDialog> createState() => _RuleDialogState();
}

class _RuleDialogState extends State<_RuleDialog> {
  late int _start = widget.rule?.startMinutes ?? 8 * 60;
  late int _end = widget.rule?.endMinutes ?? 18 * 60;
  String? _error;

  Future<void> _pick({required bool isStart}) async {
    final initial = isStart ? _start : _end;
    final picked = await showTimePicker(
      context: context,
      initialTime: TimeOfDay(hour: initial ~/ 60, minute: initial % 60),
    );
    if (picked == null) return;

    setState(() {
      final minutes = picked.hour * 60 + picked.minute;
      if (isStart) {
        _start = minutes;
      } else {
        _end = minutes;
      }
    });
  }

  void _submit() {
    // El backend exige granularidad de 1 h y fin posterior al inicio.
    if (_end <= _start) {
      setState(() => _error = 'La hora final debe ser posterior al inicio.');
      return;
    }
    if (_start % 60 != 0 || _end % 60 != 0) {
      setState(() => _error = 'Usa horas exactas (por ejemplo, 08:00).');
      return;
    }

    Navigator.of(context).pop(
      AvailabilityRule(
        weekday: widget.weekday,
        startMinutes: _start,
        endMinutes: _end,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text(
        'Franja del ${AvailabilitySettings.weekdays[widget.weekday].toLowerCase()}',
      ),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Row(
            children: [
              Expanded(
                child: _TimeField(
                  label: 'Inicio',
                  value: minutesToLabel(_start),
                  onTap: () => _pick(isStart: true),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _TimeField(
                  label: 'Fin',
                  value: minutesToLabel(_end),
                  onTap: () => _pick(isStart: false),
                ),
              ),
            ],
          ),
          if (_error != null) ...[
            const SizedBox(height: 10),
            Text(
              _error!,
              style: const TextStyle(color: AppColors.error, fontSize: 12),
            ),
          ],
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: const Text('Cancelar'),
        ),
        FilledButton(onPressed: _submit, child: const Text('Guardar')),
      ],
    );
  }
}

class _TimeField extends StatelessWidget {
  const _TimeField({
    required this.label,
    required this.value,
    required this.onTap,
  });

  final String label;
  final String value;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(AppRadii.md),
      child: InputDecorator(
        decoration: InputDecoration(labelText: label),
        child: Text(
          value,
          style: const TextStyle(fontFamily: AppFonts.numeric, fontSize: 15),
        ),
      ),
    );
  }
}
