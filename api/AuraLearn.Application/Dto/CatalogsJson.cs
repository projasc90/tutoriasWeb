using System.Text.Json;

namespace AuraLearn.Application.Dto;

/// <summary>
/// Serialización de los catálogos de plataforma. El contrato es camelCase (el
/// default web de ASP.NET Core) para que el JSON guardado en BD sea exactamente
/// el que consumen <c>web/</c> y la app Flutter.
/// </summary>
public static class CatalogsJson
{
    /// <summary>Opciones compartidas por lectura, escritura y respuesta HTTP.</summary>
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializa el documento tal como se persiste en la fila singleton.</summary>
    public static string Serialize(CatalogsDto catalogs) =>
        JsonSerializer.Serialize(catalogs, Options);

    /// <summary>Deserializa el documento; devuelve null si el JSON está corrupto.</summary>
    public static CatalogsDto? TryDeserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<CatalogsDto>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Piso de la tarifa por hora del tutor en colones (CRC). Coincide con el mínimo
    /// que exigen los validadores del alta, del perfil y del panel Admin.
    /// </summary>
    public const int PriceMinFloorCrc = 7000;

    /// <summary>
    /// Catálogos por defecto: los valores que estaban hardcodeados en
    /// <c>web/lib/data/*.ts</c>, <c>web/lib/api.ts</c> y
    /// <c>AvailabilityService.SupportedTimeZones</c>.
    /// </summary>

    public static CatalogsDto Defaults(DateTime updatedAt) => new(
        Institutions: InstitutionDefaults,
        InstitutionGroups: ["Universidad", "Colegio"],
        Levels: DefaultLevels,
        Availabilities: ["Cualquiera", "Hoy", "Esta semana", "Fines de semana"],
        RatingFilters: ["Cualquiera", "4.5+", "4.0+", "3.5+"],
        TimeZones: DefaultTimeZones,
        SuggestedSubjects: DefaultSuggestedSubjects,
        PriceMinCrc: PriceMinFloorCrc,
        PriceMaxCrc: 25000,
        PriceStepCrc: 1000,
        MaxBlockSessions: 4,
        CrcPerUsd: 520,
        UpdatedAt: updatedAt);

    /// <summary>Instituciones con su grupo, en el orden del selector del portal.</summary>
    public static readonly IReadOnlyList<InstitutionOptionDto> InstitutionDefaults =
    [
        new("UCR", "Universidad"),
        new("TEC", "Universidad"),
        new("UNA", "Universidad"),
        new("LEAD University", "Universidad"),
        new("ULACIT", "Universidad"),
        new("U Latina", "Universidad"),
        new("MEP", "Colegio"),
        new("Colegio Científico", "Colegio"),
        new("Colegio del Mundo Unido", "Colegio"),
        new("Escuela Americana", "Colegio"),
        new("Otro", "Colegio"),
    ];

    /// <summary>Niveles académicos del filtro del directorio.</summary>
    public static readonly IReadOnlyList<string> DefaultLevels =
    [
        "Todos",
        "Colegio (Secundaria)",
        "Bachillerato Internacional",
        "Examen de Admisión",
        "Grado",
        "Posgrado",
    ];

    /// <summary>Zonas horarias IANA ofrecidas en el editor de disponibilidad.</summary>
    public static readonly IReadOnlyList<string> DefaultTimeZones =
    [
        "America/Costa_Rica",
        "America/Mexico_City",
        "America/Bogota",
        "America/Lima",
        "America/Guatemala",
        "America/New_York",
        "America/Chicago",
        "America/Los_Angeles",
        "Europe/Madrid",
        "UTC",
    ];

    /// <summary>Materias sugeridas al crear el perfil del tutor.</summary>
    public static readonly IReadOnlyList<string> DefaultSuggestedSubjects =
    [
        "Matemáticas",
        "Física",
        "Química",
        "Biología",
        "Español",
        "Inglés",
        "Estudios Sociales",
        "Cálculo",
        "Programación",
        "Estadística",
    ];
}
