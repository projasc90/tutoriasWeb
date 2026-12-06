import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:uuid/uuid.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/json/api_json.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../../../core/router/app_router.dart';
import '../../../core/theme/app_theme.dart';
import '../../auth/presentation/auth_controller.dart';
import '../../catalogs/presentation/catalogs_providers.dart';
import '../../checkout/presentation/checkout_screen.dart';
import '../../reservations/data/reservations_api.dart';
import '../../reservations/domain/reservation.dart';
import '../../tutors/domain/slot_days.dart';
import '../../tutors/domain/tutor.dart';
import '../../tutors/presentation/tutors_providers.dart';
import '../../wallet/presentation/wallet_providers.dart';

/// Motor de reserva: días → franjas → materia → monedero.
///
/// Reglas no negociables (ADR-021/022):
/// - máximo `catalogs.maxBlockSessions` slots y **consecutivos**;
/// - la materia debe pertenecer al tutor;
/// - `idempotencyKey` fija por intento (`block-<uuid4>`);
/// - el slot se bloquea al crear la reserva, no al pagar.
class BookingSheet extends ConsumerStatefulWidget {
  const BookingSheet({required this.tutor, super.key});

  final Tutor tutor;

  @override
  ConsumerState<BookingSheet> createState() => _BookingSheetState();
}

class _BookingSheetState extends ConsumerState<BookingSheet> {
  String? _dayKey;
  final List<Slot> _selected = [];
  String? _subject;
  bool _useWallet = false;
  bool _submitting = false;
  String? _error;

  /// Clave de idempotencia del intento actual: se reutiliza en reintentos y se
  /// regenera si cambia la selección.
  String _idempotencyKey = const Uuid().v4();

  void _resetKey() => _idempotencyKey = const Uuid().v4();

  void _toggleSlot(Slot slot, List<Slot> daySlots, int maxSessions) {
    final already = _selected.any((s) => s.id == slot.id);

    if (already) {
      setState(() {
        _selected.removeWhere((s) => s.id == slot.id);
        _error = null;
      });
      _resetKey();
      return;
    }

    if (_selected.length >= maxSessions) {
      setState(() => _error = 'Máximo $maxSessions horas seguidas.');
      return;
    }

    // Solo se admiten slots contiguos al bloque ya elegido.
    if (_selected.isEmpty) {
      setState(() {
        _selected.add(slot);
        _error = null;
      });
      _resetKey();
      return;
    }

    final ordered = [..._selected, slot]
      ..sort((a, b) => a.startAt.compareTo(b.startAt));

    final contiguous = _isContiguous(ordered);
    if (!contiguous) {
      setState(() {
        _selected
          ..clear()
          ..add(slot);
        _error = 'Las horas deben ser consecutivas: reiniciamos la selección.';
      });
      _resetKey();
      return;
    }

    setState(() {
      _selected
        ..clear()
        ..addAll(ordered);
      _error = null;
    });
    _resetKey();
  }

  bool _isContiguous(List<Slot> slots) {
    for (var i = 1; i < slots.length; i++) {
      if (slots[i].startAt != slots[i - 1].endAt) return false;
    }
    return true;
  }

