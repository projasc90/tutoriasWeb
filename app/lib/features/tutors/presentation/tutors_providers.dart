import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../auth/presentation/auth_controller.dart';
import '../data/tutors_api.dart';
import '../domain/tutor.dart';

final tutorsApiProvider = Provider<TutorsApi>((ref) {
  return TutorsApi(ref.watch(authenticatedApiClientProvider));
});

/// Filtros activos del directorio.
final tutorFiltersProvider = StateProvider<TutorFilters>(
  (ref) => const TutorFilters(),
);

/// Resultados paginados del directorio. Se recarga al cambiar los filtros.
class TutorSearchState {
  const TutorSearchState({
    this.items = const [],
    this.page = 1,
    this.totalCount = 0,
    this.loading = false,
    this.loadingMore = false,
    this.error,
  });

  final List<Tutor> items;
  final int page;
  final int totalCount;
  final bool loading;
  final bool loadingMore;
  final String? error;

  bool get hasMore => page * 12 < totalCount;
  bool get isEmpty => items.isEmpty && !loading && error == null;

  TutorSearchState copyWith({
    List<Tutor>? items,
    int? page,
    int? totalCount,
    bool? loading,
    bool? loadingMore,
    String? error,
    bool clearError = false,
  }) {
    return TutorSearchState(
      items: items ?? this.items,
      page: page ?? this.page,
      totalCount: totalCount ?? this.totalCount,
      loading: loading ?? this.loading,
      loadingMore: loadingMore ?? this.loadingMore,
      error: clearError ? null : (error ?? this.error),
    );
  }
}

class TutorSearchController extends Notifier<TutorSearchState> {
  static const int _pageSize = 12;

  @override
  TutorSearchState build() {
    final filters = ref.watch(tutorFiltersProvider);
    Future<void>.microtask(() => _load(filters));
    return const TutorSearchState(loading: true);
  }

  Future<void> refresh() => _load(ref.read(tutorFiltersProvider));

  Future<void> loadMore() async {
    final current = state;
    if (!current.hasMore || current.loading || current.loadingMore) return;

    state = current.copyWith(loadingMore: true, clearError: true);
    try {
      final next = await ref
          .read(tutorsApiProvider)
          .search(ref.read(tutorFiltersProvider), current.page + 1, _pageSize);
      final merged = _applySort([
        ...state.items,
        ...next.items,
      ], ref.read(tutorFiltersProvider).sort);
      state = state.copyWith(
        items: merged,
        page: next.page,
        totalCount: next.totalCount,
        loadingMore: false,
      );
    } on Exception catch (error) {
      state = state.copyWith(loadingMore: false, error: _message(error));
    }
  }

  Future<void> _load(TutorFilters filters) async {
    state = state.copyWith(loading: true, clearError: true);
    try {
      final page = await ref
          .read(tutorsApiProvider)
          .search(filters, 1, _pageSize);
      state = TutorSearchState(
        items: _applySort(page.items, filters.sort),
        page: page.page,
        totalCount: page.totalCount,
      );
    } on Exception catch (error) {
      state = TutorSearchState(error: _message(error));
    }
  }

  /// Orden sobre la página cargada (igual que el web: `applySort` client-side).
  List<Tutor> _applySort(List<Tutor> items, TutorSort sort) {
    final copy = [...items];
    switch (sort) {
      case TutorSort.relevance:
        return copy;
      case TutorSort.rating:
        copy.sort((a, b) => b.rating.compareTo(a.rating));
      case TutorSort.reviews:
        copy.sort((a, b) => b.reviews.compareTo(a.reviews));
      case TutorSort.priceAsc:
        copy.sort((a, b) => a.priceCrc.compareTo(b.priceCrc));
      case TutorSort.priceDesc:
        copy.sort((a, b) => b.priceCrc.compareTo(a.priceCrc));
    }
    return copy;
  }

  String _message(Object error) {
    final text = error.toString();
    return text.startsWith('ApiException')
        ? text.split(': ').skip(1).join(': ')
        : 'No pudimos cargar los tutores.';
  }
}

final tutorSearchProvider =
    NotifierProvider<TutorSearchController, TutorSearchState>(
      TutorSearchController.new,
    );

/// Detalle de un tutor.
final tutorDetailProvider = FutureProvider.family<Tutor, String>((ref, id) {
  return ref.watch(tutorsApiProvider).byId(id);
});

/// Slots reservables de un tutor.
final tutorSlotsProvider = FutureProvider.family<List<Slot>, String>((
  ref,
  tutorId,
) {
  return ref.watch(tutorsApiProvider).slots(tutorId);
});
