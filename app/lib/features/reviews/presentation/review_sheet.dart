import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../../../core/theme/app_theme.dart';
import '../domain/review.dart';
import 'reviews_providers.dart';
import '../../reservations/domain/reservation.dart';

/// Hoja para calificar o editar la reseña de una sesión.
class ReviewSheet extends ConsumerStatefulWidget {
  const ReviewSheet({required this.reservation, this.existing, super.key});

  final Reservation reservation;

  /// Reseña previa si se está editando.
  final MyReview? existing;

  @override
  ConsumerState<ReviewSheet> createState() => _ReviewSheetState();
}

class _ReviewSheetState extends ConsumerState<ReviewSheet> {
  late int _stars = widget.existing?.stars ?? 5;
  late final TextEditingController _comment = TextEditingController(
    text: widget.existing?.comment ?? '',
  );
  bool _saving = false;
  String? _error;

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    setState(() {
      _saving = true;
      _error = null;
    });

    final api = ref.read(reviewsApiProvider);
    final comment = _comment.text.trim();

    try {
      final existingId = widget.existing?.id;
      if (existingId == null) {
        await api.create(
          reservationId: widget.reservation.id,
          stars: _stars,
          comment: comment,
        );
      } else {
        await api.update(reviewId: existingId, stars: _stars, comment: comment);
      }
      if (!mounted) return;
      Navigator.of(context).pop();
    } on ApiBusinessError catch (error) {
      if (!mounted) return;
      setState(() {
        _saving = false;
        _error = ErrorCopy.forCode(
          error.code,
          ErrorCopy.reviews,
          error.message,
        );
      });
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _saving = false;
        _error = error.message;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final editing = widget.existing != null;

    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 40,
            height: 4,
            margin: const EdgeInsets.symmetric(vertical: 12),
            decoration: BoxDecoration(
              color: AppColors.outlineVariant,
              borderRadius: BorderRadius.circular(2),
            ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(24, 0, 24, 24),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(
                  editing ? 'Editar reseña' : 'Calificar sesión',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 4),
                Text(
                  'Con ${widget.reservation.tutorName}',
                  style: Theme.of(context).textTheme.bodyMedium,
                ),
                const SizedBox(height: 20),
                Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: List.generate(5, (index) {
                    final value = index + 1;
                    return IconButton(
                      onPressed: () => setState(() => _stars = value),
                      icon: Icon(
                        value <= _stars
                            ? Icons.star_rounded
                            : Icons.star_outline_rounded,
                        size: 34,
                        color: value <= _stars
                            ? AppColors.tertiaryContainer
                            : AppColors.outline,
                      ),
                    );
                  }),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: _comment,
                  maxLines: 4,
                  maxLength: 1000,
                  decoration: const InputDecoration(
                    labelText: 'Comentario (opcional)',
                    hintText: '¿Cómo fue la sesión?',
                    alignLabelWithHint: true,
                  ),
                ),
                if (_error != null) ...[
                  const SizedBox(height: 8),
                  Text(
                    _error!,
                    style: const TextStyle(
                      color: AppColors.error,
                      fontSize: 13,
                    ),
                  ),
                ],
                const SizedBox(height: 16),
                FilledButton(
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
                      : Text(editing ? 'Guardar cambios' : 'Publicar reseña'),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