  Future<void> _submit(int maxSessions) async {
    final subject = _subject;
    if (subject == null || subject.isEmpty) {
      setState(() => _error = 'Elige la materia de la sesión.');
      return;
    }

    setState(() {
      _submitting = true;
      _error = null;
    });

    try {
      final api = ReservationsApi(ref.read(authenticatedApiClientProvider));
      final reservation = await api.createBlock(
        CreateBlockPayload(
          slotIds: _selected.map((s) => s.id).toList(growable: false),
          idempotencyKey: 'block-$_idempotencyKey',
          subject: subject,
          useWalletBalance: _useWallet,
        ),
      );

      if (!mounted) return;
      Navigator.of(context).pop();

      if (reservation.status == ReservationStatus.confirmed) {
        context.go(Routes.reservations);
        return;
      }

      await showDialog<void>(
        context: context,
        barrierDismissible: false,
        builder: (_) => CheckoutScreen(reservation: reservation),
      );
    } on ApiBusinessError catch (error) {
      if (!mounted) return;
      setState(() {
        _submitting = false;
        _error = ErrorCopy.forCode(
          error.code,
          ErrorCopy.reservations,
          error.message,
        );
      });
      if (error.code == 'SLOT_ALREADY_RESERVED' ||
          error.code == 'BLOCK_SLOT_ALREADY_RESERVED') {
        ref.invalidate(tutorSlotsProvider(widget.tutor.id));
        _selected.clear();
        _resetKey();
      }
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _submitting = false;
        _error = error.message;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final slotsAsync = ref.watch(tutorSlotsProvider(widget.tutor.id));
    final catalogs = ref.watch(catalogsProvider).valueOrNull;
    final wallet = ref.watch(walletBalanceProvider).valueOrNull;
    final maxSessions = catalogs?.maxBlockSessions ?? 4;

    final total = _selected.fold<int>(
      0,
      (sum, slot) => sum + widget.tutor.priceCrc,
    );
    final canPayWithWallet =
        wallet != null && wallet.balanceCrc >= total && total > 0;

    return DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.92,
      maxChildSize: 0.96,
      builder: (context, scroll) {
        return Column(
          children: [
            _Handle(),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 0, 20, 8),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      'Reservar con ${widget.tutor.name}',
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close_rounded),
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                ],
              ),
            ),
            const Divider(),
            Expanded(
              child: slotsAsync.when(
                loading: () => const Center(
                  child: CircularProgressIndicator(strokeWidth: 2),
                ),
                error: (error, _) => Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Text(
                      error is ApiException
                          ? error.message
                          : 'No pudimos cargar los horarios.',
                      textAlign: TextAlign.center,
                    ),
                  ),
                ),
                data: (slots) {
                  if (slots.isEmpty) {
                    return const Center(
                      child: Padding(
                        padding: EdgeInsets.all(24),
                        child: Text(
                          'Este tutor no tiene horarios disponibles por ahora.',
                          textAlign: TextAlign.center,
                        ),
                      ),
                    );
                  }

                  final days = groupSlotsByDay(slots);
                  final activeKey = _dayKey ?? days.first.key;
                  final activeDay = days.firstWhere(
                    (d) => d.key == activeKey,
                    orElse: () => days.first,
                  );

                  return ListView(
                    controller: scroll,
                    padding: const EdgeInsets.fromLTRB(20, 12, 20, 24),
                    children: [
                      Text(
                        '1 · Elige el día',
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 10),
                      SizedBox(
                        height: 62,
                        child: ListView.separated(
                          scrollDirection: Axis.horizontal,
                          itemCount: days.length,
                          separatorBuilder: (_, __) => const SizedBox(width: 8),
                          itemBuilder: (context, index) {
                            final day = days[index];
                            final selected = day.key == activeKey;
                            return InkWell(
                              borderRadius: BorderRadius.circular(AppRadii.md),
                              onTap: () => setState(() => _dayKey = day.key),
                              child: Container(
                                width: 66,
                                alignment: Alignment.center,
                                decoration: BoxDecoration(
                                  color: selected
                                      ? AppColors.primary
                                      : AppColors.surfaceContainerLowest,
                                  borderRadius: BorderRadius.circular(
                                    AppRadii.md,
                                  ),
                                  border: Border.all(
                                    color: selected
                                        ? AppColors.primary
                                        : AppColors.outlineVariant,
                                  ),
                                ),
                                child: Column(
                                  mainAxisAlignment: MainAxisAlignment.center,
                                  children: [
                                    Text(
                                      Fmt.dayKey(day.date).substring(8),
                                      style: TextStyle(
                                        fontSize: 18,
                                        fontWeight: FontWeight.w700,
                                        fontFamily: AppFonts.numeric,
                                        color: selected
                                            ? Colors.white
                                            : AppColors.onSurface,
                                      ),
                                    ),
                                    Text(
                                      Fmt.shortDate(day.date).split(' ').last,
                                      style: TextStyle(
                                        fontSize: 11,
                                        color: selected
                                            ? Colors.white70
                                            : AppColors.onSurfaceVariant,
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                            );
                          },
                        ),
                      ),
                      const SizedBox(height: 20),
                      Text(
                        '2 · Elige las horas',
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        'Hasta $maxSessions horas seguidas · ${Fmt.crc(widget.tutor.priceCrc)} por hora',
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                      const SizedBox(height: 12),
                      _SlotsByPart(
                        day: activeDay,
                        selected: _selected,
                        onTap: (slot) =>
                            _toggleSlot(slot, activeDay.slots, maxSessions),
                      ),
                      const SizedBox(height: 20),
                      Text(
                        '3 · Materia de la sesión',
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 10),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          for (final subject in widget.tutor.subjects)
                            ChoiceChip(
                              label: Text(subject),
                              selected:
                                  _subject != null &&
                                  normalizeSubject(_subject!) ==
                                      normalizeSubject(subject),
                              onSelected: (_) =>
                                  setState(() => _subject = subject),
                            ),
                        ],
                      ),
                      if (canPayWithWallet) ...[
                        const SizedBox(height: 20),
                        SwitchListTile.adaptive(
                          contentPadding: EdgeInsets.zero,
                          value: _useWallet,
                          onChanged: (value) =>
                              setState(() => _useWallet = value),
                          title: Text(
                            'Pagar con monedero (${Fmt.crc(wallet.balanceCrc)})',
                          ),
                          subtitle: const Text(
                            'Se descuenta del saldo y la reserva queda confirmada.',
                          ),
                        ),
                      ],
                    ],
                  );
                },
              ),
            ),
            _Footer(
              selectedCount: _selected.length,
              total: total,
              submitting: _submitting,
              error: _error,
              onConfirm: _selected.isEmpty || _submitting
                  ? null
                  : () => _submit(maxSessions),
            ),
          ],
        );
      },
    );
  }
}

