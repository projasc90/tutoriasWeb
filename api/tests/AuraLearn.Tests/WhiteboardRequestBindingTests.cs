using System.Text.Json;
using AuraLearn.Application.Dto;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del 400 en producción (GOTCHA-078). Hubo dos causas encadenadas:
///
/// 1. El DTO era un **record posicional** y System.Text.Json interpretaba el objeto
///    entero como el valor del parámetro único:
///    <c>The JSON value could not be converted to CreateWhiteboardRoomRequest. Path: $.reservationId</c>
/// 2. El identificador se enlazaba a <c>Guid?</c>, pero el <c>roomId</c> que emite este
///    mismo API va en formato <c>"N"</c> (sin guiones) y el convertidor de `Guid` de
///    System.Text.Json **solo acepta <c>"D"</c>**:
///    <c>The JSON value is not in a supported Guid format</c>
///
/// El síntoma era desconcertante porque el cliente enviaba campos correctos y el fallo
/// ocurría antes de que el action se ejecutara, así que ningún test de servicio lo veía.
/// Estos casos fijan el contrato con las mismas opciones que usa el API
/// (<c>JsonSerializerDefaults.Web</c>: camelCase y case-insensitive).
/// </summary>
public class WhiteboardRequestBindingTests
{
    /// <summary>Las mismas opciones que `AddJsonOptions` aplica sobre las de por defecto.</summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Enlaza_reservationId_con_guiones()
    {
        var id = Guid.NewGuid();

        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            $$"""{"reservationId":"{{id}}"}""", Options);

        Assert.NotNull(request);
        Assert.Equal(id, request!.ResolveId());
    }

    [Fact]
    public void Enlaza_reservationId_sin_guiones()
    {
        // Formato "N": es el que emite el API como `roomId` y el que reenvía el
        // escenario principal. Debe funcionar o la pizarra no abre desde Meet.
        var id = Guid.NewGuid();

        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            $$"""{"reservationId":"{{id:N}}"}""", Options);

        Assert.NotNull(request);
        Assert.Equal(id, request!.ResolveId());
    }

    [Fact]
    public void Enlaza_roomId_en_formato_N_como_alias()
    {
        // El escenario principal envía JSON.stringify({ roomId: created.data.roomId }),
        // y ese valor salió de ToString("N").
        var id = Guid.NewGuid();

        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            $$"""{"roomId":"{{id:N}}"}""", Options);

        Assert.NotNull(request);
        Assert.Equal(id, request!.ResolveId());
    }

    [Fact]
    public void Acepta_los_formatos_entre_llaves_y_parentesis()
    {
        var id = Guid.NewGuid();

        foreach (var raw in new[] { id.ToString("B"), id.ToString("P") })
        {
            var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
                $$"""{"reservationId":"{{raw}}"}""", Options);

            Assert.Equal(id, request!.ResolveId());
        }
    }

    [Fact]
    public void Texto_que_no_es_guid_no_rompe_el_enlace()
    {
        // El enlace no falla: el controller responde 422 con código propio.
        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            """{"reservationId":"no-es-un-guid"}""", Options);

        Assert.NotNull(request);
        Assert.Null(request!.ResolveId());
    }

    [Fact]
    public void Guid_vacio_se_trata_como_ausente()
    {
        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            """{"reservationId":"00000000-0000-0000-0000-000000000000"}""", Options);

        Assert.Null(request!.ResolveId());
    }

    [Fact]
    public void Enlaza_roomId_como_alias()
    {
        var id = Guid.NewGuid();

        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            $$"""{"roomId":"{{id}}"}""", Options);

        Assert.NotNull(request);
        Assert.Equal(id, request!.ResolveId());
    }

    [Fact]
    public void Cuerpo_vacio_se_deserializa_y_no_resuelve_identificador()
    {
        // No debe lanzar: el controller decide (422 con código) en lugar de que el
        // enlace reviente con un 400 opaco.
        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>("{}", Options);

        Assert.NotNull(request);
        Assert.Null(request!.ResolveId());
    }

    [Fact]
    public void Propiedades_desconocidas_no_invalidan_la_peticion()
    {
        // Un cliente futuro enviando un campo extra no debe romper la apertura.
        var id = Guid.NewGuid();

        var request = JsonSerializer.Deserialize<CreateWhiteboardRoomRequest>(
            $$"""{"reservationId":"{{id}}","campoFuturo":true}""", Options);

        Assert.Equal(id, request!.ResolveId());
    }
}
