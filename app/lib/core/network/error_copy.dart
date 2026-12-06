/// Traducciones de códigos de error del backend a copy en español.
///
/// Mapas por dominio: se busca el código exacto y, si no existe, se usa el
/// `fallback` del status HTTP. Nunca se muestra el código crudo al usuario.
abstract final class ErrorCopy {
  /// Códigos comunes a varias pantallas.
  static const Map<String, String> _common = {
    'VALIDATION_FAILED': 'Revisa los datos: hay campos con errores.',
    'ACCOUNT_DISABLED':
        'Tu cuenta está desactivada. Escríbenos para reactivarla.',
    'INVALID_CREDENTIALS': 'Credenciales incorrectas.',
  };

  /// Reservas y checkout.
  static const Map<String, String> reservations = {
    'SLOT_ALREADY_RESERVED': 'Ese horario acaba de ocuparse. Elige otro.',
    'SLOT_IN_PAST_OR_SELF_BOOKING': 'Ese horario ya no está disponible.',
    'COMPROBANTE_REUTILIZADO_O_RESERVA_NO_PENDIENTE':
        'No pudimos registrar el comprobante: revisa la reserva.',
    'COMPROBANTE_INVALIDO': 'El comprobante no es válido.',
    'CANNOT_CANCEL_IN_TERMINAL_STATE': 'Esta reserva ya no se puede cancelar.',
    'RESERVATION_NOT_CONFIRMED': 'La reserva debe estar confirmada.',
    'SESSION_NOT_ENDED': 'La sesión todavía no termina.',
    'MEET_NOT_CONFIGURED': 'El enlace de la sesión aún no está disponible.',
    'BLOCK_INVALID_COUNT': 'Puedes reservar entre 1 y 4 horas seguidas.',
    'BLOCK_NOT_CONTIGUOUS': 'Las horas deben ser consecutivas.',
    'BLOCK_MIXED_TUTORS': 'Todas las horas deben ser con el mismo tutor.',
    'BLOCK_SLOT_ALREADY_RESERVED': 'Una de las horas ya está ocupada.',
    'BLOCK_SLOT_IN_PAST': 'Una de las horas ya pasó.',
    'BLOCK_INVALID_SUBJECT': 'Elige una materia del tutor.',
  };

  /// Disponibilidad del tutor.
  static const Map<String, String> availability = {
    'AVAILABILITY_OVERLAP': 'Las franjas se solapan.',
    'AVAILABILITY_INVALID_TIMEZONE': 'Zona horaria no soportada.',
    'AVAILABILITY_INVALID_EXCEPTIONS': 'Hay fechas de excepción inválidas.',
    'AVAILABILITY_INVALID_RULES': 'Revisa las franjas horarias.',
  };

  /// Reseñas.
  static const Map<String, String> reviews = {
    'REVIEW_NOT_ELIGIBLE': 'Todavía no puedes calificar esta sesión.',
    'REVIEW_ALREADY_EXISTS': 'Ya calificaste esta sesión.',
    'REVIEW_EDIT_WINDOW_EXPIRED': 'Pasó el plazo para editar la reseña.',
    'REVIEW_NOT_FOUND': 'No encontramos la reseña.',
  };

  /// Perfil del tutor.
  static const Map<String, String> profile = {
    'PROFILE_REJECTED_USE_REAPPLY':
        'Tu postulación fue rechazada: vuelve a postularte desde el sitio web.',
    'DOCUMENTS_LOCKED': 'Los documentos están bloqueados.',
    'IDENTIFICATION_LOCKED': 'La identificación ya está verificada.',
  };

  /// Resuelve el mensaje para un código dentro de un dominio.
  static String forCode(
    String code,
    Map<String, String> domain,
    String fallback,
  ) {
    return domain[code] ?? _common[code] ?? fallback;
  }

  /// Copy por defecto según el status HTTP cuando no hay código útil.
  static String forStatus(int statusCode) {
    if (statusCode == 401) return 'Tu sesión expiró. Vuelve a iniciar sesión.';
    if (statusCode == 403) return 'No tienes permiso para esta acción.';
    if (statusCode == 404) return 'No encontramos lo que buscas.';
    if (statusCode == 409) return 'Ese cambio choca con el estado actual.';
    if (statusCode == 422) return 'No pudimos completar la acción.';
    if (statusCode >= 500) return 'El servidor falló. Intenta de nuevo.';
    return 'Algo salió mal. Intenta de nuevo.';
  }
}