class _SlotsByPart extends StatelessWidget {
  const _SlotsByPart({
    required this.day,
    required this.selected,
    required this.onTap,
  });

  final SlotDay day;
  final List<Slot> selected;
  final ValueChanged<Slot> onTap;

  @override
  Widget build(BuildContext context) {
    final parts = <String, List<Slot>>{};
    for (final slot in day.slots) {
      parts.putIfAbsent(dayPartLabel(slot.startAt), () => []).add(slot);
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        for (final entry in parts.entries) ...[
          Text(
            entry.key,
            style: const TextStyle(
              fontSize: 11,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.6,
              color: AppColors.onSurfaceVariant,
            ),
          ),
          const SizedBox(height: 8),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              for (final slot in entry.value)
                _SlotChip(
                  slot: slot,
                  selected: selected.any((s) => s.id == slot.id),
                  onTap: () => onTap(slot),
                ),
            ],
          ),
          const SizedBox(height: 14),
        ],
      ],
    );
  }
}

class _SlotChip extends StatelessWidget {
  const _SlotChip({
    required this.slot,
    required this.selected,
    required this.onTap,
  });

  final Slot slot;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(AppRadii.md),
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
        decoration: BoxDecoration(
          color: selected
              ? AppColors.primary
              : AppColors.surfaceContainerLowest,
          borderRadius: BorderRadius.circular(AppRadii.md),
          border: Border.all(
            color: selected ? AppColors.primary : AppColors.outlineVariant,
          ),
        ),
        child: Text(
          Fmt.time(slot.startAt),
          style: TextStyle(
            fontFamily: AppFonts.numeric,
            fontSize: 13,
            fontWeight: FontWeight.w500,
            color: selected ? Colors.white : AppColors.onSurface,
          ),
        ),
      ),
    );
  }
}

class _Footer extends StatelessWidget {
  const _Footer({
    required this.selectedCount,
    required this.total,
    required this.submitting,
    required this.error,
    required this.onConfirm,
  });

  final int selectedCount;
  final int total;
  final bool submitting;
  final String? error;
  final VoidCallback? onConfirm;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: EdgeInsets.fromLTRB(
        20,
        12,
        20,
        20 + MediaQuery.viewInsetsOf(context).bottom,
      ),
      decoration: const BoxDecoration(
        color: AppColors.surfaceContainerLowest,
        border: Border(top: BorderSide(color: AppColors.outlineVariant)),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (error != null) ...[
            Text(
              error!,
              style: const TextStyle(color: AppColors.error, fontSize: 13),
            ),
            const SizedBox(height: 8),
          ],
          Row(
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    selectedCount == 0
                        ? 'Sin horas elegidas'
                        : '$selectedCount hora${selectedCount == 1 ? '' : 's'}',
                    style: Theme.of(context).textTheme.labelSmall,
                  ),
                  Text(
                    Fmt.crc(total),
                    style: const TextStyle(
                      fontFamily: AppFonts.numeric,
                      fontSize: 20,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ],
              ),
              const SizedBox(width: 16),
              Expanded(
                child: FilledButton(
                  onPressed: onConfirm,
                  child: submitting
                      ? const SizedBox(
                          width: 20,
                          height: 20,
                          child: CircularProgressIndicator(
                            strokeWidth: 2,
                            color: Colors.white,
                          ),
                        )
                      : const Text('Continuar'),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _Handle extends StatelessWidget {
  @override
  Widget build(BuildContext context) {
    return Center(
      child: Container(
        width: 40,
        height: 4,
        margin: const EdgeInsets.symmetric(vertical: 10),
        decoration: BoxDecoration(
          color: AppColors.outlineVariant,
          borderRadius: BorderRadius.circular(2),
        ),
      ),
    );
  }
}
