using AuraLearn.Application.Services;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>Tests de la regla de centros educativos del tutor (1-5, sin duplicados).</summary>
public class InstitutionListTests
{
    [Fact]
    public void Resolve_usa_la_lista_cuando_llega()
    {
        var result = InstitutionList.Resolve("UCR", ["TEC", "UNA"]);

        Assert.Equal(["TEC", "UNA"], result);
    }

    [Fact]
    public void Resolve_cae_al_campo_heredado_institution()
    {
        var result = InstitutionList.Resolve("UCR", null);

        Assert.Equal(["UCR"], result);
    }

    [Fact]
    public void Resolve_recorta_y_quita_duplicados_sin_distinguir_mayusculas()
    {
        var result = InstitutionList.Resolve(null, [" UCR ", "ucr", "", "  ", "TEC"]);

        Assert.Equal(["UCR", "TEC"], result);
    }

    [Fact]
    public void IsValid_rechaza_sin_instituciones()
    {
        Assert.False(InstitutionList.IsValid(null, null));
        Assert.False(InstitutionList.IsValid("   ", []));
        Assert.False(InstitutionList.IsValid(null, ["", "   "]));
    }

    [Fact]
    public void IsValid_acepta_hasta_5_y_rechaza_6()
    {
        Assert.True(InstitutionList.IsValid(null, ["UCR", "TEC", "UNA", "LEAD", "ULACIT"]));
        Assert.False(InstitutionList.IsValid(null, ["UCR", "TEC", "UNA", "LEAD", "ULACIT", "MEP"]));
    }

    [Fact]
    public void IsValid_rechaza_nombres_muy_cortos_o_muy_largos()
    {
        Assert.False(InstitutionList.IsValid(null, ["X"]));
        Assert.False(InstitutionList.IsValid(null, [new string('a', 101)]));
    }
}
