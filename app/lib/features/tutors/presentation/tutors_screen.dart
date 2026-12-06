import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../catalogs/domain/platform_catalogs.dart';
import '../../catalogs/presentation/catalogs_providers.dart';
import '../../shell/role_shell.dart';
import '../domain/tutor.dart';
import 'tutor_card.dart';
import 'tutors_providers.dart';

/// Directorio de tutores con búsqueda y filtros alimentados por catálogos.
class TutorsScreen extends ConsumerStatefulWidget {
  const TutorsScreen({super.key});

  @override
  ConsumerState<TutorsScreen> createState() => _TutorsScreenState();
}

class _TutorsScreenState extends ConsumerState<TutorsScreen> {
  final TextEditingController _search = TextEditingController();
  Timer? _debounce;
  final ScrollController _scroll = ScrollController();

  @override
  void initState() {
    super.initState();
    _scroll.addListener(_onScroll);
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    _scroll.dispose();
    super.dispose();
  }

  void _onScroll() {
    if (!_scroll.hasClients) return;
    final remaining =
        _scroll.position.maxScrollExtent - _scroll.position.pixels;
    if (remaining < 400) {
      unawaited(ref.read(tutorSearchProvider.notifier).loadMore());
    }
  }

  void _onQueryChanged(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 300), () {
      ref
          .read(tutorFiltersProvider.notifier)
          .update((filters) => filters.copyWith(query: value));
    });
  }

  Future<void> _openFilters() async {
    final catalogs = ref.read(catalogsProvider).valueOrNull;
    if (catalogs == null) return;

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppColors.surface,
      builder: (_) => _FiltersSheet(catalogs: catalogs),
    );
  }

  @override
  Widget build(BuildContext context) {
    final state = ref.watch(tutorSearchProvider);
    final filters = ref.watch(tutorFiltersProvider);
    final activeFilters = [
      if (filters.institution != null) filters.institution!,
      if (filters.minRating != null) '${filters.minRating}+',
      if (filters.priceMin != null || filters.priceMax != null) 'Precio',
    ];

    return Scaffold(
      appBar: AppBar(
        title: const Text('Tutores'),
        actions: const [SignOutButton()],
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 4, 20, 12),
            child: Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _search,
                    textInputAction: TextInputAction.search,
                    onChanged: _onQueryChanged,
                    decoration: InputDecoration(
                      hintText: 'Materia, nombre o especialidad',
                      prefixIcon: const Icon(Icons.search_rounded, size: 20),
                      suffixIcon: _search.text.isEmpty
                          ? null
                          : IconButton(
                              icon: const Icon(Icons.close_rounded, size: 18),
                              onPressed: () {
                                _search.clear();
                                ref
                                    .read(tutorFiltersProvider.notifier)
                                    .update((f) => f.copyWith(query: ''));
                                setState(() {});
                              },
                            ),
                    ),
                  ),
                ),
                const SizedBox(width: 10),
                Badge(
                  isLabelVisible: activeFilters.isNotEmpty,
                  label: Text('${activeFilters.length}'),
                  child: IconButton.filledTonal(
                    icon: const Icon(Icons.tune_rounded),
                    onPressed: _openFilters,
                    tooltip: 'Filtros',
                  ),
                ),
              ],
            ),
          ),
          if (state.loading) const LinearProgressIndicator(minHeight: 2),
          Expanded(child: _body(state)),
        ],
      ),
    );
  }

  Widget _body(TutorSearchState state) {
    if (state.loading && state.items.isEmpty) {
      return const LoadingView(message: 'Buscando tutores…');
    }
    if (state.error != null && state.items.isEmpty) {
      return ErrorView(
        message: state.error!,
        onRetry: () => ref.read(tutorSearchProvider.notifier).refresh(),
      );
    }
    if (state.isEmpty) {
      return EmptyView(
        icon: Icons.search_off_rounded,
        title: 'Sin resultados',
        description: 'Prueba con otra materia o quita algunos filtros.',
        action: OutlinedButton(
          onPressed: _openFilters,
          child: const Text('Ajustar filtros'),
        ),
      );
    }

    return RefreshIndicator(
      onRefresh: () => ref.read(tutorSearchProvider.notifier).refresh(),
      child: ListView.separated(
        controller: _scroll,
        padding: const EdgeInsets.fromLTRB(20, 4, 20, 24),
        itemCount: state.items.length + (state.hasMore ? 1 : 0),
        separatorBuilder: (_, __) => const SizedBox(height: 14),
        itemBuilder: (context, index) {
          if (index >= state.items.length) {
            return const Padding(
              padding: EdgeInsets.symmetric(vertical: 18),
              child: Center(
                child: SizedBox(
                  width: 22,
                  height: 22,
                  child: CircularProgressIndicator(strokeWidth: 2),
                ),
              ),
            );
          }
          return TutorCard(tutor: state.items[index]);
        },
      ),
    );
  }
}

/// Hoja de filtros: toda opción sale de `GET /api/catalogs`.
class _FiltersSheet extends ConsumerWidget {
  const _FiltersSheet({required this.catalogs});

