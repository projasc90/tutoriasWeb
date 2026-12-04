using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Cuentas desactivables (ADR-020): bloqueo de login, invariantes del panel y
/// rechazo de la revocación de token.
/// </summary>
public class AccountDeactivationTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IAccountStatusInvalidator _invalidator = Substitute.For<IAccountStatusInvalidator>();
    private readonly AdminUserService _admin;

    public AccountDeactivationTests()
    {
        _admin = new AdminUserService(_users, new AdminUserSearchCriteriaValidator(), _invalidator);
    }

    private static Domain.Entities.User NewUser(Role role, bool active = true) => new()
    {
        Id = Guid.NewGuid(),
        Email = "ana@ucr.ac.cr",
        FullName = "Ana Vargas",
        PasswordHash = "hash",
        Role = role,
        IsActive = active,
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task Admin_desactiva_una_cuenta_y_marca_fecha_y_motivo()
    {
        var user = NewUser(Role.Estudiante);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _admin.UpdateAsync(
            user.Id,
            new UpdateAdminUserRequest(null, IsActive: false, Reason: "Fraude en comprobantes"),
            Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.False(user.IsActive);
        Assert.NotNull(user.DeactivatedAt);
        Assert.Equal("Fraude en comprobantes", user.DeactivationReason);
        _invalidator.Received(1).Invalidate(user.Id);
    }

    [Fact]
    public async Task Reactivar_limpia_fecha_y_motivo()
    {
        var user = NewUser(Role.Tutor, active: false);
        user.DeactivatedAt = DateTime.UtcNow.AddDays(-3);
        user.DeactivationReason = "Duplicado";
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _admin.UpdateAsync(
            user.Id, new UpdateAdminUserRequest(null, IsActive: true, null), Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.True(user.IsActive);
        Assert.Null(user.DeactivatedAt);
        Assert.Null(user.DeactivationReason);
    }

    [Fact]
    public async Task Admin_no_puede_desactivarse_a_si_mismo()
    {
        var admin = NewUser(Role.Admin);
        _users.GetByIdAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);

        var result = await _admin.UpdateAsync(
            admin.Id, new UpdateAdminUserRequest(null, IsActive: false, null), admin.Id, default);

        Assert.True(result.IsInvalid);
        Assert.Equal(AdminUserErrors.CannotDeactivateSelf, result.ErrorCode);
        Assert.True(admin.IsActive);
        await _users.DidNotReceive().UpdateAsync(Arg.Any<Domain.Entities.User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task No_se_puede_desactivar_al_ultimo_admin_activo()
    {
        var otherAdmin = NewUser(Role.Admin);
        _users.GetByIdAsync(otherAdmin.Id, Arg.Any<CancellationToken>()).Returns(otherAdmin);
        _users.CountActiveByRoleAsync(Role.Admin, Arg.Any<CancellationToken>()).Returns(1);

        var result = await _admin.UpdateAsync(
            otherAdmin.Id, new UpdateAdminUserRequest(null, IsActive: false, null),
            Guid.NewGuid(), default); // un tercer admin distinto

        Assert.True(result.IsInvalid);
        Assert.Equal(AdminUserErrors.LastActiveAdmin, result.ErrorCode);
        Assert.True(otherAdmin.IsActive);
    }

    [Fact]
    public async Task Desactivar_un_admin_cuando_quedan_otros_es_permitido()
    {
        var otherAdmin = NewUser(Role.Admin);
        _users.GetByIdAsync(otherAdmin.Id, Arg.Any<CancellationToken>()).Returns(otherAdmin);
        _users.CountActiveByRoleAsync(Role.Admin, Arg.Any<CancellationToken>()).Returns(2);

        var result = await _admin.UpdateAsync(
            otherAdmin.Id, new UpdateAdminUserRequest(null, IsActive: false, null), Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.False(otherAdmin.IsActive);
    }

    [Fact]
    public async Task Nombre_fuera_de_rango_devuelve_422()
    {
        var user = NewUser(Role.Estudiante);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _admin.UpdateAsync(
            user.Id, new UpdateAdminUserRequest("Al", null, null), Guid.NewGuid(), default);

        Assert.Equal(AdminUserErrors.InvalidFullName, result.ErrorCode);
    }

    [Fact]
    public async Task Request_sin_cambios_devuelve_422()
    {
        var user = NewUser(Role.Estudiante);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _admin.UpdateAsync(
            user.Id, new UpdateAdminUserRequest(null, null, null), Guid.NewGuid(), default);

        Assert.Equal(AdminUserErrors.NothingToUpdate, result.ErrorCode);
    }

    [Fact]
    public async Task Login_con_cuenta_desactivada_devuelve_Disabled()
    {
        var user = NewUser(Role.Estudiante, active: false);
        user.PasswordHash = "hash-real";

        var users = Substitute.For<IUserRepository>();
        users.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var hasher = Substitute.For<Microsoft.AspNetCore.Identity.IPasswordHasher<Domain.Entities.User>>();
        hasher.VerifyHashedPassword(user, user.PasswordHash, "secreta123")
            .Returns(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success);

        var service = new AuthService(
            users,
            Substitute.For<IJwtTokenService>(),
            hasher,
            new RegisterRequestValidator(),
            Substitute.For<IExternalIdentityVerifier>(),
            new GoogleLoginRequestValidator());

        var result = await service.LoginAsync(new LoginRequest(user.Email, "secreta123"), default);

        Assert.True(result.IsDisabled);
        Assert.False(result.IsUnauthorized);
    }

    [Fact]
    public async Task Login_con_password_incorrecta_no_revela_que_la_cuenta_esta_desactivada()
    {
        var user = NewUser(Role.Estudiante, active: false);
        user.PasswordHash = "hash-real";

        var users = Substitute.For<IUserRepository>();
        users.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var hasher = Substitute.For<Microsoft.AspNetCore.Identity.IPasswordHasher<Domain.Entities.User>>();
        hasher.VerifyHashedPassword(user, user.PasswordHash, "mala")
            .Returns(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed);

        var service = new AuthService(
            users,
            Substitute.For<IJwtTokenService>(),
            hasher,
            new RegisterRequestValidator(),
            Substitute.For<IExternalIdentityVerifier>(),
            new GoogleLoginRequestValidator());

        var result = await service.LoginAsync(new LoginRequest(user.Email, "mala"), default);

        Assert.True(result.IsUnauthorized);
        Assert.False(result.IsDisabled);
    }

    [Fact]
    public void Rango_de_comision_se_valida_en_las_reglas()
    {
        var validator = new UpdateBookingRulesValidator();

        Assert.True(validator.Validate(new UpdateBookingRulesRequest(null, null, null, null)
        {
            PlatformCommissionPercent = 10,
        }).IsValid);

        Assert.False(validator.Validate(new UpdateBookingRulesRequest(null, null, null, null)
        {
            PlatformCommissionPercent = 51,
        }).IsValid);

        Assert.False(validator.Validate(new UpdateBookingRulesRequest(null, null, null, null)
        {
            PlatformCommissionPercent = -1,
        }).IsValid);
    }
}
