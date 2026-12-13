using AuraLearn.Domain.Entities;
using AuraLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Tests;

/// <summary>
/// Pruebas de integración del <c>BookingRulesRepository.UpsertAsync</c> contra
/// PostgreSQL real.
///
/// Por qué existen: el upsert copiaba los campos **uno a uno** sobre la entidad
/// rastreada. Al añadir `platform_fee_crc`/`platform_fee_description` (0.45.0) la
/// lista no se actualizó, así que el `PUT` respondía 200 con el valor (venía del
/// objeto en memoria), pero el `GET` siguiente lo devolvía `null`: el cambio nunca
/// llegaba a la fila. Con el repositorio mockeado ningún test unitario podía verlo;
/// la reproducción exige EF de verdad.
///
/// Se saltan si no hay servidor: se configura con <c>AURALEARN_TEST_POSTGRES</c>
/// (el CI levanta un Postgres; en local, apuntar a una base descartable). Comparte
/// colección con <see cref="EfTransactionStrategyTests"/> porque ambas recrean el
/// esquema `public` y no pueden correr en paralelo.
/// </summary>
[Trait("Category", "RequiresPostgres")]
[Collection("postgres-integration")]
public class BookingRulesRepositoryTests : IAsyncLifetime
{
    private const string EnvVar = "AURALEARN_TEST_POSTGRES";

    private readonly string? _connectionString = Environment.GetEnvironmentVariable(EnvVar);
    private AuraLearnDbContext _db = null!;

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
            .UseNpgsql(connectionString)
            .Options;

    public async Task InitializeAsync()
    {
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

        await using (var setup = new AuraLearnDbContext(options))
        {
            await setup.Database.ExecuteSqlRawAsync(
                "DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public;");
            await setup.Database.EnsureCreatedAsync();
        }

        _db = new AuraLearnDbContext(options);
    }

    public async Task DisposeAsync()
    {
        if (_db is not null) await _db.DisposeAsync();
    }

    [PostgresFact]
    public async Task Upsert_guarda_los_campos_del_cargo_fijo_en_la_fila_unica()
    {
        var repository = new BookingRulesRepository(_db);

        // Los valores vienen de la fila sembrada; se parte de «sin cargo».
        var entity = await repository.GetAsync(default);
        Assert.NotNull(entity);
        Assert.Null(entity!.PlatformFeeCrc);

        entity.PlatformFeeCrc = 750;
        entity.PlatformFeeDescription = "Cargo de prueba";
        await repository.UpsertAsync(entity, default);

        // Lectura desde un contexto nuevo: no vale el objeto en memoria.
        await using var fresh = new AuraLearnDbContext(BuildOptions(_connectionString!));
        var persisted = await fresh.BookingRules.AsNoTracking().SingleAsync();

        Assert.Equal(750, persisted.PlatformFeeCrc);
        Assert.Equal("Cargo de prueba", persisted.PlatformFeeDescription);
    }

    [PostgresFact]
    public async Task Upsert_limpia_el_cargo_cuando_se_quita()
    {
        var repository = new BookingRulesRepository(_db);

        var entity = await repository.GetAsync(default);
        entity!.PlatformFeeCrc = 750;
        entity.PlatformFeeDescription = "Cargo de prueba";
        await repository.UpsertAsync(entity, default);

        // Quitar el cargo debe borrar también la descripción (mismo estado que
        // «sin definir»), no dejar un texto huérfano.
        entity.PlatformFeeCrc = null;
        entity.PlatformFeeDescription = null;
        await repository.UpsertAsync(entity, default);

        await using var fresh = new AuraLearnDbContext(BuildOptions(_connectionString!));
        var persisted = await fresh.BookingRules.AsNoTracking().SingleAsync();

        Assert.Null(persisted.PlatformFeeCrc);
        Assert.Null(persisted.PlatformFeeDescription);
    }
}
