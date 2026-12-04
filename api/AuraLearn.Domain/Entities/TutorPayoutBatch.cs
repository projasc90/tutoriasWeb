namespace AuraLearn.Domain.Entities;

/// <summary>
/// Liquidación (giro) de uno o varios pagos de sesiones completadas a un tutor,
/// por SINPE Móvil. Guarda el comprobante de la transferencia y agrupa las
/// sesiones incluidas; el débito del monedero del tutor se registra como un
/// <see cref="WalletEntry"/> con <c>PayoutBatchId</c> apuntando a este lote.
///
/// Regla de negocio: el total NUNCA se recalcula desde <c>Reservation.PriceCrc</c>.
/// Se suma lo que ya está en el ledger del tutor, porque un cambio posterior de
/// tarifa no debe alterar liquidaciones ya devengadas.
/// </summary>
public class TutorPayoutBatch
{
    public Guid Id { get; set; }

    /// <summary>Perfil del tutor que recibe el giro.</summary>
    public Guid TutorId { get; set; }

    /// <summary>Usuario dueño del monedero que se debita (el tutor del Slot).</summary>
    public Guid TutorUserId { get; set; }

    /// <summary>Suma de los importes de las sesiones incluidas (CRC).</summary>
    public int TotalCrc { get; set; }

    /// <summary>
    /// Número de confirmación del SINPE. Es la clave de idempotencia del giro:
    /// índice único, para que un reintento no pague dos veces.
    /// </summary>
    public string ConfirmationNumber { get; set; } = "";

    /// <summary>Monto declarado en el comprobante (debe coincidir con <see cref="TotalCrc"/>).</summary>
    public int AmountCrc { get; set; }

    /// <summary>Teléfono del comprobante (emisor/receptor del giro).</summary>
    public string? Phone { get; set; }

    /// <summary>Ruta de storage del comprobante adjunto (imagen o PDF).</summary>
    public string? ComprobanteStoragePath { get; set; }

    public string? ComprobanteFileName { get; set; }

    public string? ComprobanteContentType { get; set; }

    public long? ComprobanteSizeBytes { get; set; }

    /// <summary>Nota libre del Admin (auditoría funcional del giro).</summary>
    public string? Notes { get; set; }

    /// <summary>Admin que registró el giro.</summary>
    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Sesión incluida en una liquidación. Una reserva solo puede liquidarse una vez
/// (índice único sobre <see cref="ReservationId"/>).
/// </summary>
public class TutorPayoutItem
{
    public Guid Id { get; set; }

    public Guid BatchId { get; set; }

    public Guid ReservationId { get; set; }

    /// <summary>Importe acreditado por esta sesión (el neto del ledger, con comisión aplicada).</summary>
    public int AmountCrc { get; set; }

    public TutorPayoutBatch Batch { get; set; } = null!;
}
