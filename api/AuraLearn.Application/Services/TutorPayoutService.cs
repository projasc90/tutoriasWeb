using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>Validador de la creación de un giro al tutor.</summary>
public class CreateTutorPayoutValidator : AbstractValidator<CreateTutorPayoutRequest>
{
    /// <summary>Tipos aceptados del comprobante (mismos que los documentos de verificación).</summary>
    public static readonly string[] AllowedContentTypes =
        ["application/pdf", "image/jpeg", "image/png"];

    /// <summary>Tope por archivo, espejo de la whitelist del blob del frontend.</summary>
    public const long MaxProofBytes = 5 * 1024 * 1024;

    public CreateTutorPayoutValidator()
    {
        RuleFor(r => r.ReservationIds)
            .NotNull()
            .Must(ids => ids is { Count: >= 1 })
            .WithMessage("Selecciona al menos una sesión.")
            .Must(ids => ids!.Count <= 200)
            .WithMessage("Máximo 200 sesiones por giro.");

        RuleFor(r => r.ConfirmationNumber)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(64);

        RuleFor(r => r.AmountCrc).GreaterThan(0);

        RuleFor(r => r.Phone).MaximumLength(20).When(r => r.Phone is not null);
        RuleFor(r => r.Notes).MaximumLength(500).When(r => r.Notes is not null);

        RuleFor(r => r.Comprobante).NotNull().WithMessage("Adjunta el comprobante del SINPE.");
        When(r => r.Comprobante is not null, () =>
        {
            RuleFor(r => r.Comprobante!.StoragePath).NotEmpty().MaximumLength(500);
            RuleFor(r => r.Comprobante!.FileName).NotEmpty().MaximumLength(255);
            RuleFor(r => r.Comprobante!.ContentType).Must(AllowedContentTypes.Contains)
                .WithMessage("Formato no permitido: usa PDF, JPG o PNG.");
            RuleFor(r => r.Comprobante!.SizeBytes)
                .GreaterThan(0)
                .LessThanOrEqualTo(MaxProofBytes)
                .WithMessage("El comprobante supera 5 MB.");
        });
    }
}

/// <summary>
/// Metadatos del comprobante de un giro, ya resueltos para la descarga.
/// </summary>
public record PayoutProofInfo(string StoragePath, string ContentType, string FileName);

/// <summary>Resultado tipado de la creación de un giro al tutor.</summary>
public record CreateTutorPayoutResult(
    TutorPayoutBatchDto? Value = null,
    bool IsInvalid = false,
    string? ErrorCode = null,
    int? ExpectedAmountCrc = null)
{
    public static CreateTutorPayoutResult Ok(TutorPayoutBatchDto value) => new(Value: value);
    public static CreateTutorPayoutResult Invalid(string errorCode, int? expectedAmountCrc = null) =>
        new(IsInvalid: true, ErrorCode: errorCode, ExpectedAmountCrc: expectedAmountCrc);
}

