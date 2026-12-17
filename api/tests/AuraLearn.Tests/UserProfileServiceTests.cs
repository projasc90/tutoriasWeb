using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests del perfil propio del usuario autenticado (GET/PATCH /api/auth/me):
/// nombre visible editable y teléfono de contacto opcional.
/// </summary>
public class UserProfileServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly UpdateMyProfileValidator _validator = new();

    private UserProfileService CreateService() => new(_users, _validator);

    private static User CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "ana@ejemplo.com",
        FullName = "Ana Estudiante",
        Role = Role.Estudiante,
        PhotoUrl = "https://lh3.googleusercontent.com/a/ana.jpg",
        Phone = "88881234",
        CreatedAt = DateTime.UtcNow,
    };

    // ── GetAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task Get_WithUser_ReturnsProfileIncludingPhone()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.GetAsync(user.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result!.Id);
        Assert.Equal("ana@ejemplo.com", result.Email);
        Assert.Equal("Ana Estudiante", result.FullName);
        Assert.Equal("Estudiante", result.Role);
        Assert.Equal("88881234", result.Phone);
        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", result.PhotoUrl);
    }

    [Fact]
    public async Task Get_WithoutUser_ReturnsNull()
    {
        _users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var service = CreateService();
        var result = await service.GetAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(result);
    }

    // ── UpdateAsync ────────────────────────────────────────────────

    [Fact]
    public async Task Update_WithValidNameAndPhone_UpdatesAndNormalizesPhone()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("  Ana María Estudiante  ", "8888-1234"), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("Ana María Estudiante", user.FullName);
        Assert.Equal("88881234", user.Phone);
        Assert.Equal("Ana María Estudiante", result.Value!.FullName);
        Assert.Equal("88881234", result.Value.Phone);
        await _users.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("+506 8888 1234")]
    [InlineData("+50688881234")]
    public async Task Update_AcceptsCostaRicanPrefix(string phone)
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("Ana Estudiante", phone), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("88881234", user.Phone);
    }

    [Fact]
    public async Task Update_WithShortName_ReturnsInvalidFullName()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("ab", null), CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(UserProfileErrors.InvalidFullName, result.ErrorCode);
        Assert.Equal("Ana Estudiante", user.FullName);
        await _users.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12345678901")]
    [InlineData("abcdefgh")]
    public async Task Update_WithInvalidPhone_ReturnsInvalidPhone(string phone)
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("Ana Estudiante", phone), CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(UserProfileErrors.InvalidPhone, result.ErrorCode);
        Assert.Equal("88881234", user.Phone);
    }

    [Fact]
    public async Task Update_WithEmptyPhone_ClearsIt()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("Ana Estudiante", ""), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Null(user.Phone);
        Assert.Null(result.Value!.Phone);
    }

    [Fact]
    public async Task Update_WithOnlyName_KeepsExistingPhone()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest("Ana Estudiante", null), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("88881234", user.Phone);
    }

    [Fact]
    public async Task Update_WithNoFields_ReturnsNothingToUpdate()
    {
        var user = CreateUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var service = CreateService();
        var result = await service.UpdateAsync(
            user.Id, new UpdateMyProfileRequest(null, null), CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(UserProfileErrors.NothingToUpdate, result.ErrorCode);
        await _users.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WithoutUser_ReturnsNotFound()
    {
        _users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var service = CreateService();
        var result = await service.UpdateAsync(
            Guid.NewGuid(), new UpdateMyProfileRequest("Ana Estudiante", null), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }
}
