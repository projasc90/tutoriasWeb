/// Error de la API ya normalizado para la UI.
///
/// La API responde de tres formas distintas: `{ "error": "CODE" }` en la mayoría
/// de los casos de negocio, `ProblemDetails` en algunos endpoints y **cuerpo
/// vacío** en los `403` de `Forbid()`. Por eso el mapeo nunca depende solo del
/// body: el `statusCode` es la fuente de verdad.
sealed class ApiException implements Exception {
  const ApiException(this.statusCode, this.message);

  /// Código HTTP de la respuesta (0 si el fallo fue de red).
  final int statusCode;

  /// Mensaje en español listo para mostrar al usuario.
  final String message;

  @override
  String toString() => 'ApiException($statusCode): $message';
}

/// Error de negocio con código estable del backend (`SLOT_ALREADY_RESERVED`…).
final class ApiBusinessError extends ApiException {
  const ApiBusinessError(int statusCode, this.code, String message)
    : super(statusCode, message);

  /// Código UPPER_SNAKE del backend. Es la clave para traducir a copy.
  final String code;
}

/// 401: token ausente, inválido o expirado (o cuenta desactivada).
final class UnauthorizedException extends ApiException {
  const UnauthorizedException([String message = 'Tu sesión expiró.'])
    : super(401, message);
}

/// 403: rol insuficiente. El body puede venir vacío.
final class ForbiddenException extends ApiException {
  const ForbiddenException([
    String message = 'No tienes permiso para esta acción.',
  ]) : super(403, message);
}

/// 404: recurso inexistente o ajeno (la API no distingue ambos casos).
final class NotFoundException extends ApiException {
  const NotFoundException([String message = 'No encontramos lo que buscas.'])
    : super(404, message);
}

/// 5xx: el servidor falló; se puede reintentar.
final class ServerException extends ApiException {
  const ServerException(super.statusCode, super.message);
}

/// Fallo de red sin respuesta HTTP (timeout, sin conexión, DNS).
final class NetworkException extends ApiException {
  const NetworkException([String message = 'No hay conexión con el servidor.'])
    : super(0, message);
}
