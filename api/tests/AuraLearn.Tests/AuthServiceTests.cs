using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests del servicio de autenticación (TDD obligatorio: dominio auth/seguridad).
/// Escritos ANTES de la implementación de AuthService.
/// </summary>
public class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IJwtTokenService _tokens = Substitute.For<IJwtTokenService>();
    private readonly IExternalIdentityVerifier _externalIdentities = Substitute.For<IExternalIdentityVerifier>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var validators = new RegisterRequestValidator();
        _sut = new AuthService(
            _users,
            _tokens,
            new PasswordHasher<User>(),
            validators,
            _externalIdentities,
            new GoogleLoginRequestValidator());
    }

    private static RegisterRequest ValidRegister() =>
        new("estudiante@ucr.ac.cr", "Password123!", "Ana Estudiante");

    // ── Register ───────────────────────────────────────────────────

    [Fact]
    public async Task Register_WithValidRequest_HashesPasswordAndReturnsToken()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _tokens.GenerateToken(Arg.Any<User>()).Returns("jwt-token");

        var result = await _sut.RegisterAsync(ValidRegister(), CancellationToken.None);

        Assert.True(result.IsConflict == false);
        Assert.Equal("jwt-token", result.Value!.Token);
        Assert.Equal("estudiante@ucr.ac.cr", result.Value.Email);
        Assert.Equal(nameof(Role.Estudiante), result.Value.Role);

        // El hash guardado NO es la contraseña en claro
        await _users.Received(1).AddAsync(
            Arg.Do<User>(u => Assert.NotEqual("Password123!", u.PasswordHash)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        _users.GetByEmailAsync("estudiante@ucr.ac.cr", Arg.Any<CancellationToken>())
            .Returns(new User { Id = Guid.NewGuid(), Email = "estudiante@ucr.ac.cr", PasswordHash = "x", FullName = "Otro", Role = Role.Estudiante, CreatedAt = DateTime.UtcNow });

        var result = await _sut.RegisterAsync(ValidRegister(), CancellationToken.None);

        Assert.True(result.IsConflict);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Register_WithInvalidEmail_FailsValidation()
    {
        var request = new RegisterRequest("no-es-un-email", "Password123!", "Ana");
        var result = await _sut.RegisterAsync(request, CancellationToken.None);
        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Register_WithShortPassword_FailsValidation()
    {
        var request = new RegisterRequest("ok@ucr.ac.cr", "corta", "Ana");
        var result = await _sut.RegisterAsync(request, CancellationToken.None);
        Assert.True(result.IsInvalid);
    }

    // ── Login ──────────────────────────────────────────────────────

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        var hasher = new PasswordHasher<User>();
        var user = new User { Id = Guid.NewGuid(), Email = "estudiante@ucr.ac.cr", FullName = "Ana", Role = Role.Estudiante, CreatedAt = DateTime.UtcNow, PasswordHash = "" };
        user.PasswordHash = hasher.HashPassword(user, "Password123!");

        _users.GetByEmailAsync("estudiante@ucr.ac.cr", Arg.Any<CancellationToken>())
            .Returns(user);
        _tokens.GenerateToken(user).Returns("jwt-token");

        var result = await _sut.LoginAsync(new LoginRequest("estudiante@ucr.ac.cr", "Password123!"), CancellationToken.None);

        Assert.True(result.IsUnauthorized == false);
        Assert.Equal("jwt-token", result.Value!.Token);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var hasher = new PasswordHasher<User>();
        var user = new User { Id = Guid.NewGuid(), Email = "estudiante@ucr.ac.cr", FullName = "Ana", Role = Role.Estudiante, CreatedAt = DateTime.UtcNow, PasswordHash = "" };
        user.PasswordHash = hasher.HashPassword(user, "Password123!");

        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);

        var result = await _sut.LoginAsync(new LoginRequest("estudiante@ucr.ac.cr", "Incorrecta1!"), CancellationToken.None);

        Assert.True(result.IsUnauthorized);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var result = await _sut.LoginAsync(new LoginRequest("fantasma@ucr.ac.cr", "Password123!"), CancellationToken.None);

        Assert.True(result.IsUnauthorized);
    }

    // ── Login con Google ───────────────────────────────────────────

    private static ExternalIdentity GoogleIdentity(
        string subject = "firebase-uid-123",
        string email = "ana@gmail.com",
        string fullName = "Ana Estudiante",
        string? photoUrl = "https://lh3.googleusercontent.com/a/ana.jpg") =>
        new(subject, email, fullName, photoUrl);

    [Fact]
    public async Task LoginWithGoogle_WithNewIdentity_CreatesStudentAccountWithoutPassword()
    {
        _externalIdentities.VerifyAsync("firebase-token", Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity());
        _users.GetByExternalIdentityAsync(AuthService.GoogleProvider, "firebase-uid-123", Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _users.GetByEmailAsync("ana@gmail.com", Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _tokens.GenerateToken(Arg.Any<User>()).Returns("jwt-token");

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        Assert.NotNull(result.Value);
        Assert.Equal("jwt-token", result.Value!.Token);
        Assert.Equal("ana@gmail.com", result.Value.Email);
        Assert.Equal(nameof(Role.Estudiante), result.Value.Role);

        await _users.Received(1).AddAsync(
            Arg.Is<User>(u =>
                u.ExternalProvider == AuthService.GoogleProvider &&
                u.ExternalSubject == "firebase-uid-123" &&
                u.PhotoUrl == "https://lh3.googleusercontent.com/a/ana.jpg" &&
                u.PasswordHash == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithNewIdentity_ReturnsThePhotoInTheResponse()
    {
        _externalIdentities.VerifyAsync("firebase-token", Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity());
        _users.GetByExternalIdentityAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _tokens.GenerateToken(Arg.Any<User>()).Returns("jwt-token");

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", result.Value!.PhotoUrl);
    }

    [Fact]
    public async Task LoginWithGoogle_WithRotatedPhoto_UpdatesTheStoredPhoto()
    {
        var existing = new User
        {
            Id = Guid.NewGuid(),
            Email = "ana@gmail.com",
            FullName = "Ana Estudiante",
            Role = Role.Estudiante,
            ExternalProvider = AuthService.GoogleProvider,
            ExternalSubject = "firebase-uid-123",
            PhotoUrl = "https://lh3.googleusercontent.com/a/vieja.jpg",
            CreatedAt = DateTime.UtcNow,
        };
        _externalIdentities.VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity());
        _users.GetByExternalIdentityAsync(AuthService.GoogleProvider, "firebase-uid-123", Arg.Any<CancellationToken>())
            .Returns(existing);
        _tokens.GenerateToken(existing).Returns("jwt-token");

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", existing.PhotoUrl);
        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", result.Value!.PhotoUrl);
        await _users.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithoutPhotoClaim_KeepsTheStoredPhoto()
    {
        var existing = new User
        {
            Id = Guid.NewGuid(),
            Email = "ana@gmail.com",
            FullName = "Ana Estudiante",
            Role = Role.Estudiante,
            ExternalProvider = AuthService.GoogleProvider,
            ExternalSubject = "firebase-uid-123",
            PhotoUrl = "https://lh3.googleusercontent.com/a/ana.jpg",
            CreatedAt = DateTime.UtcNow,
        };
        _externalIdentities.VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity(photoUrl: null));
        _users.GetByExternalIdentityAsync(AuthService.GoogleProvider, "firebase-uid-123", Arg.Any<CancellationToken>())
            .Returns(existing);
        _tokens.GenerateToken(existing).Returns("jwt-token");

        await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        // Un token sin `picture` no debe borrar una foto ya válida ni escribir de más.
        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", existing.PhotoUrl);
        await _users.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithLinkedSubject_ReusesAccountWithoutCreatingAnother()
    {
        var existing = new User
        {
            Id = Guid.NewGuid(),
            Email = "ana@gmail.com",
            FullName = "Ana Estudiante",
            Role = Role.Admin,
            ExternalProvider = AuthService.GoogleProvider,
            ExternalSubject = "firebase-uid-123",
            CreatedAt = DateTime.UtcNow,
        };
        _externalIdentities.VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity());
        _users.GetByExternalIdentityAsync(AuthService.GoogleProvider, "firebase-uid-123", Arg.Any<CancellationToken>())
            .Returns(existing);
        _tokens.GenerateToken(existing).Returns("jwt-token");

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        Assert.Equal("jwt-token", result.Value!.Token);
        // El rol existente se conserva: el login con Google no degrada privilegios.
        Assert.Equal(nameof(Role.Admin), result.Value.Role);
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        // La cuenta no tenía foto: el login la sincroniza desde Google (única escritura).
        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", existing.PhotoUrl);
        await _users.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithExistingEmail_LinksIdentityAndKeepsPasswordAndRole()
    {
        var hasher = new PasswordHasher<User>();
        var existing = new User
        {
            Id = Guid.NewGuid(),
            Email = "ana@gmail.com",
            FullName = "Ana Estudiante",
            Role = Role.Tutor,
            CreatedAt = DateTime.UtcNow,
            PasswordHash = "",
        };
        existing.PasswordHash = hasher.HashPassword(existing, "Password123!");

        _externalIdentities.VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(GoogleIdentity());
        _users.GetByExternalIdentityAsync(AuthService.GoogleProvider, "firebase-uid-123", Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _users.GetByEmailAsync("ana@gmail.com", Arg.Any<CancellationToken>())
            .Returns(existing);
        _tokens.GenerateToken(existing).Returns("jwt-token");

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("firebase-token"), CancellationToken.None);

        Assert.Equal("jwt-token", result.Value!.Token);
        Assert.Equal(nameof(Role.Tutor), result.Value.Role);
        Assert.Equal(AuthService.GoogleProvider, existing.ExternalProvider);
        Assert.Equal("firebase-uid-123", existing.ExternalSubject);
        // La contraseña local sigue funcionando tras vincular Google.
        Assert.NotNull(existing.PasswordHash);
        Assert.NotEqual(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(existing, existing.PasswordHash, "Password123!"));
        await _users.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithInvalidToken_ReturnsUnauthorizedAndTouchesNothing()
    {
        _externalIdentities.VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((ExternalIdentity?)null);

        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest("token-falso"), CancellationToken.None);

        Assert.True(result.IsUnauthorized);
        Assert.Null(result.Value);
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        await _users.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginWithGoogle_WithEmptyToken_FailsValidationBeforeVerifying()
    {
        var result = await _sut.LoginWithGoogleAsync(new GoogleLoginRequest(""), CancellationToken.None);

        Assert.True(result.IsInvalid);
        await _externalIdentities.DidNotReceive().VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_WhenAccountHasNoLocalPassword_ReturnsUnauthorized()
    {
        // Cuenta creada solo con Google: el login por contraseña no debe funcionar
        // ni debe lanzar por un hash nulo (regresión del cambio a PasswordHash nullable).
        _users.GetByEmailAsync("ana@gmail.com", Arg.Any<CancellationToken>())
            .Returns(new User
            {
                Id = Guid.NewGuid(),
                Email = "ana@gmail.com",
                FullName = "Ana",
                Role = Role.Estudiante,
                CreatedAt = DateTime.UtcNow,
                PasswordHash = null,
            });

        var result = await _sut.LoginAsync(new LoginRequest("ana@gmail.com", "Password123!"), CancellationToken.None);

        Assert.True(result.IsUnauthorized);
        Assert.Null(result.Value);
    }
}