/// <summary>
/// Caso de uso: liquidación de sesiones completadas al tutor por SINPE.
///
/// Reglas (skills SINPE + slots-reservations):
/// <list type="bullet">
///   <item>El monto sale del <b>ledger</b>, nunca del precio de la reserva.</item>
///   <item>Una sesión solo se liquida una vez (índice único en BD).</item>
///   <item>El número de confirmación es la clave de idempotencia del giro.</item>
///   <item>El comprobante se valida contra los metadatos reales del storage.</item>
///   <item>Lote + sesiones + débito del monedero van en una transacción.</item>
/// </list>
/// </summary>
public class TutorPayoutService(
    ITutorPayoutRepository payouts,
    IWalletRepository wallet,
    IFileStorage storage,
    CreateTutorPayoutValidator validator)
{
    /// <summary>Sesiones completadas con crédito pendiente (filtrables por tutor).</summary>
    public async Task<IReadOnlyList<PendingTutorPayoutDto>> GetPendingAsync(
        Guid? tutorId, CancellationToken ct)
    {
        var rows = await payouts.GetPendingAsync(tutorId, null, ct);
        return rows
            .Select(r => new PendingTutorPayoutDto(
                r.ReservationId, r.TutorId, r.TutorUserId, r.TutorName,
                r.StudentId, r.StudentName, r.StartAt, r.EndAt, r.AmountCrc)
            {
                TutorPhone = r.TutorPhone,
            })
            .ToList();
    }

    /// <summary>Historial de giros (todos, o los de un tutor concreto).</summary>
    public async Task<IReadOnlyList<TutorPayoutBatchDto>> GetHistoryAsync(
        Guid? tutorId, CancellationToken ct)
    {
        var rows = await payouts.GetHistoryAsync(tutorId, ct);
        return rows.Select(ToSummaryDto).ToList();
    }

    /// <summary>Detalle de un giro con sus sesiones (null si no existe).</summary>
    public async Task<TutorPayoutBatchDetailDto?> GetDetailAsync(Guid batchId, CancellationToken ct)
    {
        var detail = await payouts.GetBatchAsync(batchId, ct);
        if (detail is null) return null;

        return new TutorPayoutBatchDetailDto(
            ToDto(detail.Batch, detail.TutorName, detail.Items.Count),
            detail.Items
                .Select(i => new TutorPayoutItemDto(i.ReservationId, i.StudentName, i.StartAt, i.AmountCrc))
                .ToList());
    }

    /// <summary>
    /// Crea el giro. Pasos: validar payload → recalcular total desde el ledger →
    /// verificar no liquidado/no duplicado → validar comprobante en el storage →
    /// insertar lote + sesiones + débito en una transacción.
    /// </summary>
    /// <param name="request">Sesiones, comprobante y datos del SINPE.</param>
    /// <param name="adminUserId">Admin que registra el giro (auditoría).</param>
    /// <param name="ct">Cancelación.</param>
    public async Task<CreateTutorPayoutResult> CreateAsync(
        CreateTutorPayoutRequest request, Guid adminUserId, CancellationToken ct)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            var property = validation.Errors[0].PropertyName;
            return CreateTutorPayoutResult.Invalid(
                property.StartsWith(nameof(CreateTutorPayoutRequest.Comprobante), StringComparison.Ordinal)
                    ? TutorPayoutErrors.ProofInvalid
                    : TutorPayoutErrors.EmptySelection);
        }

        var reservationIds = request.ReservationIds.Distinct().ToList();

        // 1) ¿Alguna ya liquidada? Se pregunta antes de calcular para dar el 422 claro.
        var alreadySettled = await payouts.GetAlreadySettledReservationIdsAsync(reservationIds, ct);
        if (alreadySettled.Count > 0)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.AlreadySettled);

        // 2) Total desde el ledger: solo cuentan las sesiones con crédito pendiente.
        var pending = await payouts.GetPendingAsync(null, null, ct);
        var selected = pending.Where(p => reservationIds.Contains(p.ReservationId)).ToList();

        if (selected.Count != reservationIds.Count)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.ReservationNotPayoutable);

        var tutorIds = selected.Select(s => s.TutorId).Distinct().ToList();
        if (tutorIds.Count != 1)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.MixedTutors);

        var tutorUserId = selected[0].TutorUserId;
        if (tutorUserId == Guid.Empty)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.TutorWithoutUser);

        var total = selected.Sum(s => s.AmountCrc);
        if (total <= 0)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.EmptySelection);

        // El monto del comprobante debe coincidir con lo calculado: evita giros
        // parciales o de más por un dedazo al transcribir el SINPE.
        if (request.AmountCrc != total)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.AmountMismatch, total);

        var confirmation = request.ConfirmationNumber.Trim();
        if (await payouts.ConfirmationExistsAsync(confirmation, ct))
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.ConfirmationReused);

        // 3) El comprobante debe existir en el storage con el tipo y tamaño reales.
        var proof = request.Comprobante!;
        var info = await storage.GetInfoAsync(proof.StoragePath, ct);
        if (info is null
            || !CreateTutorPayoutValidator.AllowedContentTypes.Contains(info.ContentType)
            || info.SizeBytes <= 0
            || info.SizeBytes > CreateTutorPayoutValidator.MaxProofBytes)
        {
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.ProofInvalid);
        }

        // 4) El saldo debe cubrir el giro. Con datos sanos siempre alcanza (los
        // créditos pendientes suman al menos el total), pero si alguien usó el
        // saldo del tutor para otra cosa, se detiene en lugar de dejar saldo negativo.
        var balance = await wallet.GetBalanceAsync(tutorUserId, ct);
        if (balance < total)
            return CreateTutorPayoutResult.Invalid(TutorPayoutErrors.InsufficientBalance);

        var batch = new TutorPayoutBatch
        {
            Id = Guid.NewGuid(),
            TutorId = tutorIds[0],
            TutorUserId = tutorUserId,
            TotalCrc = total,
            ConfirmationNumber = confirmation,
            AmountCrc = request.AmountCrc,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            ComprobanteStoragePath = proof.StoragePath,
            ComprobanteFileName = proof.FileName,
            ComprobanteContentType = info.ContentType,
            ComprobanteSizeBytes = info.SizeBytes,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedByUserId = adminUserId,
            CreatedAt = DateTime.UtcNow,
        };

        var items = selected
            .Select(s => new TutorPayoutItem
            {
                Id = Guid.NewGuid(),
                BatchId = batch.Id,
                ReservationId = s.ReservationId,
                AmountCrc = s.AmountCrc,
            })
            .ToList();

        await payouts.CreateBatchAsync(batch, items, tutorUserId, total, ct);

        return CreateTutorPayoutResult.Ok(ToDto(batch, selected[0].TutorName, items.Count));
    }

    /// <summary>
    /// Metadatos del comprobante de un giro para servirlo como descarga
    /// (null si el giro no existe o no tiene adjunto).
    /// </summary>
    public async Task<PayoutProofInfo?> GetComprobanteAsync(Guid batchId, CancellationToken ct)
    {
        var detail = await payouts.GetBatchAsync(batchId, ct);
        if (detail?.Batch.ComprobanteStoragePath is null) return null;
        return new PayoutProofInfo(
            detail.Batch.ComprobanteStoragePath,
            detail.Batch.ComprobanteContentType ?? "application/octet-stream",
            detail.Batch.ComprobanteFileName ?? "comprobante");
    }

    /// <summary>
    /// Comprobante de un giro <b>limitado a su dueño</b>: el tutor autenticado solo
    /// puede descargar los comprobantes de sus propias liquidaciones.
    ///
    /// Devuelve null tanto si el lote no existe como si pertenece a otro tutor: el
    /// llamador debe responder 404 en ambos casos, para no revelar si un id ajeno
    /// existe. No se reutiliza <see cref="GetComprobanteAsync"/> porque ese método
    /// es para el Admin y no filtra por dueño.
    /// </summary>
    /// <param name="batchId">Lote solicitado.</param>
    /// <param name="tutorUserId">Usuario del JWT (dueño del monedero del tutor).</param>
    public async Task<PayoutProofInfo?> GetComprobanteForUserAsync(
        Guid batchId, Guid tutorUserId, CancellationToken ct)
    {
        var detail = await payouts.GetBatchAsync(batchId, ct);
        if (detail is null) return null;
        if (detail.Batch.TutorUserId != tutorUserId) return null;
        if (detail.Batch.ComprobanteStoragePath is null) return null;

        return new PayoutProofInfo(
            detail.Batch.ComprobanteStoragePath,
            detail.Batch.ComprobanteContentType ?? "application/octet-stream",
            detail.Batch.ComprobanteFileName ?? "comprobante");
    }

    /// <summary>
    /// Ganancias del tutor autenticado: pendiente de girar, total girado, saldo y
    /// sus giros. Cierra el P1 «el tutor no ve sus ingresos».
    /// </summary>
    public async Task<TutorEarningsDto?> GetForTutorUserAsync(Guid tutorUserId, CancellationToken ct)
    {
        var pending = await payouts.GetPendingAsync(null, tutorUserId, ct);
        var mine = pending.ToList();

        var history = await payouts.GetHistoryForUserAsync(tutorUserId, ct);
        var balance = await wallet.GetBalanceAsync(tutorUserId, ct);

        return new TutorEarningsDto(
            PendingCrc: mine.Sum(p => p.AmountCrc),
            SettledCrc: history.Sum(h => h.TotalCrc),
            BalanceCrc: balance,
            Payouts: history.Select(ToSummaryDto).ToList());
    }

    private static TutorPayoutBatchDto ToDto(
        TutorPayoutBatch batch, string tutorName, int sessionCount) => new(
        batch.Id,
        batch.TutorId,
        tutorName,
        batch.TotalCrc,
        batch.ConfirmationNumber,
        batch.AmountCrc,
        batch.Phone,
        sessionCount,
        batch.ComprobanteStoragePath is not null,
        batch.Notes,
        batch.CreatedAt);

    private static TutorPayoutBatchDto ToSummaryDto(TutorPayoutBatchSummary summary) => new(
        summary.Id,
        summary.TutorId,
        summary.TutorName,
        summary.TotalCrc,
        summary.ConfirmationNumber,
        summary.TotalCrc,
        null,
        summary.SessionCount,
        summary.HasComprobante,
        null,
        summary.CreatedAt);
}
