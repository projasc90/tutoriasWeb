using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Services;

/// <summary>
/// Orquesta el canal de sesión (ADR-017): cuando una reserva pasa a
/// <c>Confirmed</c> se crea el evento con enlace de videollamada y se guarda en
/// la propia reserva; al cancelar se borra el evento del calendario.
///
/// Invariantes:
/// <list type="bullet">
///   <item>Nunca lanza: un fallo de Google no puede tumbar la confirmación de un pago.</item>
///   <item>Idempotente: si ya hay <c>MeetLink</c> no se llama al proveedor.</item>
///   <item>Solo para <c>Confirmed</c>: una reserva en pago o rechazada no agenda nada.</item>
///   <item>Reintentable: el error del proveedor queda en <c>MeetSyncError</c> y el
///   endpoint <c>POST /api/reservations/{id}/meet</c> vuelve a intentarlo.</item>
/// </list>
/// </summary>
public class ReservationMeetCoordinator(
    IMeetingScheduler scheduler,
    IUserRepository users,
    ITutorRepository tutors,
    IReservationRepository reservations)
{
    public const string NotConfirmedError = "La reserva no está confirmada";
    public const string AlreadyCreatedError = "La sesión ya tiene enlace de videollamada";

    /// <summary>
    /// ¿Hay proveedor configurado? Sin él no se escribe nada en la reserva: el
    /// endpoint de reintento responde 503 y la UI muestra el aviso de configuración
    /// en lugar de un error de sincronización ficticio.
    /// </summary>
    public bool IsConfigured => scheduler.IsConfigured;

    /// <summary>
    /// Crea el enlace si falta. Devuelve true si tras la llamada la reserva tiene
    /// <c>MeetLink</c> (creado ahora o ya existente).
    /// </summary>
    /// <param name="slot">
    /// Slot ya resuelto por el llamador. Necesario al crear la reserva, donde la
    /// navegación <c>Reservation.Slot</c> aún no está cargada.
    /// </param>
    public async Task<bool> TryEnsureAsync(
        Reservation reservation, CancellationToken ct, Slot? slot = null)
    {
        ArgumentNullException.ThrowIfNull(reservation);

        if (reservation.Status != ReservationStatus.Confirmed)
            return false;

        if (!string.IsNullOrWhiteSpace(reservation.MeetLink))
            return true;

        if (!scheduler.IsConfigured)
            return false;

        var request = await BuildRequestAsync(reservation, slot ?? reservation.Slot, ct);
        if (request is null)
        {
            await PersistErrorAsync(reservation, "No se pudo resolver la sesión a agendar", ct);
            return false;
        }

        var result = await scheduler.CreateEventAsync(request, ct);

        if (!result.Success)
        {
            await PersistErrorAsync(reservation, result.Error, ct);
            return false;
        }

        reservation.MeetLink = result.JoinUrl;
        reservation.MeetEventId = result.EventId;
        reservation.MeetCreatedAt = DateTime.UtcNow;
        reservation.MeetSyncError = null;
        await reservations.UpdateAsync(reservation, ct);

        return true;
    }

    /// <summary>Borra el evento remoto al cancelar/rechazar. Best-effort, sin lanzar.</summary>
    public async Task TryDeleteAsync(Reservation reservation, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(reservation);

        if (string.IsNullOrWhiteSpace(reservation.MeetEventId))
            return;

        if (!scheduler.IsConfigured)
            return;

        var result = await scheduler.DeleteEventAsync(reservation.MeetEventId, ct);

        if (result.Success)
        {
            // El evento ya no existe: se limpia la referencia para no reintentar.
            reservation.MeetLink = null;
            reservation.MeetEventId = null;
            reservation.MeetCreatedAt = null;
            reservation.MeetSyncError = null;
        }
        else
        {
            reservation.MeetSyncError = Shorten(result.Error);
        }

        await reservations.UpdateAsync(reservation, ct);
    }

    /// <summary>
    /// Prepara la solicitud con los datos de la sesión. Devuelve null cuando la
    /// reserva no trae el slot/tutor esperado (no se agenda nada a ciegas).
    /// </summary>
    private async Task<MeetingRequest?> BuildRequestAsync(
        Reservation reservation, Slot? slot, CancellationToken ct)
    {
        if (slot is null)
            return null;

        // El tutor del seed no siempre tiene cuenta vinculada (UserId nulo): el
        // correo del tutor es opcional, el del estudiante siempre existe.
        var tutorUser = slot.Tutor?.UserId is Guid tutorUserId
            ? await users.GetByIdAsync(tutorUserId, ct)
            : null;

        var tutor = slot.Tutor ?? (await tutors.GetByIdAsync(slot.TutorId, ct));
        var student = reservation.Student ?? await users.GetByIdAsync(reservation.StudentId, ct);

        var attendees = new List<MeetingAttendee>();
        if (!string.IsNullOrWhiteSpace(student?.Email))
            attendees.Add(new MeetingAttendee(student.Email, DisplayName(student.FullName)));
        if (!string.IsNullOrWhiteSpace(tutorUser?.Email))
            attendees.Add(new MeetingAttendee(tutorUser.Email, DisplayName(tutorUser.FullName)));

        var tutorName = tutor?.Name ?? "tu tutor";
        var summary = $"Tutoría con {tutorName} — TutHoras";
        var description = string.Join(
            '\n',
            "Sesión 1-a-1 de TutHoras.",
            $"Tutor: {tutorName}",
            tutor?.Institutions is { Count: > 0 } institutions
                ? $"Institución: {string.Join(", ", institutions)}"
                : null,
            $"Reserva: {reservation.Id}",
            "El enlace de esta videollamada también está en Mis reservas.",
            "Incluye pizarra colaborativa.");

        return new MeetingRequest(
            reservation.Id,
            summary,
            description,
            slot.StartAt,
            slot.EndAt,
            tutor?.TimeZoneId ?? "America/Costa_Rica",
            attendees);
    }

    /// <summary>Persiste el diagnóstico del proveedor sin romper el flujo del pago.</summary>
    private async Task PersistErrorAsync(Reservation reservation, string? error, CancellationToken ct)
    {
        reservation.MeetSyncError = Shorten(error ?? "Error desconocido del proveedor");
        await reservations.UpdateAsync(reservation, ct);
    }

    private static string Shorten(string? message) =>
        message is null ? "Error desconocido del proveedor"
        : message.Length <= 500 ? message
        : message[..500];

    /// <summary>Primer nombre + inicial, igual que las reseñas públicas.</summary>
    private static string DisplayName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "Participante";

        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return parts.Length switch
        {
            0 => "Participante",
            1 => parts[0],
            _ => $"{parts[0]} {char.ToUpperInvariant(parts[1][0])}.",
        };
    }
}
