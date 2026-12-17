using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Services;

/// <summary>
/// Servicio de reservas: crear, acreditar comprobante, cancelar, consultar.
/// Reglas de negocio centralizadas aquí (incluida la máquina de estados).
/// Las reglas configurables por el Admin (anticipación de cancelación y ventana
/// de pago SINPE) se leen de booking_rules con fallback a BookingRulesDefaults.
/// TDD: cada invariante = test primero (ver ReservationServiceTests).
/// </summary>
public class ReservationService(
    IReservationRepository reservations,
    ISlotRepository slots,
    IWalletRepository wallet,
    SinpeConfig sinpe,
    SinpeComprobanteValidator comprobanteValidator,
    IBookingRulesRepository bookingRules,
    ReservationMeetCoordinator meetCoordinator,
    IFileStorage storage,
    ISinpeAccountRepository sinpeAccounts)
{
    /// <summary>
    /// Tipo de archivo admitido como comprobante (imagen o PDF).
    /// </summary>
    private static readonly string[] AllowedProofContentTypes =
        ["application/pdf", "image/jpeg", "image/png"];

    /// <summary>Tope por archivo del comprobante (5 MB), espejo del cliente.</summary>
    private const long MaxProofBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Cuenta SINPE que se publica al estudiante: la configura el Admin en BD.
    /// Si la fila no existe (BD recién migrada), se usa el número de arranque
    /// (<c>Sinpe__ReceptorPhone</c>, validado en el fail-fast) y los valores por
    /// defecto del titular y del motivo.
    /// </summary>
    private async Task<(string Phone, string? Name, string? Reason)> ResolveSinpeAsync(
        CancellationToken ct)
    {
        var account = await sinpeAccounts.GetAsync(ct);
        return account is null
            ? (sinpe.ReceptorPhone, SinpeAccountDefaults.ReceptorName, SinpeAccountDefaults.PaymentReason)
            : (account.ReceptorPhone, account.ReceptorName, account.PaymentReason);
    }

    /// <summary>
    /// Crea una reserva idempotente. Reintentos del cliente con la misma idempotencyKey
    /// devuelven la reserva existente (200, no 201).
    /// El guardián real contra doble-booking es el índice único parcial en BD.
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> CreateAsync(
        Guid studentId, CreateReservationRequest request, CancellationToken ct)
    {
        // 1. Idempotencia por clave del request
        var existing = await reservations.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
        if (existing is not null)
            return ReservationResult<ReservationDto>.Found(ToDto(existing, "", DateTime.MinValue, DateTime.MinValue));

        // Ventana de pago SINPE y comisión fija definidas por el Admin (default 60 min / sin cargo)
        var rules = await bookingRules.GetAsync(ct);
        var paymentWindow = TimeSpan.FromMinutes(
            rules?.PaymentWindowMinutes ?? BookingRulesDefaults.PaymentWindowMinutes);
        var platformFee = rules?.PlatformFeeCrc ?? 0;

        // 2. El slot debe existir (incluye el Tutor para el precio)
        var slot = await slots.GetByIdAsync(request.SlotId, ct);
        if (slot is null)
            return ReservationResult<ReservationDto>.NotFound();

        // 3. ¿Ya tiene una reserva activa? (índice único parcial — el guardián real de BD)
        // Expiración perezosa: una PendingPayment sin comprobante ya vencida pasa a
        // Expired (persistido, libera el índice parcial) y el slot vuelve a ser reservable.
        var active = await reservations.GetActiveBySlotAsync(request.SlotId, ct);
        if (active is not null && await TryExpireIfDueAsync(active, ct))
            active = null;
        if (active is not null)
            return ReservationResult<ReservationDto>.Conflict();

        // 4. ¿El slot es en el futuro?
        if (slot.StartAt <= DateTime.UtcNow)
            return ReservationResult<ReservationDto>.Invalid();

        // 5. ¿El estudiante no es el tutor?
        if (slot.TutorId == studentId)
            return ReservationResult<ReservationDto>.Invalid();

        // La materia debe ser una de las que imparte el tutor (misma regla que el
        // bloque de horas consecutivas).
        var subject = request.Subject?.Trim() ?? "";
        if (subject.Length == 0 || subject.Length > 100)
            return ReservationResult<ReservationDto>.Invalid();

        var tutorSubjects = slot.Tutor.Subjects ?? [];
        if (!tutorSubjects.Any(s => string.Equals(s, subject, StringComparison.OrdinalIgnoreCase)))
            return ReservationResult<ReservationDto>.Invalid();

        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            SlotId = request.SlotId,
            StudentId = studentId,
            Status = ReservationStatus.PendingPayment,
            PriceCrc = slot.Tutor.PriceCrc,
            PlatformFeeCrc = platformFee,
            IdempotencyKey = request.IdempotencyKey,
            Subject = subject,
            ExpiresAt = DateTime.UtcNow.Add(paymentWindow),
            CreatedAt = DateTime.UtcNow,
        };

        // La reserva se persiste primero: el débito registra un WalletEntry con FK
        // a reservations. Si el saldo no alcanza, la reserva queda en flujo SINPE.
        await reservations.AddAsync(reservation, ct);

        if (request.UseWalletBalance &&
            await wallet.TryDebitAsync(
                studentId, reservation.PriceCrc + reservation.PlatformFeeCrc, reservation.Id, ct))
        {
            reservation.Status = ReservationStatus.Confirmed;
            reservation.ConfirmedAt = DateTime.UtcNow;
            await reservations.UpdateAsync(reservation, ct);

            // Canal de sesión (ADR-017): best-effort, nunca tumba la confirmación.
            // Se pasa el slot ya resuelto porque la navegación aún no está cargada.
            await meetCoordinator.TryEnsureAsync(reservation, ct, slot);
        }

        if (reservation.Status == ReservationStatus.Confirmed)
        {
            // Pagado con saldo: sin comprobante ni cola del Admin
            var dtoConfirmado = ToDto(reservation, slot.Tutor.Name, slot.StartAt, slot.EndAt);
            return ReservationResult<ReservationDto>.Created(dtoConfirmado);
        }

        var account = await ResolveSinpeAsync(ct);
        var paymentInfo = new PaymentInfoDto(
            ReceptorPhone: account.Phone,
            AmountCrc: reservation.PriceCrc + reservation.PlatformFeeCrc,
            Currency: "CRC",
            ExpiresAt: reservation.ExpiresAt)
        {
            ReceptorName = account.Name,
            PaymentReason = account.Reason,
        };

        var dto = ToDto(reservation, slot.Tutor.Name, slot.StartAt, slot.EndAt, paymentInfo);
        return ReservationResult<ReservationDto>.Created(dto);
    }

    /// <summary>
    /// Crea un bloque de sesiones <b>continuas</b> del mismo tutor pagadas con un
    /// solo comprobante (ADR-021).
    ///
    /// Reglas: 1..<see cref="BookingBlockLimits.MaxSessions"/> slots, mismo tutor y
    /// horas encadenadas (<c>EndAt[i] == StartAt[i+1]</c>). Todo va en una
    /// transacción: si una hora está tomada, no se persiste ninguna.
    /// </summary>
    /// <param name="studentId">Estudiante autenticado.</param>
    /// <param name="request">Slots, clave de idempotencia y pago con monedero.</param>
    public async Task<ReservationResult<ReservationDto>> CreateBlockAsync(
        Guid studentId, CreateBookingBlockRequest request, CancellationToken ct)
    {
        // 1. Idempotencia: un reintento devuelve el bloque existente (200).
        var replay = await reservations.GetByBookingGroupKeyAsync(request.IdempotencyKey, ct);
        if (replay is not null)
            return ReservationResult<ReservationDto>.Found(
                ToDto(replay, replay.Slot?.Tutor?.Name ?? "",
                    replay.Slot?.StartAt ?? DateTime.MinValue,
                    replay.Slot?.EndAt ?? DateTime.MinValue));

        var requestedIds = request.SlotIds?.Distinct().ToList() ?? [];
        if (requestedIds.Count < 1 || requestedIds.Count > BookingBlockLimits.MaxSessions)
            return ReservationResult<ReservationDto>.Invalid();

        // La clave de idempotencia va a una columna varchar(100): se valida aquí
        // para responder 422 en vez de dejar que Postgres rechace el INSERT con
        // un 500 (22001 value too long).
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey)
            || request.IdempotencyKey.Length > BookingBlockLimits.MaxIdempotencyKeyLength)
        {
            return ReservationResult<ReservationDto>.Invalid();
        }

        // 2. Resolver slots y ordenarlos por hora.
        var loaded = new List<Slot>();
        foreach (var slotId in requestedIds)
        {
            var slot = await slots.GetByIdAsync(slotId, ct);
            if (slot is null) return ReservationResult<ReservationDto>.NotFound();
            loaded.Add(slot);
        }
        var ordered = loaded.OrderBy(s => s.StartAt).ToList();

        // 3. Mismo tutor: un bloque es una sola sesión de tutoría extendida.
        if (ordered.Select(s => s.TutorId).Distinct().Count() != 1)
            return ReservationResult<ReservationDto>.Invalid();

        // 4. La materia debe ser una de las que imparte el tutor: se guarda en la
        //    reserva para que el tutor sepa qué preparar.
        var subject = request.Subject?.Trim() ?? "";
        if (subject.Length == 0 || subject.Length > 100)
            return ReservationResult<ReservationDto>.Invalid();

        var tutorSubjects = ordered[0].Tutor.Subjects ?? [];
        if (!tutorSubjects.Any(s => string.Equals(s, subject, StringComparison.OrdinalIgnoreCase)))
            return ReservationResult<ReservationDto>.Invalid();

        // 5. Consecutividad: sin huecos ni solapes.
        for (var i = 0; i < ordered.Count - 1; i++)
        {
            if (ordered[i].EndAt != ordered[i + 1].StartAt)
                return ReservationResult<ReservationDto>.Invalid();
        }

        // 5. Todas las horas futuras (un bloque no puede empezar en el pasado).
        var now = DateTime.UtcNow;
        if (ordered[0].StartAt <= now)
            return ReservationResult<ReservationDto>.Invalid();

        var tutorUserId = ordered[0].Tutor.UserId;
        if (tutorUserId == studentId)
            return ReservationResult<ReservationDto>.Invalid();

        // 6. Expiración perezosa de las horas que pudieran estar ocupadas, para no
        //    rechazar un bloque por una reserva que ya debía haber expirado.
        foreach (var slot in ordered)
        {
            var active = await reservations.GetActiveBySlotAsync(slot.Id, ct);
            if (active is not null && await TryExpireIfDueAsync(active, ct))
                active = null;
            if (active is not null)
                return ReservationResult<ReservationDto>.Conflict();
        }

        var rules = await bookingRules.GetAsync(ct);
        var paymentWindow = TimeSpan.FromMinutes(
            rules?.PaymentWindowMinutes ?? BookingRulesDefaults.PaymentWindowMinutes);
        var platformFee = rules?.PlatformFeeCrc ?? 0;

        var groupId = Guid.NewGuid();
        var groupReservations = ordered.Select(slot => new Reservation
        {
            Id = Guid.NewGuid(),
            SlotId = slot.Id,
            StudentId = studentId,
            Status = ReservationStatus.PendingPayment,
            PriceCrc = slot.Tutor.PriceCrc,
            IdempotencyKey = request.IdempotencyKey,
            BookingGroupId = groupId,
            Subject = subject,
            ExpiresAt = now.Add(paymentWindow),
            CreatedAt = now,
        }).ToList();

        // El cargo fijo es por compra, no por sesión: va en la primera reserva del
        // grupo (las demás en 0) y los totales suman ambos campos, así el resto del
        // código sigue sumando filas sin casos especiales.
        groupReservations[0].PlatformFeeCrc = platformFee;

        var total = groupReservations.Sum(r => r.PriceCrc + r.PlatformFeeCrc);

        // 7 + 8. Persistencia atómica con cobro opcional: el índice único parcial
        // decide si hay conflicto y el débito ocurre con el reservation_id ya insertado
        // (la FK a reservations es Restrict). Si el saldo no alcanza, se revierte todo
        // y el bloque cae al flujo SINPE: nunca queda un bloque a medio pagar.
        //
        // Antes se debitaba ANTES del insert con un reservation_id inexistente: la FK
        // lo rechazaba y el usuario veía un 500 (lo enmascaraba el fallo de la
        // execution strategy).
        var paidWithWallet = false;
        var persisted = await reservations.TryAddBlockAsync(
            groupReservations,
            ct,
            afterInsert: async strategyCt =>
            {
                if (!request.UseWalletBalance || total <= 0) return false;

                // Sin saldo suficiente el bloque sigue por SINPE: no se confirma.
                paidWithWallet = await wallet.TryDebitInCurrentTransactionAsync(
                    studentId, total, groupReservations[0].Id, strategyCt);
                if (!paidWithWallet) return false;

                // Confirmar dentro de la misma transacción: el bloque pagado con saldo
                // no puede quedar PendingPayment si el insert ya se confirmó.
                foreach (var r in groupReservations)
                {
                    r.Status = ReservationStatus.Confirmed;
                    r.ConfirmedAt = now;
                }
                return true;
            });

        // false = la BD rechazó el insert (índice único parcial): una hora ya estaba
        // tomada y no se persistió nada.
        if (!persisted)
            return ReservationResult<ReservationDto>.Conflict();

        // 9. Meet por cada sesión confirmada (best-effort, nunca tumba la reserva).
        if (paidWithWallet)
        {
            foreach (var r in groupReservations)
            {
                var slot = ordered.First(s => s.Id == r.SlotId);
                await meetCoordinator.TryEnsureAsync(r, ct, slot);
            }
        }

        var first = ordered[0];
        var groupDto = new BookingGroupDto(
            groupId,
            groupReservations.Select(r => r.Id).ToList(),
            first.StartAt,
            ordered[^1].EndAt,
            ordered.Count,
            total)
        {
            PlatformFeeCrc = platformFee,
        };

        if (paidWithWallet)
        {
            var paidDto = ToDto(groupReservations[0], first.Tutor.Name, first.StartAt, first.EndAt)
                with { Group = groupDto };
            return ReservationResult<ReservationDto>.Created(paidDto);
        }

        var account = await ResolveSinpeAsync(ct);
        var paymentInfo = new PaymentInfoDto(
            ReceptorPhone: account.Phone,
            AmountCrc: total,
            Currency: "CRC",
            ExpiresAt: groupReservations[0].ExpiresAt)
        {
            ReceptorName = account.Name,
            PaymentReason = account.Reason,
        };

        var dto = ToDto(groupReservations[0], first.Tutor.Name, first.StartAt, first.EndAt, paymentInfo)
            with { Group = groupDto };
        return ReservationResult<ReservationDto>.Created(dto);
    }

    /// <summary>
    /// El estudiante sube un comprobante SINPE. Se valida monto/receptor/ventana
    /// automáticamente; la aprobación/rechazo lo decide el Admin después (cola de pagos).
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> SubmitComprobanteAsync(
        Guid reservationId, SubmitComprobanteRequest request, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (await TryExpireIfDueAsync(reservation, ct))
            return ReservationResult<ReservationDto>.Found(ToDto(reservation, "", DateTime.MinValue, DateTime.MinValue));

        if (!ReservationStateMachine.CanSubmitComprobante(reservation.Status))
            return ReservationResult<ReservationDto>.Conflict();

        // En un bloque el comprobante cubre el TOTAL de sus sesiones; el monto
        // esperado deja de ser el precio de esta reserva concreta.
        var groupSessions = reservation.BookingGroupId is { } gid
            ? await reservations.GetByBookingGroupAsync(gid, ct)
            : null;
        var expectedAmount = groupSessions is { Count: > 0 }
            ? groupSessions.Sum(r => r.PriceCrc + r.PlatformFeeCrc)
            : reservation.PriceCrc + reservation.PlatformFeeCrc;

        // El número de referencia es opcional (la evidencia es el archivo): vacío
        // o solo espacios equivale a «sin número» y no participa en la idempotencia.
        var confirmationNumber = string.IsNullOrWhiteSpace(request.ConfirmationNumber)
            ? null
            : request.ConfirmationNumber.Trim();

        // ¿Comprobante ya usado en otro pago? (idempotencia del nº de confirmación)
        //
        // Ojo con los bloques: el nº se escribe en TODAS las reservas del grupo, así
        // que al reenviar solo cambia el id encontrado, no el pago. Se considera
        // «el mismo pago» únicamente cuando **ambos** comparten un `booking_group_id`
        // no nulo e igual: dos reservas sueltas (group = null) son pagos distintos.
        if (confirmationNumber is not null)
        {
            var existingByConf = await reservations.GetByConfirmationNumberAsync(confirmationNumber, ct);
            if (existingByConf is not null && existingByConf.Id != reservationId)
            {
                var sameGroup = reservation.BookingGroupId is { } mine
                              && existingByConf.BookingGroupId == mine;

                if (!sameGroup)
                    return ReservationResult<ReservationDto>.Conflict();
            }
        }

        // Validación automática del comprobante
        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);
        var account = await ResolveSinpeAsync(ct);
        var dto = new SinpeComprobanteDto(
            ConfirmationNumber: confirmationNumber,
            AmountCrc: request.AmountCrc,
            ReceptorPhone: account.Phone,
            ReservationPhone: account.Phone,
            WindowStart: reservation.CreatedAt,
            WindowEnd: reservation.ExpiresAt,
            PriceCrc: expectedAmount,
            ComprobanteSubmittedAt: DateTime.UtcNow,
            Phone: request.Phone);

        var validation = comprobanteValidator.Validate(dto);
        if (!validation.IsValid)
            return ReservationResult<ReservationDto>.Invalid();

        // El comprobante en archivo es OBLIGATORIO: el nº de referencia solo no
        // prueba el pago (ADR-014 + ADR-019: la evidencia es el archivo).
        var proof = request.Comprobante;
        if (proof is null)
            return ReservationResult<ReservationDto>.Invalid();

        var info = await storage.GetInfoAsync(proof.StoragePath, ct);
        if (info is null
            || !AllowedProofContentTypes.Contains(info.ContentType)
            || info.SizeBytes <= 0
            || info.SizeBytes > MaxProofBytes)
        {
            return ReservationResult<ReservationDto>.Invalid();
        }

        // El archivo debe colgarse del propio estudiante: sin esto, podría
        // «adoptar» el comprobante de otro (mismo patrón que los documentos).
        if (!proof.StoragePath.StartsWith($"{reservation.StudentId:N}/comprobante/",
                StringComparison.OrdinalIgnoreCase))
        {
            return ReservationResult<ReservationDto>.Invalid();
        }

        // Un bloque comparte un único comprobante por el TOTAL de sus sesiones:
        // se escribe en todas en una sola transacción para que no quede a medias.
        if (reservation.BookingGroupId is { } groupId)
        {
            var group = await reservations.MutateGroupAsync(groupId, g =>
            {
                foreach (var r in g)
                {
                    r.ConfirmationNumber = confirmationNumber;
                    r.ComprobanteAmountCrc = request.AmountCrc;
                    r.ComprobantePhone = request.Phone;
                    r.ComprobanteSubmittedAt = DateTime.UtcNow;
                    r.ComprobanteStoragePath = proof.StoragePath;
                    r.ComprobanteFileName = proof.FileName;
                    r.ComprobanteContentType = info.ContentType;
                    r.ComprobanteSizeBytes = info.SizeBytes;
                }
            }, ct);

            // Lista vacía = la BD rechazó la escritura (constraint). Se responde
            // conflicto en vez de dejar escapar una excepción como 500.
            if (group.Count == 0)
                return ReservationResult<ReservationDto>.Conflict();

            var head = group.FirstOrDefault(x => x.Id == reservationId) ?? group[0];
            return ReservationResult<ReservationDto>.Found(
                ToDto(head, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue,
                    slot?.EndAt ?? DateTime.MinValue));
        }

        reservation.ConfirmationNumber = confirmationNumber;
        reservation.ComprobanteAmountCrc = request.AmountCrc;
        reservation.ComprobantePhone = request.Phone;
        reservation.ComprobanteSubmittedAt = DateTime.UtcNow;
        reservation.ComprobanteStoragePath = proof.StoragePath;
        reservation.ComprobanteFileName = proof.FileName;
        reservation.ComprobanteContentType = info.ContentType;
        reservation.ComprobanteSizeBytes = info.SizeBytes;

        await reservations.UpdateAsync(reservation, ct);

        return ReservationResult<ReservationDto>.Found(
            ToDto(reservation, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue));
    }

    /// <summary>
    /// El Admin aprueba o rechaza un comprobante. Al aprobar, pasa a Confirmed.
    /// Al rechazar, slot se libera y se guarda el motivo.
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> DecideAsync(
        Guid reservationId, string decision, string? reason, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (!ReservationStateMachine.CanDecide(reservation.Status))
            return ReservationResult<ReservationDto>.Conflict();

        if (decision is not ("approve" or "reject"))
            return ReservationResult<ReservationDto>.Invalid();

        if (decision == "reject" && string.IsNullOrWhiteSpace(reason))
            return ReservationResult<ReservationDto>.Invalid();

        // Un bloque se aprueba o rechaza entero: dejarlo a medias haría que el
        // estudiante pagara sesiones que el Admin no liberó (o al revés).
        if (reservation.BookingGroupId is { } groupId)
        {
            var group = await reservations.MutateGroupAsync(groupId, g =>
            {
                foreach (var r in g)
                {
                    if (!ReservationStateMachine.CanDecide(r.Status)) continue;

                    if (decision == "approve")
                    {
                        r.Status = ReservationStatus.Confirmed;
                        r.ConfirmedAt = DateTime.UtcNow;
                    }
                    else
                    {
                        r.Status = ReservationStatus.Rejected;
                        r.DecisionReason = reason;
                    }
                }
            }, ct);

            // Lista vacía = la BD rechazó la escritura: se responde conflicto en
            // lugar de dejar escapar una excepción como 500.
            if (group.Count == 0)
                return ReservationResult<ReservationDto>.Conflict();

            foreach (var r in group)
            {
                if (decision == "approve")
                    await meetCoordinator.TryEnsureAsync(r, ct);
                else
                    await meetCoordinator.TryDeleteAsync(r, ct);
            }

            var groupHead = group.FirstOrDefault(x => x.Id == reservationId) ?? group[0];
            var headSlot = await slots.GetByIdAsync(groupHead.SlotId, ct);
            return ReservationResult<ReservationDto>.Decided(
                ToDto(groupHead, headSlot?.Tutor.Name ?? "",
                    headSlot?.StartAt ?? DateTime.MinValue,
                    headSlot?.EndAt ?? DateTime.MinValue));
        }

        if (decision == "approve")
        {
            reservation.Status = ReservationStatus.Confirmed;
            reservation.ConfirmedAt = DateTime.UtcNow;

            // Canal de sesión (ADR-017): el evento se crea al confirmar el pago,
            // no al reservar, para no dejar reuniones huérfanas de reservas
            // expiradas o rechazadas.
            await meetCoordinator.TryEnsureAsync(reservation, ct);
        }
        else
        {
            reservation.Status = ReservationStatus.Rejected;
            reservation.DecisionReason = reason;

            // El comprobante se rechaza: si por un reintento ya existía evento, se borra.
            await meetCoordinator.TryDeleteAsync(reservation, ct);
        }

        await reservations.UpdateAsync(reservation, ct);

        var decidedSlot = await slots.GetByIdAsync(reservation.SlotId, ct);
        return ReservationResult<ReservationDto>.Decided(
            ToDto(reservation, decidedSlot?.Tutor.Name ?? "", decidedSlot?.StartAt ?? DateTime.MinValue, decidedSlot?.EndAt ?? DateTime.MinValue));
    }

    /// <summary>
    /// El estudiante cancela su reserva. Si falta al menos la anticipación mínima
    /// definida por el Admin (default 12 h) para la sesión, se acredita el monto
    /// al monedero. Si falta menos, se pierde el pago.
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> CancelAsync(
        Guid reservationId, Guid studentId, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (reservation.StudentId != studentId)
            return ReservationResult<ReservationDto>.Forbidden();

        if (!ReservationStateMachine.CanCancel(reservation.Status))
            return ReservationResult<ReservationDto>.Conflict();

        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);

        // Determinar si hay reembolso: solo si el pago fue confirmado y falta al
        // menos la anticipación definida por el Admin (default 12 h). Una reserva
        // en PendingPayment nunca pagó: cancelarla no genera crédito.
        var notice = TimeSpan.FromHours(
            (await bookingRules.GetAsync(ct))?.CancellationNoticeHours
                ?? BookingRulesDefaults.CancellationNoticeHours);
        var hoursUntilSlot = (slot?.StartAt ?? DateTime.UtcNow) - DateTime.UtcNow;
        var hasReimbursement =
            reservation.Status == ReservationStatus.Confirmed &&
            hoursUntilSlot >= notice;

        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAt = DateTime.UtcNow;

        if (hasReimbursement)
        {
            await wallet.AddAsync(new WalletEntry
            {
                Id = Guid.NewGuid(),
                UserId = studentId,
                AmountCrc = reservation.PriceCrc,
                Reason = WalletEntryReason.CancellationCredit,
                ReservationId = reservationId,
                CreatedAt = DateTime.UtcNow,
            }, ct);
        }

        await reservations.UpdateAsync(reservation, ct);

        // Al cancelar, el evento remoto deja de tener sentido: best-effort.
        await meetCoordinator.TryDeleteAsync(reservation, ct);

        return ReservationResult<ReservationDto>.Decided(
            ToDto(reservation, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue));
    }

    /// <summary>
    /// El tutor dueño cancela una sesión y debe justificarlo. Reglas:
    ///
    /// <list type="bullet">
    ///   <item>Solo el tutor del slot (o un Admin con perfil de tutor) puede hacerlo.</item>
    ///   <item>La justificación es obligatoria: el estudiante tiene derecho a saber
    ///   por qué le cancelaron.</item>
    ///   <item>Una reserva <c>Confirmed</c> cuyo slot ya terminó NO se cancela, se
    ///   <b>completa</b>: cancelarla sería no pagarle al tutor una sesión ya dada.</item>
    ///   <item>Si el estudiante ya había pagado, recupera el monto <b>íntegro</b> sin
    ///   aplicar la ventana de anticipación: la causa es del tutor, no del estudiante.</item>
    ///   <item>En un bloque se cancelan todas sus sesiones (ADR-021: el bloque es una
    ///   sola compra y no debe quedar a medias).</item>
    /// </list>
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> CancelByTutorAsync(
        Guid reservationId, Guid tutorUserId, CancelReservationByTutorRequest request,
        CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        // La propiedad se valida contra el slot, no contra el rol: un Admin sin
        // perfil de tutor no puede cancelar sesiones ajenas (mismo criterio que /complete).
        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);
        if (slot is null || slot.Tutor.UserId != tutorUserId)
            return ReservationResult<ReservationDto>.Forbidden();

        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length < CancelReservationByTutorRequest.MinReasonLength
            || reason.Length > CancelReservationByTutorRequest.MaxReasonLength)
        {
            return ReservationResult<ReservationDto>.Invalid();
        }

        if (!ReservationStateMachine.CanCancelByTutor(reservation.Status))
            return ReservationResult<ReservationDto>.Conflict();

        if (reservation.Status == ReservationStatus.Confirmed && slot.EndAt <= DateTime.UtcNow)
            return ReservationResult<ReservationDto>.Invalid();

        var cancelled = new List<Reservation>();
        var refunds = new List<Reservation>();

        void CancelOne(Reservation r)
        {
            // Solo se reembolsa lo que el estudiante ya pagó: en PendingPayment
            // todavía no salió dinero de su bolsillo.
            if (r.Status == ReservationStatus.Confirmed)
                refunds.Add(r);

            r.Status = ReservationStatus.Cancelled;
            r.CancelledAt = DateTime.UtcNow;
            r.CancellationReason = reason;
            cancelled.Add(r);
        }

        if (reservation.BookingGroupId is { } groupId)
        {
            var group = await reservations.MutateGroupAsync(groupId, g =>
            {
                foreach (var r in g)
                {
                    if (!ReservationStateMachine.CanCancelByTutor(r.Status)) continue;

                    // Una sesión del bloque ya vencida se deja para completar: el
                    // resto sí se cancela, porque el estudiante ya no recibirá el bloque.
                    if (r.Status == ReservationStatus.Confirmed && r.Slot.EndAt <= DateTime.UtcNow)
                        continue;

                    CancelOne(r);
                }
            }, ct);

            // Lista vacía = la BD rechazó la escritura: conflicto en vez de un 500.
            if (group.Count == 0)
                return ReservationResult<ReservationDto>.Conflict();
        }
        else
        {
            CancelOne(reservation);
            await reservations.UpdateAsync(reservation, ct);
        }

        // Reembolso íntegro al estudiante, sin la ventana de 12 h: el que incumplió
        // fue el tutor. El motivo del ledger lo separa del crédito por cancelación
        // propia en la auditoría del monedero.
        foreach (var r in refunds)
        {
            await wallet.AddAsync(new WalletEntry
            {
                Id = Guid.NewGuid(),
                UserId = r.StudentId,
                AmountCrc = r.PriceCrc,
                Reason = WalletEntryReason.TutorCancellationRefund,
                ReservationId = r.Id,
                CreatedAt = DateTime.UtcNow,
            }, ct);
        }

        // El evento remoto deja de tener sentido: best-effort, nunca lanza.
        foreach (var r in cancelled)
            await meetCoordinator.TryDeleteAsync(r, ct);

        return ReservationResult<ReservationDto>.Decided(
            ToDto(reservation, slot.Tutor.Name, slot.StartAt, slot.EndAt));
    }

    /// <summary>
    /// Guarda los temas que el estudiante quiere tratar en la sesión (los escribe
    /// en el checkout y el tutor los ve en su panel junto al nombre del alumno).
    ///
    /// <para>
    /// Es independiente del comprobante: se puede guardar antes o después de
    /// subirlo, y un fallo aquí no debe bloquear el pago. Solo el dueño de la
    /// reserva puede editarlo, y únicamente mientras la sesión siga viva
    /// (PendingPayment, Confirmed o Completed); en un bloque se escribe en todas
    /// sus sesiones para que el tutor no vea el contexto a medias.
    /// </para>
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> UpdateTopicsAsync(
        Guid reservationId, Guid studentId, UpdateReservationTopicsRequest request, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (reservation.StudentId != studentId)
            return ReservationResult<ReservationDto>.Forbidden();

        if (reservation.Status is not (ReservationStatus.PendingPayment
            or ReservationStatus.Confirmed
            or ReservationStatus.Completed))
        {
            return ReservationResult<ReservationDto>.Conflict();
        }

        var topics = request.Topics?.Trim() ?? string.Empty;
        if (topics.Length > UpdateReservationTopicsRequest.MaxTopicsLength)
            return ReservationResult<ReservationDto>.Invalid();

        // Vacío = borrar el texto (el estudiante puede arrepentirse).
        var value = topics.Length == 0 ? null : topics;

        if (reservation.BookingGroupId is { } groupId)
        {
            await reservations.MutateGroupAsync(groupId, group =>
            {
                foreach (var r in group)
                    r.Topics = value;
            }, ct);
        }
        else
        {
            reservation.Topics = value;
            await reservations.UpdateAsync(reservation, ct);
        }

        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);
        return ReservationResult<ReservationDto>.Found(
            ToDto(reservation, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue));
    }

    /// <summary>Reservas del estudiante (para /mis-tutorias).</summary>
    public async Task<IReadOnlyList<ReservationDto>> GetByStudentAsync(
        Guid studentId, CancellationToken ct)
    {
        var all = await reservations.GetByStudentAsync(studentId, ct);
        var result = new List<ReservationDto>();
        foreach (var r in all)
        {
            // Expiración perezosa: barre las vencidas sin comprobante al listar
            await TryExpireIfDueAsync(r, ct);
            var slot = await slots.GetByIdAsync(r.SlotId, ct);
            result.Add(ToDto(r, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue));
        }
        return result;
    }

    /// <summary>Detalle de una reserva para el checkout (polling de estado).</summary>
    public async Task<ReservationResult<ReservationDto>> GetByIdAsync(
        Guid reservationId, Guid requesterId, bool isAdmin, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (!isAdmin && reservation.StudentId != requesterId)
            return ReservationResult<ReservationDto>.Forbidden();

        // Expiración perezosa: puede que la ventana venciera desde la última lectura
        await TryExpireIfDueAsync(reservation, ct);

        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);
        var dto = ToDto(reservation, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue);

        // Checkout de un bloque: el estudiante debe ver todas las sesiones y el
        // monto total que tiene que transferir en un único comprobante.
        if (reservation.BookingGroupId is { } groupId)
        {
            var group = await reservations.GetByBookingGroupAsync(groupId, ct);
            if (group.Count > 0)
            {
                dto = dto with
                {
                    Group = new BookingGroupDto(
                        groupId,
                        group.Select(g => g.Id).ToList(),
                        group[0].Slot.StartAt,
                        group[^1].Slot.EndAt,
                        group.Count,
                        group.Sum(g => g.PriceCrc + g.PlatformFeeCrc))
                    {
                        PlatformFeeCrc = group.Sum(g => g.PlatformFeeCrc),
                    },
                };
            }
        }

        return ReservationResult<ReservationDto>.Found(dto);
    }

    /// <summary>Saldo del monedero del estudiante.</summary>
    public async Task<int> GetWalletBalanceAsync(Guid userId, CancellationToken ct)
        => await wallet.GetBalanceAsync(userId, ct);

    /// <summary>
    /// Reintenta crear el enlace de la sesión (ADR-017) cuando la creación inline
    /// falló al confirmar el pago. Idempotente: si ya existe, devuelve la reserva
    /// tal cual (200), para que la UI solo tenga que refrescar.
    ///
    /// Autorización: Admin o el tutor dueño del slot. Un estudiante no puede
    /// forzar llamadas a Google.
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> EnsureMeetLinkAsync(
        Guid reservationId, Guid requesterId, bool isAdmin, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        var slot = reservation.Slot ?? await slots.GetByIdAsync(reservation.SlotId, ct);
        if (slot is null)
            return ReservationResult<ReservationDto>.Gone();

        if (!isAdmin && slot.Tutor?.UserId != requesterId)
            return ReservationResult<ReservationDto>.Forbidden();

        if (reservation.Status != ReservationStatus.Confirmed)
            return ReservationResult<ReservationDto>.Conflict();

        if (!meetCoordinator.IsConfigured)
            return ReservationResult<ReservationDto>.Unavailable();

        if (string.IsNullOrWhiteSpace(reservation.MeetLink))
        {
            // Best-effort: si Google falla, el diagnóstico queda en MeetSyncError
            // y la reserva se devuelve igual (200) para que la UI reintente.
            await meetCoordinator.TryEnsureAsync(reservation, ct, slot);
        }

        return ReservationResult<ReservationDto>.Found(
            ToDto(reservation, slot.Tutor?.Name ?? "", slot.StartAt, slot.EndAt));
    }

    /// <summary>Reservas de las sesiones que imparte un usuario con rol Tutor.</summary>
    public async Task<IReadOnlyList<ReservationDto>> GetByTutorUserAsync(
        Guid tutorUserId, CancellationToken ct)
    {
        // Las navs (Slot.Tutor, Student) vienen cargadas y con AsNoTracking desde
        // el repositorio: evitar el barrido con slots.GetByIdAsync (tracking
        // duplicado del Tutor en el mismo DbContext).
        var all = await reservations.GetByTutorUserAsync(tutorUserId, ct);
        var result = new List<ReservationDto>();
        foreach (var r in all)
        {
            await TryExpireIfDueAsync(r, ct);
            var slot = r.Slot;
            result.Add(ToDto(r, slot?.Tutor.Name ?? "", slot?.StartAt ?? DateTime.MinValue, slot?.EndAt ?? DateTime.MinValue));
        }
        return result;
    }

    /// <summary>
    /// El tutor dueño de la sesión la marca como concluida. Solo reservas Confirmed
    /// con el slot ya terminado. Al cerrar se liquida el pago retenido al ledger del
    /// tutor con el <b>neto</b> (precio menos comisión de plataforma). La transición
    /// de estado y el crédito van en una sola transacción; el guard de idempotencia
    /// evita acreditar dos veces ante clics concurrentes.
    /// </summary>
    public async Task<ReservationResult<ReservationDto>> CompleteAsync(
        Guid reservationId, Guid tutorUserId, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null)
            return ReservationResult<ReservationDto>.NotFound();

        if (!ReservationStateMachine.CanComplete(reservation.Status))
            return ReservationResult<ReservationDto>.Conflict();

        var slot = await slots.GetByIdAsync(reservation.SlotId, ct);
        if (slot is null || slot.Tutor.UserId != tutorUserId)
            return ReservationResult<ReservationDto>.Forbidden();

        if (slot.EndAt > DateTime.UtcNow)
            return ReservationResult<ReservationDto>.Invalid();

        // Comisión de la plataforma definida por el Admin (default 10 %). Se lee
        // aquí y no al reservar: lo que importa es la comisión vigente al liquidar.
        var commissionPercent =
            (await bookingRules.GetAsync(ct))?.PlatformCommissionPercent
                ?? BookingRulesDefaults.PlatformCommissionPercent;
        var netPayout = CalculateNetPayout(reservation.PriceCrc, commissionPercent);

        reservation.Status = ReservationStatus.Completed;

        await reservations.CompleteWithPayoutAsync(
            reservation,
            new WalletEntry
            {
                Id = Guid.NewGuid(),
                UserId = tutorUserId,
                AmountCrc = netPayout,
                Reason = WalletEntryReason.TutorPayout,
                ReservationId = reservation.Id,
                CreatedAt = DateTime.UtcNow,
            },
            ct);

        return ReservationResult<ReservationDto>.Found(
            ToDto(reservation, slot.Tutor.Name, slot.StartAt, slot.EndAt));
    }

    /// <summary>
    /// Neto a acreditar al tutor: precio menos comisión de plataforma, redondeado
    /// al colón con <see cref="MidpointRounding.AwayFromZero"/>. Si ya hay un
    /// crédito de esta reserva (reintento), el servicio no vuelve a escribir;
    /// ver <see cref="IReservationRepository.CompleteWithPayoutAsync"/>.
    /// La comisión se acota a 0-50 % por si la BD trae un valor fuera de rango.
    /// </summary>
    public static int CalculateNetPayout(int priceCrc, int commissionPercent)
    {
        if (priceCrc <= 0) return 0;

        var clamped = Math.Clamp(commissionPercent, 0, 50);
        var commission = (int)Math.Round(priceCrc * clamped / 100m, MidpointRounding.AwayFromZero);
        return Math.Max(0, priceCrc - commission);
    }

    /// <summary>
    /// Expiración perezosa (ADR-005): una reserva en PendingPayment sin comprobante
    /// cuya ventana venció pasa a Expired (persistido) y devuelve true.
    /// Con comprobante en cola NO expira: el dinero ya se transfirió; la decisión
    /// corresponde al Admin (cola de pagos).
    /// Escritura idempotente: lectores concurrentes pueden repetir la transición sin daño.
    /// </summary>
    private async Task<bool> TryExpireIfDueAsync(Reservation reservation, CancellationToken ct)
    {
        if (reservation.Status != ReservationStatus.PendingPayment ||
            reservation.ConfirmationNumber is not null ||
            reservation.ExpiresAt > DateTime.UtcNow)
            return false;

        reservation.Status = ReservationStatus.Expired;
        await reservations.UpdateAsync(reservation, ct);
        return true;
    }

    private static ReservationDto ToDto(
        Reservation r,
        string tutorName,
        DateTime startAt,
        DateTime endAt,
        PaymentInfoDto? paymentInfo = null) =>
        new(
            r.Id, r.SlotId, r.Slot?.TutorId ?? default, tutorName,
            r.Student?.FullName ?? "", startAt, endAt,
            r.Status, r.PriceCrc, r.ExpiresAt, r.ConfirmationNumber,
            r.DecisionReason, r.CreatedAt, r.MeetLink)
        {
            PaymentInfo = paymentInfo,
            PlatformFeeCrc = r.PlatformFeeCrc,
            // El contacto del tutor solo viaja en sesiones ya pagadas: así una reserva
            // pendiente (o expirada) nunca expone el número en el navegador.
            TutorPhone = r.Status is ReservationStatus.Confirmed or ReservationStatus.Completed
                ? r.Slot?.Tutor?.Phone
                : null,
            MeetSyncError = r.MeetSyncError,
            BookingGroupId = r.BookingGroupId,
            Subject = r.Subject,
            Topics = r.Topics,
            CancellationReason = r.CancellationReason,
        };
}
