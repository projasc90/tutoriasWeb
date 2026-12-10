namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Puerto de escritura del *grant* de una sala de pizarra en el transporte realtime
/// (implementado por Infrastructure contra Firebase Realtime Database).
///
/// El transporte **nunca** escribe en Postgres: este puerto existe solo para publicar
/// el permiso de la sala (qué usuarios pueden leer y escribir) y para cerrarla. La
/// autorización fina vive en las *rules* del proveedor, que leen este *grant*.
/// </summary>
public interface IWhiteboardRoomStore
{
    /// <summary>¿Hay credenciales configuradas? Sin ellas el endpoint responde 503.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// URL pública de la base realtime. Es lo que el navegador necesita para
    /// conectarse; no es un secreto (viaja igualmente en el bundle del frontend).
    /// Null si la integración está apagada.
    /// </summary>
    string? DatabaseUrl { get; }

    /// <summary>
    /// Publica (o repite) el permiso de la sala. Idempotente: reabrir una sala ya
    /// abierta reescribe los mismos valores.
    /// </summary>
    Task<bool> SaveGrantAsync(WhiteboardRoomGrant grant, CancellationToken ct);

    /// <summary>
    /// Marca la sala como cerrada para que las *rules* rechacen escrituras tardías.
    /// Best-effort: un fallo aquí no invalida el cierre en Postgres.
    /// </summary>
    Task MarkClosedAsync(string roomId, CancellationToken ct);

    /// <summary>
    /// Comprueba credenciales y permiso de escritura contra la base real y devuelve
    /// **null** si todo está bien o un código corto si algo falla
    /// (`NO_CONFIG`, `KEY_NOT_PEM`, `OAUTH_REJECTED`, `WRITE_REJECTED`).
    ///
    /// Existe porque un `WHITEBOARD_STORE_UNAVAILABLE` no distingue entre «la clave
    /// no es un PEM», «Google rechazó el canje» y «la base no acepta la escritura», y
    /// diagnosticarlo en producción desde el log del contenedor es lento.
    /// </summary>
    Task<string?> ProbeAsync(CancellationToken ct);

    /// <summary>
    /// Borra las salas cuyo `expiresAt` ya pasó y devuelve cuántas eliminó.
    ///
    /// Sin esto, el nodo crece para siempre: cada sesión de una hora deja cientos de
    /// miles de puntos en `events`. Se purga **solo por vencimiento**, nunca al
    /// cerrar: reabrir una sala guardada debe conservar el lienzo, y
    /// <see cref="SaveGrantAsync"/> vuelve a marcar la sala como `open`.
    ///
    /// Es seguro porque pasada la ventana el API ya rechaza abrir esa sala
    /// (`OutsideWindow`), así que el nodo es inalcanzable para los clientes.
    /// </summary>
    Task<int> PurgeExpiredAsync(CancellationToken ct);
}

/// <summary>
/// Permiso de una sala. Los identificadores son de Firebase (<c>auth.uid</c>), no
/// los <c>Guid</c> del API: es lo que comparan las *rules*.
/// </summary>
public sealed record WhiteboardRoomGrant(
    string RoomId,
    Guid ReservationId,
    IReadOnlyList<string> Participants,
    string TutorUid,
    DateTime ExpiresAtUtc,
    string Status)
{
    public const string OpenStatus = "open";
    public const string ClosedStatus = "closed";

    /// <summary>Epoch en milisegundos: el formato que las *rules* pueden comparar con <c>now</c>.</summary>
    public long ExpiresAtMillis =>
        new DateTimeOffset(DateTime.SpecifyKind(ExpiresAtUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
}
