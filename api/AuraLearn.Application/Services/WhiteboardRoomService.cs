using System.Text;
using System.Text.Json;
using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Services;

/// <summary>Códigos de error de la pizarra (contrato `{ error }` del API).</summary>
public static class WhiteboardErrors
{
    /// <summary>La reserva no existe o el usuario no es partícipe. Nunca 403 (GOTCHA-034).</summary>
    public const string RoomNotFound = "WHITEBOARD_ROOM_NOT_FOUND";

    public const string ReservationNotConfirmed = "WHITEBOARD_RESERVATION_NOT_CONFIRMED";

    public const string OutsideWindow = "WHITEBOARD_OUTSIDE_WINDOW";

    /// <summary>Algún participante no tiene identidad de Firebase vinculada.</summary>
    public const string AccountNotLinked = "WHITEBOARD_ACCOUNT_NOT_LINKED";

    /// <summary>No hay credenciales de la base realtime configuradas.</summary>
    public const string StoreUnavailable = "WHITEBOARD_STORE_UNAVAILABLE";

    public const string EventsInvalid = "WHITEBOARD_EVENTS_INVALID";

    /// <summary>`seq` no es estrictamente creciente: el orden se corrompería al replicar.</summary>
    public const string EventsOutOfOrder = "WHITEBOARD_EVENTS_OUT_OF_ORDER";

    /// <summary>Un evento dice venir de alguien que no está en la sala.</summary>
    public const string EventsForeignAuthor = "WHITEBOARD_EVENTS_FOREIGN_AUTHOR";

    /// <summary>El log excede el tamaño que acepta una petición en Vercel (4.5 MB).</summary>
    public const string EventsTooLarge = "WHITEBOARD_EVENTS_TOO_LARGE";

    /// <summary>La sesión existe pero nunca se guardó: no hay pizarra que mostrar.</summary>
    public const string SessionNotSaved = "WHITEBOARD_SESSION_NOT_SAVED";
}

/// <summary>Resultado de abrir/consultar una sala.</summary>
public record WhiteboardRoomResult(
    bool IsSuccess,
    WhiteboardRoomDto? Value = null,
    string? ErrorCode = null,
    bool IsNotFound = false,
    bool IsUnavailable = false)
{
    public static WhiteboardRoomResult Ok(WhiteboardRoomDto value) => new(true, value);
    public static WhiteboardRoomResult NotFound() => new(false, ErrorCode: WhiteboardErrors.RoomNotFound, IsNotFound: true);
    public static WhiteboardRoomResult Unavailable() => new(false, ErrorCode: WhiteboardErrors.StoreUnavailable, IsUnavailable: true);
    public static WhiteboardRoomResult Invalid(string code) => new(false, ErrorCode: code);
}

/// <summary>Resultado de cerrar una sesión.</summary>
public record WhiteboardSessionResult(
    bool IsSuccess,
    WhiteboardSessionDto? Value = null,
    string? ErrorCode = null,
    bool IsNotFound = false)
{
    public static WhiteboardSessionResult Ok(WhiteboardSessionDto value) => new(true, value);
    public static WhiteboardSessionResult NotFound() => new(false, ErrorCode: WhiteboardErrors.RoomNotFound, IsNotFound: true);
    public static WhiteboardSessionResult Invalid(string code) => new(false, ErrorCode: code);
}

/// <summary>Resultado de leer una pizarra ya guardada.</summary>
public record StoredWhiteboardResult(
    bool IsSuccess,
    WhiteboardSessionDetailDto? Value = null,
    string? ErrorCode = null,
    bool IsNotFound = false)
{
    public static StoredWhiteboardResult Ok(WhiteboardSessionDetailDto value) => new(true, value);
    public static StoredWhiteboardResult NotFound() => new(false, ErrorCode: WhiteboardErrors.RoomNotFound, IsNotFound: true);
    public static StoredWhiteboardResult Invalid(string code) => new(false, ErrorCode: code);
}

