using AuraLearn.Infrastructure.Configuration;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del número SINPE receptor. Antes tenía un default de fábrica
/// (<c>88888888</c>) que se publicaba a los estudiantes si el despliegue olvidaba
/// <c>Sinpe__ReceptorPhone</c>: pagaban a una cuenta inexistente y el comprobante
/// se rechazaba sin explicar la causa. Ahora fuera de Development el arranque
/// falla, y en Development el placeholder sigue disponible.
/// </summary>
public class SinpeSettingsTests
{
    private static Func<string, string?> Env(string? phone) =>
        key => key == SinpeSettings.ReceptorPhoneVariable ? phone : null;

    [Fact]
    public void Resolve_usa_el_numero_configurado()
    {
        var settings = SinpeSettings.Resolve(Env("87123456"), isDevelopment: false);

        Assert.Equal("87123456", settings.ReceptorPhone);
    }

    [Fact]
    public void Resolve_normaliza_espacios_y_guiones()
    {
        var settings = SinpeSettings.Resolve(Env(" 8712-3456 "), isDevelopment: false);

        Assert.Equal("87123456", settings.ReceptorPhone);
    }

    [Fact]
    public void Resolve_en_development_cae_al_placeholder()
    {
        var settings = SinpeSettings.Resolve(Env(null), isDevelopment: true);

        Assert.Equal(SinpeSettings.PlaceholderPhone, settings.ReceptorPhone);
    }

    [Fact]
    public void Resolve_fuera_de_development_falla_si_falta()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => SinpeSettings.Resolve(Env(null), isDevelopment: false));

        Assert.Contains(SinpeSettings.ReceptorPhoneVariable, ex.Message);
    }

    [Fact]
    public void Resolve_fuera_de_development_falla_si_esta_vacio()
    {
        Assert.Throws<InvalidOperationException>(
            () => SinpeSettings.Resolve(Env("   "), isDevelopment: false));
    }

    [Theory]
    [InlineData("1234567")]    // 7 dígitos
    [InlineData("123456789")]  // 9 dígitos
    [InlineData("abc")]        // sin dígitos
    public void Resolve_rechaza_numeros_con_longitud_invalida(string phone)
    {
        Assert.Throws<InvalidOperationException>(
            () => SinpeSettings.Resolve(Env(phone), isDevelopment: false));
    }
}
