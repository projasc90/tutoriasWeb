import 'package:flutter/material.dart';

import '../../../core/theme/app_theme.dart';
import '../../reservations/domain/reservation.dart';

/// Etiqueta, color de texto y fondo por estado (espejo de
/// `web/lib/reservation-status.ts`).
({String label, Color fg, Color bg}) statusTone(ReservationStatus status) {
  switch (status) {
    case ReservationStatus.pendingPayment:
      return (
        label: status.label,
        fg: AppColors.tertiary,
        bg: AppColors.tertiaryContainer.withValues(alpha: 0.14),
      );
    case ReservationStatus.confirmed:
      return (
        label: status.label,
        fg: AppColors.primary,
        bg: AppColors.primaryFixed,
      );
    case ReservationStatus.completed:
      return (
        label: status.label,
        fg: AppColors.success,
        bg: const Color(0x1F146C2E),
      );
    case ReservationStatus.rejected:
    case ReservationStatus.cancelled:
    case ReservationStatus.expired:
      return (
        label: status.label,
        fg: AppColors.error,
        bg: AppColors.errorContainer,
      );
  }
}
