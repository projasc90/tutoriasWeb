namespace AuraLearn.Domain.Entities;

/// <summary>
/// Cierre de una sesión de pizarra: el log de trazos que dibujaron tutor y
/// estudiante durante la reunión.
///
/// El transporte realtime (Firebase RTDB) no toca la base: esta fila es el único
/// rastro persistente y se escribe cuando el cliente envía <c>finalize</c> —o
/// cuando la Cloud Function de barrido recupera el checkpoint de una sala que
/// quedó abierta.
///
/// <para>
/// <b>Por qué un <c>jsonb</c> y no una tabla de eventos:</b> con 100 sesiones/mes y
/// ~5 000 trazos por sesión, una tabla `whiteboard_events` acumularía ~500 000
/// filas al mes de datos que solo se leen completos (replay, PDF). El log es un
/// documento, no una entidad consultable por campo; una fila por sesión se replica
/// de una lectura y evita 5 000 INSERT por cierre.
/// </para>
/// </summary>
public class WhiteboardSession
{
    public Guid Id { get; set; }

    public Guid ReservationId { get; set; }

    /// <summary>
    /// Identificador de la sala en el transporte. Es el <c>reservationId</c> en
    /// formato <c>"N"</c>: legible en la consola de Firebase y sin caracteres que
    /// haya que escapar en una ruta.
    /// </summary>
    public string RoomId { get; set; } = string.Empty;

    /// <summary>Momento del cierre (UTC).</summary>
    public DateTime ClosedAt { get; set; }

    /// <summary>Número de eventos de tipo <c>stroke</c>. Es lo que se muestra como «trazos».</summary>
    public int StrokeCount { get; set; }

    /// <summary>Número total de eventos guardados (incluye <c>clear</c>).</summary>
    public int EventCount { get; set; }

    /// <summary>
    /// Log completo serializado (`[{ seq, type, authorUid, data }]`). Se guarda tal
    /// como lo envía el cliente después de validar orden, autoría y tamaño.
    /// </summary>
    public string EventsJson { get; set; } = "[]";

    /// <summary>Usuario que disparó el cierre (participante autenticado).</summary>
    public Guid ClosedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Reservation Reservation { get; set; } = null!;
}
