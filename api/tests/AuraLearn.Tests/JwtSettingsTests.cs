using System.IdentityModel.Tokens.Jwt;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using AuraLearn.Infrastructure.Configuration;
using AuraLearn.Infrastructure.Persistence;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del 401 masivo en producción: el API desplegado emitía tokens
/// **sin `iss` ni `aud`** y luego los rechazaba con
/// <c>Bearer error="invalid_token", error_description="The audience 'empty' is invalid"</c>.
///
/// Causa: <c>Jwt:Issuer</c> se leía con <c>?? "AuraLearn.Api"</c>, que **no**
/// cubre la cadena vacía. Con <c>Jwt__Issuer=""</c> definida en el entorno (gana
/// sobre <c>appsettings.json</c>) el emisor recibía "" y escribía un token sin
/// audiencia, mientras el validador exigía una. La solución es resolver una sola
/// vez con <see cref="JwtSettings"/> y compartirla entre emisión y validación.
/// </summary>
public class JwtSettingsTests
{
    private const string ValidKey = "dev-only-key-32-chars-minimum-0000000000";
    private const string WrongKey = "otra-clave-distinta-de-32-caracteres-0000";

    private static Func<string, string?> Env(params (string Key, string? Value)[] values) =>
        key =>
        {
            foreach (var (name, value) in values)
            {
                if (name == key)
                    return value;
            }

            return null;
        };

    private static User NewUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "admin@auralearn.dev",
        FullName = "Admin de Prueba",
        Role = Role.Admin,
        PasswordHash = "hash",
        CreatedAt = DateTime.UtcNow,
    };

    // ── Resolución de configuración ────────────────────────────────

    [Fact]
    public void Resolve_usa_el_issuer_configurado()
    {
        var settings = JwtSettings.Resolve(Env(
            ("Jwt:Key", ValidKey),
            ("Jwt:Issuer", "https://api.auralearn.com")));

        Assert.Equal("https://api.auralearn.com", settings.Issuer);
        Assert.Equal(ValidKey, settings.Key);
    }

    [Fact]
    public void Resolve_cae_al_issuer_por_defecto_cuando_la_variable_no_existe()
    {
        var settings = JwtSettings.Resolve(Env(("Jwt:Key", ValidKey)));

        Assert.Equal(JwtSettings.DefaultIssuer, settings.Issuer);
    }

    /// <summary>
    /// El caso exacto del fallo en producción: la variable existe pero vacía.
    /// Antes producía issuer = "" y tokens sin `aud`.
    /// </summary>
    [Fact]
    public void Resolve_ignora_un_issuer_vacio_y_usa_el_default()
    {
        var settings = JwtSettings.Resolve(Env(
            ("Jwt:Key", ValidKey),
            ("Jwt:Issuer", "")));

        Assert.Equal(JwtSettings.DefaultIssuer, settings.Issuer);
    }

    [Fact]
    public void Resolve_ignora_un_issuer_con_solo_espacios()
    {
        var settings = JwtSettings.Resolve(Env(
            ("Jwt:Key", ValidKey),
            ("Jwt:Issuer", "   ")));

        Assert.Equal(JwtSettings.DefaultIssuer, settings.Issuer);
    }

    [Fact]
    public void Resolve_recorta_espacios_del_issuer_configurado()
    {
        var settings = JwtSettings.Resolve(Env(
            ("Jwt:Key", ValidKey),
            ("Jwt:Issuer", "  AuraLearn.Api  ")));

        Assert.Equal("AuraLearn.Api", settings.Issuer);
    }

    [Fact]
    public void Resolve_falla_si_falta_la_clave()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => JwtSettings.Resolve(Env(("Jwt:Issuer", "AuraLearn.Api"))));

        Assert.Contains("Jwt:Key", ex.Message);
    }

    [Fact]
    public void Resolve_falla_si_la_clave_esta_vacia()
    {
        Assert.Throws<InvalidOperationException>(
            () => JwtSettings.Resolve(Env(("Jwt:Key", ""))));
    }

    [Fact]
    public void Resolve_falla_si_la_clave_es_mas_corta_que_el_minimo_de_HS256()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => JwtSettings.Resolve(Env(("Jwt:Key", "corta"))));

        Assert.Contains("HS256", ex.Message);
    }

    // ── Emisión ↔ validación ───────────────────────────────────────

    [Fact]
    public void El_token_emitido_incluye_iss_y_aud()
    {
        var settings = JwtSettings.Resolve(Env(("Jwt:Key", ValidKey)));
        var token = new JwtSecurityTokenServiceProbe().Generate(settings);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(settings.Issuer, parsed.Issuer);
        Assert.Contains(settings.Issuer, parsed.Audiences);
    }

    /// <summary>
    /// El invariante que rompió producción: un token recién emitido por el
    /// servicio debe pasar la misma validación que usa el middleware.
    /// </summary>
    [Fact]
    public void El_token_emitido_se_valida_con_los_parametros_del_API()
    {
        var settings = JwtSettings.Resolve(Env(("Jwt:Key", ValidKey)));
        var token = new JwtTokenService(settings).GenerateToken(NewUser());

        var principal = new JwtSecurityTokenHandler().ValidateToken(
            token, settings.CreateValidationParameters(), out var validated);

        Assert.NotNull(principal);
        Assert.Equal(Role.Admin.ToString(), principal.FindFirst(
            System.Security.Claims.ClaimTypes.Role)?.Value);
        Assert.Equal(settings.Issuer, validated.Issuer);
    }

    [Fact]
    public void Un_token_sin_audiencia_se_rechaza()
    {
        // Reproduce el token que emitía producción con issuer "".
        var settings = JwtSettings.Resolve(Env(("Jwt:Key", ValidKey)));
        var sinAudiencia = new JwtSecurityTokenServiceProbe().Generate(settings, issuer: "");

        Assert.ThrowsAny<Exception>(() => new JwtSecurityTokenHandler().ValidateToken(
            sinAudiencia, settings.CreateValidationParameters(), out _));
    }

    [Fact]
    public void Un_token_firmado_con_otra_clave_se_rechaza()
    {
        var settings = JwtSettings.Resolve(Env(("Jwt:Key", ValidKey)));
        var otroEmisor = JwtSettings.Resolve(Env(("Jwt:Key", WrongKey)));
        var token = new JwtTokenService(otroEmisor).GenerateToken(NewUser());

        Assert.ThrowsAny<Exception>(() => new JwtSecurityTokenHandler().ValidateToken(
            token, settings.CreateValidationParameters(), out _));
    }

    /// <summary>Genera tokens con un issuer arbitrario, incluso vacío.</summary>
    private sealed class JwtSecurityTokenServiceProbe
    {
        public string Generate(JwtSettings settings, string? issuer = null)
        {
            var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(settings.Key)),
                Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

            var target = issuer ?? settings.Issuer;
            var token = new JwtSecurityToken(
                issuer: target,
                audience: target,
                claims: [new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
