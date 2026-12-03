namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Puerto de agenda/videollamada: crea y borra el evento con enlace de sesión
/// para una reserva confirmada. La implementación concreta (Google Calendar/Meet,
/// Zoom u otra) vive en Infrastructure; Application no conoce el proveedor.
///
/// El contrato es <em>best-effort</em>: un fallo del proveedor NUNCA debe
/// interrumpir la confirmación del pago. El resultado se persiste como
/// diagnóstico (<c>MeetSyncError</c>) y se reintenta con un endpoint explícito.
/// </summary>
public interface IMeetingScheduler
{
    /// <summary>¿Hay credenciales configuradas? Sin ellas el endpoint responde 503.</summary>
    bool IsConfigured { get; }

    /// <summary>Crea el evento con la conferencia y devuelve el enlace para unirse.</summary>
    Task<MeetingCreationResult> CreateEventAsync(MeetingRequest request, CancellationToken ct);

    /// <summary>Borra el evento del calendario. Idempotente: un 404/410 cuenta como éxito.</summary>
    Task<MeetingDeletionResult> DeleteEventAsync(string eventId, CancellationToken ct);
}

/// <summary>Asistente a invitar al evento (email ya validado por el llamador).</summary>
public sealed record MeetingAttendee(string Email, string? DisplayName);

/// <summary>Datos que necesita el proveedor para agendar la sesión.</summary>
/// <remarks>
/// Las fechas llegan en UTC; el <paramref name="TimeZoneId"/> (IANA) le dice al
/// proveedor cómo presentar el evento. Nunca se asume la zona del servidor.
/// </remarks>
public sealed record MeetingRequest(
    Guid ReservationId,
    string Summary,
    string Description,
    DateTime StartUtc,
    DateTime EndUtc,
    string TimeZoneId,
    IReadOnlyList<MeetingAttendee> Attendees);

/// <summary>
/// Resultado uniforme de la creación. El mensaje de error es apto para logs y
/// para <c>MeetSyncError</c>: never incluye tokens ni secretos.
/// </summary>
public sealed record MeetingCreationResult(
    bool Success,
    string? JoinUrl = null,
    string? EventId = null,
    string? Error = null)
{
    public static MeetingCreationResult Ok(string joinUrl, string eventId) =>
        new(true, joinUrl, eventId);

    public static MeetingCreationResult Failed(string error) =>
        new(false, Error: error);
}

/// <summary>Resultado del borrado del evento.</summary>
public sealed record MeetingDeletionResult(bool Success, string? Error = null)
{
    public static MeetingDeletionResult Ok() => new(true);

    public static MeetingDeletionResult Failed(string error) => new(false, error);
}
