using System.Text.Json;

namespace AuraLearn.Application.Dto;

/// <summary>
/// Datos para conectar el navegador a la sala de pizarra. No contiene secretos:
/// la autorización real son las *rules* del transporte, que leen el *grant*.
/// </summary>
public sealed record WhiteboardRoomDto(
    string RoomId,
    string RtdbPath,
    string DatabaseUrl,
    DateTime ExpiresAt);

/// <summary>
/// Un evento del lienzo. <c>Seq</c> es la clave de orden (ordenable
/// lexicográficamente y único entre clientes); <c>Data</c> es específico del tipo
/// (punto, color, grosor) y se persiste sin interpretar.
/// </summary>
public sealed record WhiteboardEventDto(
    string Seq,
    string Type,
    string AuthorUid,
    JsonElement? Data = null);

/// <summary>
/// Cierre de la sesión: el log completo del lienzo. El cliente lo obtiene de su
/// propio registro local (y del checkpoint) porque el transporte no se consulta
/// al cerrar.
/// </summary>
public sealed record FinalizeWhiteboardRequest(IReadOnlyList<WhiteboardEventDto> Events);

/// <summary>
/// Petición de apertura de sala.
///
/// Acepta **dos alias** y ambos son opcionales a propósito:
///
/// - `reservationId`: lo que envía el panel lateral, que conoce la reserva.
/// - `roomId`: lo que reenvía el escenario principal, que solo tiene el identificador
///   que viajó en `additionalData` (es el mismo valor en formato `"N"`).
///
/// Si los dos campos fueran obligatorios y con un solo nombre, cualquier desajuste
/// entre versiones del cliente y el servidor se manifiesta como un **400 vacío** de
/// `[ApiController]`, imposible de diagnosticar desde la UI. Con esta forma, el
/// servicio responde un 422 con código propio y el usuario ve la causa.
/// </summary>
public sealed record CreateWhiteboardRoomRequest(Guid? ReservationId = null, Guid? RoomId = null)
{
    /// <summary>Identificador efectivo, sea cual sea el alias usado.</summary>
    public Guid? ResolveId() => ReservationId ?? RoomId;
}

/// <summary>Sesión cerrada y persistida.</summary>
public sealed record WhiteboardSessionDto(
    Guid Id,
    Guid ReservationId,
    string RoomId,
    DateTime ClosedAt,
    int StrokeCount,
    int EventCount);
