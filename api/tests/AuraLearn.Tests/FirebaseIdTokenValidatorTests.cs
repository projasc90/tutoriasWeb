using System.Security.Claims;
using System.Security.Cryptography;
using AuraLearn.Infrastructure.Configuration;
using AuraLearn.Infrastructure.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del login con Google: el backend solo puede confiar en un ID token
/// de Firebase si la firma, el emisor, la audiencia (proyecto) y la vigencia
/// cuadran, y si el correo está verificado. Firmamos tokens con una llave RSA
/// local para probar cada rechazo sin depender de la red.
///
/// El escenario de seguridad clave: un token firmado por Google pero de OTRO
/// proyecto Firebase debe rechazarse (si no, cualquiera con un proyecto propio
/// podría entrar a esta aplicación).
/// </summary>
public class FirebaseIdTokenValidatorTests
{
    private static readonly FirebaseSettings Settings = new("tuthoras");

    private static readonly RSA SigningRsa = RSA.Create(2048);
    private static readonly RSA OtherRsa = RSA.Create(2048);
    private static readonly RsaSecurityKey SigningKey = new(SigningRsa) { KeyId = "test-kid" };

    private static TokenValidationParameters Parameters() =>
        FirebaseIdTokenValidator.CreateValidationParameters(Settings, [SigningKey]);

    private static string Token(
        string? issuer = null,
        string? audience = null,
        string subject = "firebase-uid-123",
        string? email = "ana@gmail.com",
        bool? emailVerified = true,
        string? name = "Ana Estudiante",
        string? picture = null,
        DateTime? expires = null,
        RsaSecurityKey? key = null)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = subject,
        };
        if (email is not null) claims["email"] = email;
        if (emailVerified is not null) claims["email_verified"] = emailVerified;
        if (name is not null) claims["name"] = name;
        if (picture is not null) claims["picture"] = picture;

        var credentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.RsaSha256);
        var handler = new JsonWebTokenHandler();
        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer ?? Settings.Issuer,
            Audience = audience ?? Settings.ProjectId,
            Expires = expires ?? DateTime.UtcNow.AddHours(1),
            Claims = claims,
            SigningCredentials = credentials,
        });
    }

    [Fact]
    public async Task Token_valido_devuelve_la_identidad()
    {
        var result = await FirebaseIdTokenValidator.ValidateAsync(Token(), Parameters());

        Assert.True(result.IsValid);
        Assert.False(result.IsSigningKeyNotFound);
        Assert.Equal("firebase-uid-123", result.Identity!.Subject);
        Assert.Equal("ana@gmail.com", result.Identity.Email);
        Assert.Equal("Ana Estudiante", result.Identity.FullName);
    }

    [Fact]
    public async Task Sin_claim_name_usa_la_parte_local_del_email()
    {
        var result = await FirebaseIdTokenValidator.ValidateAsync(Token(name: null), Parameters());

        Assert.Equal("ana", result.Identity!.FullName);
    }

    /// <summary>
    /// Caso crítico de seguridad: token válido de otro proyecto Firebase
    /// (emisor y audiencia distintos) debe rechazarse.
    /// </summary>
    [Fact]
    public async Task Token_de_otro_proyecto_firebase_se_rechaza()
    {
        var ajeno = Token(issuer: "https://securetoken.google.com/otro-proyecto", audience: "otro-proyecto");

        var result = await FirebaseIdTokenValidator.ValidateAsync(ajeno, Parameters());
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Token_con_audiencia_distinta_se_rechaza()
    {
        // Mismo emisor, audiencia de otro proyecto (defensa en profundidad).
        Assert.False((await FirebaseIdTokenValidator.ValidateAsync(Token(audience: "otro"), Parameters())).IsValid);
    }

    [Fact]
    public async Task Token_firmado_con_otra_llave_se_rechaza()
    {
        // Mismo kid que la llave legítima: fuerza la verificación de firma en
        // lugar de resolverse solo por identificador de llave.
        var otraLlave = new RsaSecurityKey(OtherRsa) { KeyId = "test-kid" };

        Assert.False((await FirebaseIdTokenValidator.ValidateAsync(Token(key: otraLlave), Parameters())).IsValid);
    }

    [Fact]
    public async Task Token_expirado_se_rechaza()
    {
        var expirado = Token(expires: DateTime.UtcNow.AddMinutes(-30));

        Assert.False((await FirebaseIdTokenValidator.ValidateAsync(expirado, Parameters())).IsValid);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task Email_no_verificado_se_rechaza(bool? verified)
    {
        var token = Token(emailVerified: verified);

        Assert.False((await FirebaseIdTokenValidator.ValidateAsync(token, Parameters())).IsValid);
    }

    [Fact]
    public async Task Token_sin_email_se_rechaza()
    {
        Assert.False((await FirebaseIdTokenValidator.ValidateAsync(Token(email: null), Parameters())).IsValid);
    }

    [Fact]
    public async Task Token_vacio_o_basura_se_rechaza_sin_lanzar()
    {
        Assert.False((await FirebaseIdTokenValidator.ValidateAsync("", Parameters())).IsValid);
        Assert.False((await FirebaseIdTokenValidator.ValidateAsync("no.es.un.jwt", Parameters())).IsValid);
    }

    // ── Foto de perfil (claim `picture`) ─────────────────────────────

    [Fact]
    public async Task Token_con_picture_expone_la_foto_en_la_identidad()
    {
        var token = Token(picture: "https://lh3.googleusercontent.com/a/ana.jpg");

        var result = await FirebaseIdTokenValidator.ValidateAsync(token, Parameters());

        Assert.True(result.IsValid);
        Assert.Equal("https://lh3.googleusercontent.com/a/ana.jpg", result.Identity!.PhotoUrl);
    }

    [Fact]
    public async Task Token_sin_picture_deja_la_foto_en_null()
    {
        var result = await FirebaseIdTokenValidator.ValidateAsync(Token(), Parameters());

        Assert.True(result.IsValid);
        Assert.Null(result.Identity!.PhotoUrl);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("/api/tutors/123/photo")]
    [InlineData("   ")]
    public async Task Picture_con_esquema_no_http_se_descarta(string picture)
    {
        var token = Token(picture: picture);

        var result = await FirebaseIdTokenValidator.ValidateAsync(token, Parameters());

        Assert.True(result.IsValid);
        Assert.Null(result.Identity!.PhotoUrl);
    }

    [Fact]
    public async Task Picture_demasiado_larga_se_descarta()
    {
        var token = Token(picture: "https://lh3.googleusercontent.com/" + new string('a', 600));

        var result = await FirebaseIdTokenValidator.ValidateAsync(token, Parameters());

        Assert.True(result.IsValid);
        Assert.Null(result.Identity!.PhotoUrl);
    }

    /// <summary>
    /// Rotación de llaves: un token firmado con un kid que no está en el JWKS
    /// debe señalarse como "llave desconocida" (no como token inválido), para
    /// que el verifier refresque las llaves y reintente en lugar de rechazar.
    /// </summary>
    [Fact]
    public async Task Token_con_kid_desconocido_se_clasifica_como_llave_no_encontrada()
    {
        var llaveDesconocida = new RsaSecurityKey(OtherRsa) { KeyId = "kid-rotado" };
        var token = Token(key: llaveDesconocida);

        var result = await FirebaseIdTokenValidator.ValidateAsync(token, Parameters());

        Assert.True(result.IsSigningKeyNotFound);
        Assert.False(result.IsValid);
    }
}
