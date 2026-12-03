using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Infrastructure.Integrations;
using NSubstitute;

namespace AuraLearn.Tests;

/// <summary>
/// Fábrica de <see cref="ReservationMeetCoordinator"/> para tests de reservas.
/// El canal de sesión es ortogonal al ciclo de pago: estos tests construyen uno
/// con el proveedor apagado (<see cref="DisabledMeetingScheduler"/>), de modo que
/// su única interacción observable es persistir el aviso de configuración.
/// </summary>
internal static class TestMeetCoordinator
{
    public static ReservationMeetCoordinator Disabled(
        IReservationRepository reservations,
        IUserRepository? users = null,
        ITutorRepository? tutors = null) =>
        new(
            new DisabledMeetingScheduler(),
            users ?? Substitute.For<IUserRepository>(),
            tutors ?? Substitute.For<ITutorRepository>(),
            reservations);

    public static ReservationMeetCoordinator WithScheduler(
        IMeetingScheduler scheduler,
        IReservationRepository reservations,
        IUserRepository? users = null,
        ITutorRepository? tutors = null) =>
        new(
            scheduler,
            users ?? Substitute.For<IUserRepository>(),
            tutors ?? Substitute.For<ITutorRepository>(),
            reservations);
}
