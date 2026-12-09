using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using NSubstitute;

namespace AuraLearn.Tests;

/// <summary>
/// Doble del repositorio de la cuenta SINPE para los tests que construyen
/// <see cref="AuraLearn.Application.Services.ReservationService"/> a mano.
///
/// <para>
/// Con <see cref="Empty"/> no hay fila en BD, así que el servicio cae al número
/// configurado en <c>SinpeConfig</c> (el comportamiento que verificaban los
/// tests antes de que la cuenta fuese editable por el Admin).
/// </para>
/// </summary>
public static class TestSinpeAccounts
{
    /// <summary>Sin fila: el servicio usa el número de <c>SinpeConfig</c>.</summary>
    public static ISinpeAccountRepository Empty()
    {
        var repository = Substitute.For<ISinpeAccountRepository>();
        repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<SinpeAccount?>(null));
        return repository;
    }

    /// <summary>Con la fila configurada por el Admin.</summary>
    public static ISinpeAccountRepository With(string phone, string name, string reason)
    {
        var repository = Substitute.For<ISinpeAccountRepository>();
        repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<SinpeAccount?>(new SinpeAccount
            {
                ReceptorPhone = phone,
                ReceptorName = name,
                PaymentReason = reason,
            }));
        return repository;
    }
}
