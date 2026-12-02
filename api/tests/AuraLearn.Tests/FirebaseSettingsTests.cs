using AuraLearn.Infrastructure.Configuration;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión de la configuración del login con Google: el emisor y la audiencia
/// esperados se derivan del <c>ProjectId</c> de Firebase. Si se aceptara un
/// projectId vacío o con forma inválida, la URL de metadata quedaría malformada
/// o —peor— el verifier aceptaría tokens de otro proyecto.
/// </summary>
public class FirebaseSettingsTests
{
    private static Func<string, string?> Env(string? projectId) =>
        key => key == FirebaseSettings.ProjectIdVariable ? projectId : null;

    [Fact]
    public void Resolve_deriva_el_issuer_del_project_id()
    {
        var settings = FirebaseSettings.Resolve(Env("tuthoras"));

        Assert.Equal("tuthoras", settings.ProjectId);
        Assert.Equal("https://securetoken.google.com/tuthoras", settings.Issuer);
    }

    [Fact]
    public void Resolve_recorta_espacios_del_project_id()
    {
        var settings = FirebaseSettings.Resolve(Env("  tuthoras  "));

        Assert.Equal("tuthoras", settings.ProjectId);
    }

    [Fact]
    public void Resolve_falla_si_falta_el_project_id()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => FirebaseSettings.Resolve(Env(null)));

        Assert.Contains(FirebaseSettings.ProjectIdVariable, ex.Message);
    }

    [Fact]
    public void Resolve_falla_si_el_project_id_esta_vacio()
    {
        Assert.Throws<InvalidOperationException>(() => FirebaseSettings.Resolve(Env("   ")));
    }

    [Theory]
    [InlineData("Tuthoras")]     // mayúsculas: Firebase usa minúsculas
    [InlineData("tuthoras.app")] // puntos no permitidos en el projectId
    [InlineData("tuthoras/../x")] // intento de manipular la URL de metadata
    public void Resolve_rechaza_project_ids_con_forma_invalida(string projectId)
    {
        Assert.Throws<InvalidOperationException>(() => FirebaseSettings.Resolve(Env(projectId)));
    }
}
