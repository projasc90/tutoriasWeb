using AuraLearn.Infrastructure.Configuration;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del bloqueo CORS al sumar los dominios propios de TutHoras:
/// <c>https://tuthoras.study</c> y <c>https://www.tuthoras.study</c> además del
/// <c>.vercel.app</c>. El middleware solo emite <c>Access-Control-Allow-Origin</c>
/// para orígenes que coincidan <b>exactamente</b>, así que un <c>/</c> final, un
/// espacio o un duplicado en <c>Cors__Origins</c> no rompe el arranque pero deja
/// el navegador bloqueando peticiones. La resolución es la única fuente de verdad
/// y aquí se fija su comportamiento.
/// </summary>
public class CorsSettingsTests
{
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

    [Fact]
    public void Resolve_lee_varios_origenes_separados_por_punto_y_coma()
    {
        var settings = CorsSettings.Resolve(
            Env(("Cors:Origins", "https://tuthoras.study;https://www.tuthoras.study")),
            isDevelopment: false);

        Assert.Equal(["https://tuthoras.study", "https://www.tuthoras.study"], settings.Origins);
        Assert.False(settings.IsEmpty);
    }

    [Fact]
    public void Resolve_recorta_espacios_alrededor_de_cada_origen()
    {
        var settings = CorsSettings.Resolve(
            Env(("Cors:Origins", "  https://tuthoras.study ;\thttps://www.tuthoras.study  ")),
            isDevelopment: false);

        Assert.Equal(["https://tuthoras.study", "https://www.tuthoras.study"], settings.Origins);
    }

    /// <summary>
    /// El navegador envía <c>Origin</c> sin barra final; un valor con <c>/</c> no
    /// coincide nunca y la política falla sin avisar.
    /// </summary>
    [Fact]
    public void Resolve_retira_la_barra_final_del_origen()
    {
        var settings = CorsSettings.Resolve(
            Env(("Cors:Origins", "https://tuthoras.study/")),
            isDevelopment: false);

        Assert.Equal(["https://tuthoras.study"], settings.Origins);
    }

    [Fact]
    public void Resolve_descarta_entradas_vacias_y_duplicados_sin_importar_mayusculas()
    {
        var settings = CorsSettings.Resolve(
            Env(("Cors:Origins", "https://tuthoras.study;;;https://TutHoras.study; ;")),
            isDevelopment: false);

        Assert.Single(settings.Origins);
        Assert.Equal("https://tuthoras.study", settings.Origins[0]);
    }

    [Fact]
    public void Resolve_permite_varios_puertos_del_mismo_host()
    {
        var settings = CorsSettings.Resolve(
            Env(("Cors:Origins", "http://localhost:3000;http://localhost:3001")),
            isDevelopment: true);

        Assert.Equal(["http://localhost:3000", "http://localhost:3001"], settings.Origins);
    }

    [Fact]
    public void Resolve_usa_el_frontend_local_por_defecto_en_development()
    {
        var settings = CorsSettings.Resolve(Env(), isDevelopment: true);

        Assert.Equal([CorsSettings.DefaultDevelopmentOrigin], settings.Origins);
    }

    /// <summary>
    /// En producción no se inventa un origen permitido: sin la variable, CORS
    /// queda cerrado y el log de arranque lo advierte.
    /// </summary>
    [Fact]
    public void Resolve_no_permite_ningun_origen_sin_configuracion_fuera_de_development()
    {
        var settings = CorsSettings.Resolve(Env(), isDevelopment: false);

        Assert.True(settings.IsEmpty);
    }

    [Fact]
    public void Resolve_trata_los_espacios_como_si_no_estuviera_configurado()
    {
        var dev = CorsSettings.Resolve(Env(("Cors:Origins", "   ")), isDevelopment: true);
        var prod = CorsSettings.Resolve(Env(("Cors:Origins", "   ")), isDevelopment: false);

        Assert.Equal([CorsSettings.DefaultDevelopmentOrigin], dev.Origins);
        Assert.True(prod.IsEmpty);
    }

    [Theory]
    [InlineData("tuthoras.study")]
    [InlineData("localhost:3000")]
    [InlineData("ftp://tuthoras.study")]
    [InlineData("https://tuthoras.study/app")]
    [InlineData("https://tuthoras.study?x=1")]
    [InlineData("https://user:pwd@tuthoras.study")]
    public void Resolve_falla_con_un_origen_invalido(string value)
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => CorsSettings.Resolve(Env(("Cors:Origins", value)), isDevelopment: false));

        Assert.Contains("Cors:Origins", ex.Message);
    }
}
