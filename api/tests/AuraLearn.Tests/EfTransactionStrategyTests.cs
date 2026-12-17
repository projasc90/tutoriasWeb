using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using AuraLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Tests;

/// <summary>
/// Pruebas de integración de las transacciones explícitas contra PostgreSQL real.
///
/// Por qué existen: el commit que añadió <c>EnableRetryOnFailure</c> (Program.cs)
/// rompió **todas** las operaciones dentro de un <c>BeginTransactionAsync()</c> con
/// <c>InvalidOperationException: "… does not support user-initiated transactions"</c>,
/// y eso llegaba al usuario como un 500 al reservar. Con los repositorios mockeados
/// ningún test unitario podía verlo: la reproducción exige un proveedor real.
///
/// Se saltan si no hay servidor: se configura con la variable de entorno
/// <c>AURALEARN_TEST_POSTGRES</c> (CI levanta un servicio Postgres; en local,
/// apuntar a una base descartable).
/// </summary>
[Trait("Category", "RequiresPostgres")]
[Collection("postgres-integration")]
public class EfTransactionStrategyTests : IAsyncLifetime
{
    private const string EnvVar = "AURALEARN_TEST_POSTGRES";

    private readonly string? _connectionString =
        Environment.GetEnvironmentVariable(EnvVar);

    private AuraLearnDbContext _db = null!;
    private ReservationRepository _reservations = null!;
    private WalletRepository _wallet = null!;

    private Guid _studentId;