/// <summary>
/// Caso de uso de la pizarra colaborativa (ADR-026/027).
///
/// <para>
/// El servicio **no transporta trazos**: solo decide quién puede entrar (escribiendo
/// el *grant* que leen las *rules* del proveedor) y persiste el log al cerrar. Esa
/// separación es lo que permite que el transporte corra sobre RTDB sin que la base
/// de datos reciba una escritura por trazo.
/// </para>
///
/// <para>Invariantes:</para>
/// <list type="bullet">
///   <item>Solo partícipes de una reserva <c>Confirmed</c>; cualquier otro recibe 404.</item>
///   <item>Ventana: abre 15 min antes del inicio (espejo de `joinWindow` en web) y
///   vive hasta 2 h después del fin — una tutoría puede alargarse y rechazar el
///   cierre perdería el trabajo del estudiante.</item>
///   <item>`finalize` es idempotente por sala y nunca reduce lo ya guardado.</item>
/// </list>
/// </summary>
public class WhiteboardRoomService(
    IReservationRepository reservations,
    IUserRepository users,
    IWhiteboardRoomStore store,
    IWhiteboardSessionRepository sessions)
{
    /// <summary>Minutos antes del inicio en que se puede abrir la pizarra.</summary>
    public const int JoinOpenMinutesBefore = 15;

    /// <summary>
    /// Horas después del fin en que la sala sigue viva. Más generoso que la ventana
    /// de entrada a la reunión: el objetivo es no perder trazos de una sesión que se
    /// alargó, no permitir entradas nuevas.
    /// </summary>
    public const int RoomLifetimeHours = 2;

    /// <summary>Tope de eventos por cierre (≈ 45 min con throttle de 30 ev/s).</summary>
    public const int MaxEvents = 20_000;

    /// <summary>Margen bajo el límite de 4.5 MB por petición de Vercel.</summary>
    public const int MaxPayloadBytes = 4_000_000;

    /// <summary>
    /// Opciones para releer el log persistido.
    ///
    /// `JsonSerializerDefaults.Web` es obligatorio, no un detalle: el log se escribió
    /// desde el cliente en **camelCase** y el deserializador por defecto es
    /// *case-sensitive* (`PropertyNameCaseInsensitive = false`). Sin esto, cada
    /// evento vuelve con las propiedades en `null` y **sin lanzar excepción**, así que
    /// la vista previa mostraría un lienzo vacío sin ningún error.
    /// </summary>
    private static readonly JsonSerializerOptions WebJsonOptions =
        new(JsonSerializerDefaults.Web);

    public bool IsConfigured => store.IsConfigured;

    /// <summary>URL pública de la base (diagnóstico). Null si está apagada.</summary>
    public string? DatabaseUrl => store.DatabaseUrl;

    /// <summary>
    /// Comprueba la cadena completa contra la base real. Devuelve null si funciona.
    /// Solo para el endpoint de diagnóstico de Admin.
    /// </summary>
    public Task<string?> ProbeAsync(CancellationToken ct) => store.ProbeAsync(ct);

    /// <summary> 
    /// ¿Se puede guardar el cierre? Falso cuando falta la migración de
    /// `whiteboard_sessions`. El transporte puede estar perfecto y aun así no
    /// poder cerrar la sesión, y ese caso no lo detecta <see cref="ProbeAsync"/>.
    /// </summary>
    public Task<bool> IsPersistenceReadyAsync(CancellationToken ct) =>
        sessions.IsAvailableAsync(ct);

    /// <summary>
    /// Borra las salas vencidas del transporte y devuelve cuántas eliminó. Se invoca
    /// desde el cron de mantenimiento; sin esto el nodo crece indefinidamente.
    /// </summary>
    public Task<int> PurgeExpiredRoomsAsync(CancellationToken ct) => store.PurgeExpiredAsync(ct);

    /// <summary>
    /// Devuelve la pizarra **ya guardada** de una reserva, con su log completo, para
    /// verla y descargarla desde el historial de sesiones.
    ///
    /// No reutiliza `EnsureRoomAsync` a propósito: aquel **reabre** la sala (escribe
    /// el *grant* y devuelve la URL del transporte), que es justo lo contrario de lo
    /// que se quiere al consultar una sesión pasada.
    ///
    /// La autorización es la misma que en el resto del módulo: si el usuario no es
    /// partícipe de la reserva, **404** y no 403 (GOTCHA-034: un 403 confirmaría que
    /// la reserva existe).
    /// </summary>
    public async Task<StoredWhiteboardResult> GetStoredAsync(
        Guid userId, Guid reservationId, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null || !IsParticipant(reservation, userId))
            return StoredWhiteboardResult.NotFound();

        var session = await sessions.GetByRoomAsync(reservationId.ToString("N"), ct);
        if (session is null)
            return StoredWhiteboardResult.Invalid(WhiteboardErrors.SessionNotSaved);

        IReadOnlyList<WhiteboardEventDto> events;
        try
        {
            // **Con `JsonSerializerDefaults.Web`, no con las opciones por defecto.**
            // El log se guardó desde el cliente en camelCase (`seq`, `authorUid`…) y
            // el deserializador por defecto es *case-sensitive*: devolvería los
            // objetos con todas las propiedades en `null` sin lanzar ninguna
            // excepción. Es el mismo patrón que GOTCHA-078 (un sentido se prueba y el
            // otro no).
            events = JsonSerializer.Deserialize<List<WhiteboardEventDto>>(
                         session.EventsJson, WebJsonOptions)
                     ?? [];
        }
        catch (JsonException)
        {
            events = [];
        }

        return StoredWhiteboardResult.Ok(new WhiteboardSessionDetailDto(
            session.Id,
            session.ReservationId,
            session.RoomId,
            session.ClosedAt,
            session.StrokeCount,
            session.EventCount,
            events));
    }

    /// <summary>
    /// Abre (o recupera) la sala de una reserva. Idempotente: el main stage lo llama
    /// al montar aunque el panel ya la haya creado.
    /// </summary>
    public async Task<WhiteboardRoomResult> EnsureRoomAsync(
        Guid userId, Guid reservationId, CancellationToken ct)
    {
        if (!store.IsConfigured)
            return WhiteboardRoomResult.Unavailable();

        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null || !IsParticipant(reservation, userId))
            return WhiteboardRoomResult.NotFound();

        if (reservation.Status != ReservationStatus.Confirmed)
            return WhiteboardRoomResult.Invalid(WhiteboardErrors.ReservationNotConfirmed);

        var now = DateTime.UtcNow;
        var opensAt = reservation.Slot.StartAt.AddMinutes(-JoinOpenMinutesBefore);
        var expiresAt = reservation.Slot.EndAt.AddHours(RoomLifetimeHours);

        if (now < opensAt || now > expiresAt)
            return WhiteboardRoomResult.Invalid(WhiteboardErrors.OutsideWindow);

        var participants = await ResolveParticipantsAsync(reservation, userId, ct);
        if (participants is null)
            return WhiteboardRoomResult.Invalid(WhiteboardErrors.AccountNotLinked);

        var roomId = reservation.Id.ToString("N");
        var grant = new WhiteboardRoomGrant(
            roomId,
            reservation.Id,
            participants.Value.All,
            participants.Value.TutorUid,
            expiresAt,
            WhiteboardRoomGrant.OpenStatus);

        // Fallo del transporte (credencial mal formada, red, permisos): 503, no 422.
        // La diferencia importa: 422 significa «tu petición no es válida» y aquí el
        // problema es del servidor, no del usuario.
        if (!await store.SaveGrantAsync(grant, ct))
            return WhiteboardRoomResult.Unavailable();

        return WhiteboardRoomResult.Ok(new WhiteboardRoomDto(
            roomId,
            $"whiteboard/{roomId}",
            store.DatabaseUrl!,
            expiresAt));
    }

    /// <summary>
    /// Cierra la sesión y guarda el log. Reintentar con el mismo contenido devuelve
    /// la fila existente sin duplicarla; si llega un log mayor (recuperado del
    /// checkpoint de una sala que quedó abierta) reemplaza al anterior.
    /// </summary>
    public async Task<WhiteboardSessionResult> FinalizeAsync(
        Guid userId, string roomId, FinalizeWhiteboardRequest request, CancellationToken ct)
    {
        if (request.Events is null || request.Events.Count == 0)
            return WhiteboardSessionResult.Invalid(WhiteboardErrors.EventsInvalid);

        if (request.Events.Count > MaxEvents)
            return WhiteboardSessionResult.Invalid(WhiteboardErrors.EventsTooLarge);

        if (!Guid.TryParseExact(roomId, "N", out var reservationId))
            return WhiteboardSessionResult.NotFound();

        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null || !IsParticipant(reservation, userId))
            return WhiteboardSessionResult.NotFound();

        if (reservation.Status != ReservationStatus.Confirmed)
            return WhiteboardSessionResult.Invalid(WhiteboardErrors.ReservationNotConfirmed);

        var participants = await ResolveParticipantsAsync(reservation, userId, ct);
        if (participants is null)
            return WhiteboardSessionResult.Invalid(WhiteboardErrors.AccountNotLinked);

        var validation = ValidateEvents(request.Events, participants.Value.All);
        if (validation is not null)
            return WhiteboardSessionResult.Invalid(validation);

        var existing = await sessions.GetByRoomAsync(roomId, ct);
        var now = DateTime.UtcNow;
        var strokeCount = request.Events.Count(e => string.Equals(e.Type, "stroke", StringComparison.Ordinal));

        if (existing is not null)
        {
            // Reintento del cliente: lo guardado ya cubre lo que llega.
            if (strokeCount <= existing.StrokeCount && request.Events.Count <= existing.EventCount)
                return WhiteboardSessionResult.Ok(ToDto(existing));

            // Checkpoint más completo (cierre brusco): se reemplaza el log.
            existing.EventsJson = JsonSerializer.Serialize(request.Events);
            existing.StrokeCount = strokeCount;
            existing.EventCount = request.Events.Count;
            existing.ClosedAt = now;
            existing.ClosedByUserId = userId;
            await sessions.UpdateAsync(existing, ct);
            await store.MarkClosedAsync(roomId, ct);
            return WhiteboardSessionResult.Ok(ToDto(existing));
        }

        var closesAt = reservation.Slot.EndAt.AddHours(RoomLifetimeHours);
        if (now > closesAt)
            return WhiteboardSessionResult.Invalid(WhiteboardErrors.OutsideWindow);

        var session = new WhiteboardSession
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            RoomId = roomId,
            ClosedAt = now,
            StrokeCount = strokeCount,
            EventCount = request.Events.Count,
            EventsJson = JsonSerializer.Serialize(request.Events),
            ClosedByUserId = userId,
            CreatedAt = now,
        };

        await sessions.AddAsync(session, ct);

        // Best-effort: si falla, las reglas dejarían la sala abierta hasta el TTL.
        await store.MarkClosedAsync(roomId, ct);

        return WhiteboardSessionResult.Ok(ToDto(session));
    }

    /// <summary>Estudiante dueño de la reserva o tutor que la imparte.</summary>
    private static bool IsParticipant(Reservation reservation, Guid userId) =>
        reservation.StudentId == userId
        || (reservation.Slot.Tutor.UserId is { } tutorUserId && tutorUserId == userId);

    /// <summary>
    /// Identidades de Firebase para el *grant*.
    ///
    /// **El solicitante siempre entra**, porque ya se validó que es partícipe; el
    /// otro lado solo si tiene cuenta de Google vinculada. Antes exigíamos las dos
    /// y una reserva con un tutor sin `UserId` (los del seed) devolvía
    /// `ACCOUNT_NOT_LINKED` aunque el estudiante sí pudiera dibujar: bloqueaba la
    /// pizarra por el lado que no estaba pidiendo entrar.
    ///
    /// No debilita la autorización: `participants` solo contiene identidades de
    /// personas que este servicio ya confirmó como parte de la reserva. Si el otro
    /// participante abre la sala, su propia llamada lo añade.
    /// </summary>
    private async Task<Participants?> ResolveParticipantsAsync(
        Reservation reservation, Guid requesterId, CancellationToken ct)
    {
        var requesterUid = await GetFirebaseUidAsync(requesterId, ct);
        if (requesterUid is null)
            return null;

        var otherId = requesterId == reservation.StudentId
            ? reservation.Slot.Tutor.UserId
            : reservation.StudentId;

        var otherUid = otherId is { } id ? await GetFirebaseUidAsync(id, ct) : null;

        var all = new List<string> { requesterUid };
        if (otherUid is not null && !string.Equals(otherUid, requesterUid, StringComparison.Ordinal))
            all.Add(otherUid);

        // `tutorUid` es informativo: si el tutor no tiene cuenta vinculada se deja
        // al solicitante, para no publicar un identificador inventado.
        var tutorUid = requesterId == reservation.StudentId
            ? otherUid ?? requesterUid
            : requesterUid;

        return new Participants(all, tutorUid);
    }

    private async Task<string?> GetFirebaseUidAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        var subject = user?.ExternalSubject?.Trim();
        return string.IsNullOrWhiteSpace(subject) ? null : subject;
    }

    /// <summary>Devuelve el código de error o null si el log es válido.</summary>
    private static string? ValidateEvents(
        IReadOnlyList<WhiteboardEventDto> events, IReadOnlyList<string> participants)
    {
        string? previous = null;

        foreach (var item in events)
        {
            if (string.IsNullOrWhiteSpace(item.Seq)
                || string.IsNullOrWhiteSpace(item.Type)
                || string.IsNullOrWhiteSpace(item.AuthorUid))
                return WhiteboardErrors.EventsInvalid;

            if (!participants.Contains(item.AuthorUid, StringComparer.Ordinal))
                return WhiteboardErrors.EventsForeignAuthor;

            // Estrictamente creciente: si se repite o retrocede, el replay reproduciría
            // el lienzo en otro orden (la skill exige `seq` como autoridad del orden).
            if (previous is not null && string.CompareOrdinal(previous, item.Seq) >= 0)
                return WhiteboardErrors.EventsOutOfOrder;

            previous = item.Seq;
        }

        var size = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(events));
        return size > MaxPayloadBytes ? WhiteboardErrors.EventsTooLarge : null;
    }

    private static WhiteboardSessionDto ToDto(WhiteboardSession session) => new(
        session.Id,
        session.ReservationId,
        session.RoomId,
        session.ClosedAt,
        session.StrokeCount,
        session.EventCount);

    private readonly record struct Participants(IReadOnlyList<string> All, string TutorUid);
}