  final PlatformCatalogs catalogs;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final filters = ref.watch(tutorFiltersProvider);
    final notifier = ref.read(tutorFiltersProvider.notifier);

    return DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.85,
      maxChildSize: 0.95,
      builder: (context, scroll) {
        return ListView(
          controller: scroll,
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 32),
          children: [
            Center(
              child: Container(
                width: 40,
                height: 4,
                margin: const EdgeInsets.only(bottom: 16),
                decoration: BoxDecoration(
                  color: AppColors.outlineVariant,
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
            ),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  'Filtros',
                  style: Theme.of(context).textTheme.headlineSmall,
                ),
                TextButton(
                  onPressed: () => notifier.state = const TutorFilters(),
                  child: const Text('Limpiar'),
                ),
              ],
            ),
            const SizedBox(height: 8),
            const _Label('Institución'),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                ChoiceChip(
                  label: const Text('Todas'),
                  selected: filters.institution == null,
                  onSelected: (_) => notifier.update(
                    (f) => f.copyWith(clearInstitution: true),
                  ),
                ),
                for (final institution in catalogs.institutions)
                  ChoiceChip(
                    label: Text(institution.value),
                    selected: filters.institution == institution.value,
                    onSelected: (_) => notifier.update(
                      (f) => f.copyWith(institution: institution.value),
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 20),
            const _Label('Valoración mínima'),
            Wrap(
              spacing: 8,
              children: [
                for (final rating in catalogs.ratingFilters)
                  ChoiceChip(
                    label: Text(rating),
                    selected: _ratingMatches(filters.minRating, rating),
                    onSelected: (_) {
                      final value = _parseRating(rating);
                      notifier.update(
                        (f) => value == null
                            ? f.copyWith(clearMinRating: true)
                            : f.copyWith(minRating: value),
                      );
                    },
                  ),
              ],
            ),
            const SizedBox(height: 20),
            const _Label('Precio por hora'),
            _PriceRange(filters: filters, catalogs: catalogs),
            const SizedBox(height: 20),
            const _Label('Nivel'),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final level in catalogs.levels)
                  ChoiceChip(
                    label: Text(level),
                    selected: filters.level == level,
                    onSelected: (selected) => notifier.update(
                      (f) => selected
                          ? f.copyWith(level: level)
                          : f.copyWith(clearLevel: true),
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 20),
            const _Label('Disponibilidad'),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final availability in catalogs.availabilities)
                  ChoiceChip(
                    label: Text(availability),
                    selected: filters.availability == availability,
                    onSelected: (selected) => notifier.update(
                      (f) => selected
                          ? f.copyWith(availability: availability)
                          : f.copyWith(clearAvailability: true),
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 20),
            const _Label('Ordenar por'),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final sort in TutorSort.values)
                  ChoiceChip(
                    label: Text(sort.label),
                    selected: filters.sort == sort,
                    onSelected: (_) =>
                        notifier.update((f) => f.copyWith(sort: sort)),
                  ),
              ],
            ),
            const SizedBox(height: 28),
            FilledButton(
              onPressed: () => Navigator.of(context).pop(),
              child: const Text('Ver resultados'),
            ),
          ],
        );
      },
    );
  }

  static double? _parseRating(String value) {
    final match = RegExp(r'(\d+([.,]\d+)?)').firstMatch(value);
    if (match == null) return null;
    return double.tryParse(match.group(1)!.replaceAll(',', '.'));
  }

  static bool _ratingMatches(double? current, String option) {
    if (current == null) return option == 'Cualquiera';
    return _parseRating(option) == current;
  }
}

class _PriceRange extends ConsumerWidget {
  const _PriceRange({required this.filters, required this.catalogs});

  final TutorFilters filters;
  final PlatformCatalogs catalogs;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final current = (filters.priceMax ?? catalogs.priceMaxCrc).toDouble();
    final min = catalogs.priceMinCrc.toDouble();
    final max = catalogs.priceMaxCrc.toDouble();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Text(Fmt.crc(min.toInt())),
            const Spacer(),
            Text(
              'hasta ${Fmt.crc(current.toInt())}',
              style: const TextStyle(fontFamily: AppFonts.numeric),
            ),
          ],
        ),
        RangeSlider(
          values: RangeValues(min, current.clamp(min, max)),
          min: min,
          max: max,
          divisions: ((max - min) / catalogs.priceStepCrc).round().clamp(
            1,
            100,
          ),
          labels: RangeLabels(Fmt.crc(min.toInt()), Fmt.crc(current.toInt())),
          onChanged: (values) {
            ref
                .read(tutorFiltersProvider.notifier)
                .update(
                  (f) => f.copyWith(
                    priceMin: values.start > min ? values.start.round() : null,
                    priceMax: values.end < max ? values.end.round() : null,
                  ),
                );
          },
        ),
      ],
    );
  }
}

class _Label extends StatelessWidget {
  const _Label(this.text);

  final String text;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Text(
        text.toUpperCase(),
        style: const TextStyle(
          fontFamily: AppFonts.body,
          fontSize: 11,
          fontWeight: FontWeight.w600,
          letterSpacing: 0.8,
          color: AppColors.onSurfaceVariant,
        ),
      ),
    );
  }
}
