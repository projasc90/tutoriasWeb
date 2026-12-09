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

/// <summary>Petición de apertura: la reserva que se va a dibujar.</summary>
public sealed record CreateWhiteboardRoomRequest(Guid ReservationId);

/// <summary>Sesión cerrada y persistida.</summary>
public sealed record WhiteboardSessionDto(
    Guid Id,
    Guid ReservationId,
    string RoomId,
    DateTime ClosedAt,
    int StrokeCount,
    int EventCount);
