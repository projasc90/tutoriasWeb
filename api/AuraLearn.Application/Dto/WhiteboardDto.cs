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
/// **Es una clase con `init`, no un record posicional.** Con un record posicional,
/// System.Text.Json puede interpretar el objeto entero como el valor del parámetro
/// único y fallar con:
///
/// ```
/// The JSON value could not be converted to CreateWhiteboardRoomRequest.
/// Path: $.reservationId
/// ```
///
/// Con propiedades escribibles cada campo se enlaza por nombre, sin depender de la
/// aridad del constructor.
///
/// Acepta **dos alias** y ambos son opcionales a propósito:
///
/// - `reservationId`: lo que envía el panel lateral, que conoce la reserva.
/// - `roomId`: lo que reenvía el escenario principal, que solo tiene el identificador
///   que viajó en `additionalData`.
///
/// Los identificadores llegan como **texto**, no como <see cref="Guid"/>, porque el
/// `roomId` que emite este mismo API va en formato `"N"` (32 caracteres sin guiones)
/// y el convertidor de `Guid` de System.Text.Json **solo acepta `"D"`**: enlazar
/// directamente a `Guid?` devuelve `The JSON value is not in a supported Guid format`.
/// Por eso se enlazan como `string` y se normalizan con <see cref="Guid.TryParse"/>
/// (acepta `D`, `N`, `B` y `P`) al resolver el identificador.
/// </summary>
public sealed class CreateWhiteboardRoomRequest
{
    /// <summary>Identificador de la reserva (`"D"`, `"N"`, `"B"` o `"P"`).</summary>
    public string? ReservationId { get; init; }

    /// <summary>Alias del mismo identificador, usado por el escenario principal.</summary>
    public string? RoomId { get; init; }

    /// <summary>
    /// Identificador efectivo, sea cual sea el alias usado. Devuelve `null` si no
    /// viene ninguno o si ninguno es un GUID válido; el controller traduce eso a 422
    /// con código en lugar de dejar que el enlace produzca un 400 opaco.
    /// </summary>
    public Guid? ResolveId()
    {
        foreach (var raw in new[] { ReservationId, RoomId })
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            if (Guid.TryParse(raw, out var id) && id != Guid.Empty)
            {
                return id;
            }
        }

        return null;
    }
}

/// <summary>Sesión cerrada y persistida.</summary>
public sealed record WhiteboardSessionDto(
    Guid Id,
    Guid ReservationId,
    string RoomId,
    DateTime ClosedAt,
    int StrokeCount,
    int EventCount);

/// <summary>
/// Sesión guardada **con su log**, para verla y descargarla desde el historial.
///
/// Es un DTO aparte de <see cref="WhiteboardSessionDto"/> a propósito: el de
/// `finalize` lo devuelve el servidor al cerrar y no necesita reenviar 4 MB de
/// eventos al cliente que acaba de enviarlos.
/// </summary>
public sealed record WhiteboardSessionDetailDto(
    Guid Id,
    Guid ReservationId,
    string RoomId,
    DateTime ClosedAt,
    int StrokeCount,
    int EventCount,
    IReadOnlyList<WhiteboardEventDto> Events);
