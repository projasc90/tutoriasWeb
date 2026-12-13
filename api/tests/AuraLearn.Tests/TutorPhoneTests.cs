using AuraLearn.Application.Services;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Normalización y validación del teléfono de contacto/SINPE del tutor.
///
/// Importa porque el giro de la liquidación se hace a ese número: si se guardara
/// con guiones o con el prefijo +506, el Admin copiaría un valor que el pase SINPE
/// rechaza. Se admiten las formas habituales de escribirlo y se persiste siempre el
/// número nacional de 8 dígitos.
/// </summary>
public class TutorPhoneTests
{
    [Theory]
    [InlineData("88881234", "88881234")]
    [InlineData("8888-1234", "88881234")]
    [InlineData("8888 1234", "88881234")]
    [InlineData(" 8888-1234 ", "88881234")]
    [InlineData("+50688881234", "88881234")]
    [InlineData("+506 8888-1234", "88881234")]
    [InlineData("50688881234", "88881234")]
    public void Normalize_deja_solo_los_ocho_digitos_nacionales(string input, string expected)
    {
        Assert.Equal(expected, TutorPhone.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sin números")]
    public void Normalize_de_un_valor_sin_digitos_devuelve_null(string? input)
    {
        Assert.Null(TutorPhone.Normalize(input));
    }

    [Theory]
    [InlineData("88881234")]
    [InlineData("8888-1234")]
    [InlineData("+506 8888 1234")]
    public void IsValid_acepta_ocho_digitos_con_separadores(string input)
    {
        Assert.True(TutorPhone.IsValid(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("8888123")]        // siete dígitos
    [InlineData("888812345")]      // nueve dígitos
    [InlineData("8888-ABCD")]      // sin dígitos suficientes
    [InlineData("+1 555 888 1234")] // otro país
    public void IsValid_rechaza_lo_que_no_es_un_numero_nacional(string? input)
    {
        Assert.False(TutorPhone.IsValid(input));
    }

    [Fact]
    public void Normalize_no_recorta_un_numero_del_mismo_largo_que_no_empieza_por_506()
    {
        // «12345678901» tiene 11 dígitos pero no es un +506: se deja como está y
        // será inválido, en vez de recortarle los tres primeros a ciegas.
        Assert.Equal("12345678901", TutorPhone.Normalize("12345678901"));
        Assert.False(TutorPhone.IsValid("12345678901"));
    }
}