    /// <summary>
    /// <c>[Fact]</c> que se omite si no hay servidor configurado. Un test que
    /// «pasa» sin ejecutarse es peor que no tenerlo: aquí aparece como
    /// <c>Skipped</c> con el motivo.
    /// </summary>
    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvVar)))
                Skip = $"Define {EnvVar} (una base de pruebas) para ejecutar esta prueba de integración.";
        }
    }

    private static DbContextOptions<AuraLearnDbContext> BuildOptions(string connectionString) =>
        new DbContextOptionsBuilder<AuraLearnDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql
                .EnableRetryOnFailure(maxRetryCount: 3)
                .CommandTimeout(30))
            .Options;

    public async Task InitializeAsync()
    {
        // Salvaguarda: nunca se borra un esquema que no sea explícitamente de prueba.
        var connectionString = _connectionString!;

        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = builder.Database ?? string.Empty;
        if (!databaseName.Contains("test", StringComparison.OrdinalIgnoreCase)
            && !databaseName.Contains("ci", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"{EnvVar} debe apuntar a una base de pruebas (nombre con 'test' o 'ci'); " +
                $"se iba a borrar '{builder.Database}'.");
        }

        var options = BuildOptions(connectionString);

        // Se reinicia el **esquema**, no la base: recrear una BD exige privilegios de
        // superusuario que el usuario de pruebas no siempre tiene (CI sí, local no).
        await using (var setup = new AuraLearnDbContext(options))
        {
            await setup.Database.ExecuteSqlRawAsync(
                "DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public;");
            await setup.Database.EnsureCreatedAsync();
        }

        _db = new AuraLearnDbContext(options);
        _reservations = new ReservationRepository(_db);
        _wallet = new WalletRepository(_db);
        _studentId = await SeedStudentAsync();
    }

    public async Task DisposeAsync()
    {
        if (_db is not null)
            await _db.DisposeAsync();
    }

    /// <summary>Estudiante con perfil de tutor y un slot futuro, listo para reservar.</summary>
    private async Task<Guid> SeedStudentAsync()
    {
        var student = new User
        {
            Id = Guid.NewGuid(),
            Email = $"estudiante-{Guid.NewGuid():N}@test.cr",
            FullName = "Estudiante de Prueba",
            Role = Role.Estudiante,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Users.Add(student);

        var tutorUser = new User
        {
            Id = Guid.NewGuid(),
            Email = $"tutor-{Guid.NewGuid():N}@test.cr",
            FullName = "Tutor de Prueba",
            Role = Role.Tutor,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Users.Add(tutorUser);

        var tutor = new Tutor
        {
            Id = Guid.NewGuid(),
            UserId = tutorUser.Id,
            Name = "M.Sc. Tutor de Prueba",
            Credentials = "M.Sc. Pruebas",
            Institutions = ["TEC"],
            Subjects = ["Cálculo I"],
            PriceCrc = 14500,
            PriceUsd = 28,
            Bio = "Perfil creado por las pruebas de integración.",
            VerificationStatus = VerificationStatus.Verified,
            TimeZoneId = "America/Costa_Rica",
            CreatedAt = DateTime.UtcNow,
        };
        _db.Tutors.Add(tutor);

        var start = DateTime.UtcNow.AddDays(3);
        _db.Slots.Add(new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            StartAt = start,
            EndAt = start.AddHours(1),
        });
        _db.Slots.Add(new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            StartAt = start.AddHours(1),
            EndAt = start.AddHours(2),
        });

        await _db.SaveChangesAsync();
        return student.Id;
    }

    private async Task<(Guid SlotId, int Price)> NextFreeSlotsAsync(int count)
    {
        var slot = await _db.Slots.OrderBy(s => s.StartAt).FirstAsync();
        return (slot.Id, 14500);
    }

    /// <summary>
    /// Guardarraíl del defecto: con la estrategia de reintentos, abrir una
    /// transacción a mano y ejecutar una operación EF **debe** fallar. Si algún día
    /// EF deja de rechazarlo, este test avisa antes de que el patrón se propague.
    /// </summary>
    [PostgresFact]
    public async Task BeginTransaction_sin_la_estrategia_lanza_InvalidOperationException()
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _db.Users.CountAsync());

        Assert.Contains("user-initiated transactions", ex.Message);
        await tx.RollbackAsync();
    }

    [PostgresFact]
    public async Task TryAddBlockAsync_persiste_el_bloque_con_la_estrategia_de_reintentos()
    {
        Assert.False(string.IsNullOrWhiteSpace(_connectionString));

        var slots = await _db.Slots.OrderBy(s => s.StartAt).Take(2).ToListAsync();
        var groupId = Guid.NewGuid();
        var block = slots.Select(slot => NewReservation(slot, groupId)).ToList();

        var persisted = await _reservations.TryAddBlockAsync(block, CancellationToken.None);

        Assert.True(persisted);
        Assert.Equal(2, await _db.Reservations.CountAsync(r => r.BookingGroupId == groupId));
    }

    [PostgresFact]
    public async Task TryAddBlockAsync_con_una_hora_ya_tomada_no_persiste_ninguna()
    {
        Assert.False(string.IsNullOrWhiteSpace(_connectionString));

        var slots = await _db.Slots.OrderBy(s => s.StartAt).Take(2).ToListAsync();

        // Otra reserva activa gana la primera hora (índice único parcial).
        var winner = NewReservation(slots[0], bookingGroupId: null, key: "ganadora");
        winner.Status = ReservationStatus.Confirmed;
        Assert.True(await _reservations.TryAddBlockAsync([winner], CancellationToken.None));

        // El bloque que incluye esa hora choca: no debe quedar ninguna fila nueva.
        var groupId = Guid.NewGuid();
        var block = slots.Select(slot => NewReservation(slot, groupId)).ToList();

        var persisted = await _reservations.TryAddBlockAsync(block, CancellationToken.None);

        Assert.False(persisted);
        Assert.Equal(0, await _db.Reservations.CountAsync(r => r.BookingGroupId == groupId));
    }

    [PostgresFact]
    public async Task TryDebitAsync_sin_saldo_no_registra_movimiento()
    {
        Assert.False(string.IsNullOrWhiteSpace(_connectionString));

        var debited = await _wallet.TryDebitAsync(
            _studentId, 14500, Guid.NewGuid(), CancellationToken.None);

        Assert.False(debited);
        Assert.Equal(0, await _db.WalletEntries.CountAsync(w => w.UserId == _studentId));
    }

    /// <summary>
    /// El caso que rompía el checkout: el débito necesita el <c>reservation_id</c>
    /// real (la FK a reservations es Restrict), así que ocurre después del insert y
    /// dentro de la misma transacción.
    /// </summary>
    [PostgresFact]
    public async Task Bloque_pagado_con_monedero_confirma_y_debita_en_una_sola_transaccion()
    {
        Assert.False(string.IsNullOrWhiteSpace(_connectionString));

        await _db.WalletEntries.AddAsync(new WalletEntry
        {
            Id = Guid.NewGuid(),
            UserId = _studentId,
            AmountCrc = 50000,
            Reason = WalletEntryReason.CancellationCredit,
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();

        var slots = await _db.Slots.OrderBy(s => s.StartAt).Take(2).ToListAsync();
        var groupId = Guid.NewGuid();
        var block = slots.Select(slot => NewReservation(slot, groupId)).ToList();
        const int total = 29000;

        var paid = false;
        var persisted = await _reservations.TryAddBlockAsync(
            block,
            CancellationToken.None,
            async ct =>
            {
                paid = await _wallet.TryDebitInCurrentTransactionAsync(
                    _studentId, total, block[0].Id, ct);
                if (!paid) return false;

                foreach (var r in block)
                {
                    r.Status = ReservationStatus.Confirmed;
                    r.ConfirmedAt = DateTime.UtcNow;
                }
                return true;
            });

        Assert.True(persisted);
        Assert.True(paid);

        var stored = await _db.Reservations
            .Where(r => r.BookingGroupId == groupId)
            .ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, r => Assert.Equal(ReservationStatus.Confirmed, r.Status));

        // Un único asiento, ligado a una reserva que existe: sin compensación.
        var debit = Assert.Single(await _db.WalletEntries
            .Where(w => w.UserId == _studentId && w.Reason == WalletEntryReason.WalletPayment)
            .ToListAsync());
        Assert.Equal(-total, debit.AmountCrc);
        Assert.Contains(stored, r => r.Id == debit.ReservationId);
    }

    /// <summary>
    /// Saldo insuficiente: el bloque **sí se persiste** en <c>PendingPayment</c> y
    /// sigue por el flujo SINPE (no se rechaza ni se cobra). Antes se debitaba
    /// primero y se compensaba; ahora el cobro es parte de la misma transacción.
    /// </summary>
    [PostgresFact]
    public async Task Bloque_sin_saldo_se_persiste_en_pending_y_cae_al_flujo_SINPE()
    {
        var slots = await _db.Slots.OrderBy(s => s.StartAt).Take(2).ToListAsync();
        var groupId = Guid.NewGuid();
        var block = slots.Select(slot => NewReservation(slot, groupId)).ToList();

        var paid = false;
        var persisted = await _reservations.TryAddBlockAsync(
            block,
            CancellationToken.None,
            async ct =>
            {
                paid = await _wallet.TryDebitInCurrentTransactionAsync(
                    _studentId, 29000, block[0].Id, ct);
                if (!paid) return false;

                foreach (var r in block)
                {
                    r.Status = ReservationStatus.Confirmed;
                    r.ConfirmedAt = DateTime.UtcNow;
                }
                return true;
            });

        Assert.True(persisted);
        Assert.False(paid);

        var stored = await _db.Reservations.Where(r => r.BookingGroupId == groupId).ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, r => Assert.Equal(ReservationStatus.PendingPayment, r.Status));
        Assert.Equal(0, await _db.WalletEntries.CountAsync(
            w => w.UserId == _studentId && w.Reason == WalletEntryReason.WalletPayment));
    }

    /// <summary>Disponibilidad: reemplazo completo dentro de la estrategia (borra + inserta).</summary>
    [PostgresFact]
    public async Task ReplaceAllAsync_de_disponibilidad_guarda_el_reemplazo()
    {
        var tutorId = await _db.Tutors.Select(t => t.Id).FirstAsync(t => t != Guid.Empty);
        var repository = new TutorAvailabilityRepository(_db);

        await repository.ReplaceAllAsync(
            tutorId,
            [
                new TutorAvailability
                {
                    Id = Guid.NewGuid(),
                    TutorId = tutorId,
                    Weekday = 1,
                    StartLocal = new TimeOnly(8, 0),
                    EndLocal = new TimeOnly(12, 0),
                },
                new TutorAvailability
                {
                    Id = Guid.NewGuid(),
                    TutorId = tutorId,
                    Weekday = 2,
                    StartLocal = new TimeOnly(14, 0),
                    EndLocal = new TimeOnly(18, 0),
                },
            ],
            CancellationToken.None);

        Assert.Equal(2, await _db.TutorAvailability.CountAsync(a => a.TutorId == tutorId));

        // Segundo reemplazo: no acumula, sustituye.
        await repository.ReplaceAllAsync(
            tutorId,
            [new TutorAvailability
            {
                Id = Guid.NewGuid(),
                TutorId = tutorId,
                Weekday = 3,
                StartLocal = new TimeOnly(9, 0),
                EndLocal = new TimeOnly(11, 0),
            }],
            CancellationToken.None);

        Assert.Equal(1, await _db.TutorAvailability.CountAsync(a => a.TutorId == tutorId));
    }

    /// <summary>
    /// Giro al tutor: crea el lote, marca los créditos y debita el monedero en una
    /// sola transacción (antes fallaba con la execution strategy de reintentos).
    /// </summary>
    [PostgresFact]
    public async Task CreateBatchAsync_de_giro_registra_lote_items_y_debito()
    {
        // El seed de demo trae tutores sin usuario; el giro necesita uno con cuenta.
        var tutor = await _db.Tutors.FirstAsync(t => t.UserId != null);

        // Crédito devengado por una sesión completada.
        var slot = await _db.Slots.FirstAsync(s => s.TutorId == tutor.Id);
        var reservationId = Guid.NewGuid();
        _db.Reservations.Add(new Reservation
        {
            Id = reservationId,
            SlotId = slot.Id,
            StudentId = _studentId,
            Status = ReservationStatus.Completed,
            PriceCrc = 10000,
            IdempotencyKey = $"giro-{Guid.NewGuid():N}",
            Subject = "Cálculo I",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            CreatedAt = DateTime.UtcNow,
        });
        _db.WalletEntries.Add(new WalletEntry
        {
            Id = Guid.NewGuid(),
            UserId = tutor.UserId!.Value,
            AmountCrc = 9000,
            Reason = WalletEntryReason.TutorPayout,
            ReservationId = reservationId,
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();

        var repository = new TutorPayoutRepository(_db);
        var batch = new TutorPayoutBatch
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            TutorUserId = tutor.UserId!.Value,
            TotalCrc = 9000,
            ConfirmationNumber = $"G-{Guid.NewGuid():N}",
            AmountCrc = 9000,
            CreatedAt = DateTime.UtcNow,
        };
        var items = new List<TutorPayoutItem>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BatchId = batch.Id,
                ReservationId = reservationId,
                AmountCrc = 9000,
            },
        };

        await repository.CreateBatchAsync(batch, items, tutor.UserId.Value, 9000, CancellationToken.None);

        Assert.True(await _db.TutorPayoutBatches.AnyAsync(b => b.Id == batch.Id));

        var credit = await _db.WalletEntries
            .SingleAsync(w => w.Reason == WalletEntryReason.TutorPayout && w.ReservationId == reservationId);
        Assert.Equal(batch.Id, credit.PayoutBatchId);

        var transfer = await _db.WalletEntries
            .SingleAsync(w => w.Reason == WalletEntryReason.PayoutTransfer && w.PayoutBatchId == batch.Id);
        Assert.Equal(-9000, transfer.AmountCrc);
    }

    private Reservation NewReservation(Slot slot, Guid? bookingGroupId, string? key = null) => new()
    {
        Id = Guid.NewGuid(),
        SlotId = slot.Id,
        StudentId = _studentId,
        Status = ReservationStatus.PendingPayment,
        PriceCrc = 14500,
        IdempotencyKey = key ?? $"block-{Guid.NewGuid():N}",
        BookingGroupId = bookingGroupId,
        Subject = "Cálculo I",
        ExpiresAt = DateTime.UtcNow.AddMinutes(60),
        CreatedAt = DateTime.UtcNow,
    };
}
