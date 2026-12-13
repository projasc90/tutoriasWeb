namespace AuraLearn.Application.Dto;

/// <summary>
/// Listas cerradas del contenido de la landing. Los iconos y tonos se guardan
/// como <b>claves</b> (no como clases Tailwind): el frontend las mapea a clases
/// literales, así que reintroducir una clave exige tocar el código a propósito.
/// </summary>
public static class LandingContentOptions
{
    /// <summary>Tarjetas de disciplina: solo dos variantes visuales.</summary>
    public static readonly IReadOnlySet<string> DisciplineVariants =
        new HashSet<string>(StringComparer.Ordinal) { "default", "featured" };

    /// <summary>
    /// Iconos de Material Symbols que el editor puede asignar. Debe incluir
    /// todos los que usan los textos actuales y cubrir los casos razonables de
    /// un catálogo académico (evita nombres inexistentes que no renderizan).
    /// </summary>
    public static readonly IReadOnlySet<string> Icons = new HashSet<string>(StringComparer.Ordinal)
    {
        // Vigentes en los textos actuales (seed)
        "verified", "verified_user", "lock_reset", "payments", "location_on",
        "functions", "terminal", "science", "finance_mode", "translate", "school",
        "draw", "shield", "check_circle", "cloud_download", "receipt_long",
        "tune", "credit_card", "smart_display", "arrow_forward",
        // Alternativas curadas para el catálogo
        "star", "search", "bolt", "speed", "calendar_month", "hourglass_top",
        "snooze", "person_search", "cloud_off", "groups", "language", "calculate",
        "engineering", "medical_services", "business_center", "palette",
        "psychology", "agriculture", "emoji_objects", "history_edu", "gavel",
        "computer", "biotech", "rocket_launch", "workspace_premium", "support_agent",
        "savings", "account_balance", "auto_stories", "quiz", "lightbulb",
        "forum", "tips_and_updates", "menu_book", "category", "insights",
        "percent",
        // Contacto
        "mail", "call", "smartphone",
    };

    /// <summary>Claves de tono con par de clases ya definido en <c>web/lib/landing/tones.ts</c>.</summary>
    public static readonly IReadOnlySet<string> Tones = new HashSet<string>(StringComparer.Ordinal)
    {
        "primary", "primaryContainer", "secondary", "tertiary", "onSurface",
        "primaryFixed", "secondaryFixed", "tertiaryFixed", "surfaceContainer", "error",
    };

    /// <summary>True si el icono está permitido (null/whitespace nunca lo está).</summary>
    public static bool IsIcon(string? icon) => icon is not null && Icons.Contains(icon);

    /// <summary>True si el tono está permitido.</summary>
    public static bool IsTone(string? tone) => tone is not null && Tones.Contains(tone);
}

/// <summary>Códigos de error de la edición del contenido de la landing.</summary>
public static class LandingContentErrors
{
    public const string Invalid = "LANDING_CONTENT_INVALID";
    public const string InvalidSections = "LANDING_CONTENT_INVALID_SECTIONS";
    public const string InvalidCount = "LANDING_CONTENT_INVALID_COUNT";
    public const string InvalidIcon = "LANDING_CONTENT_INVALID_ICON";
    public const string InvalidTone = "LANDING_CONTENT_INVALID_TONE";
    public const string InvalidVariant = "LANDING_CONTENT_INVALID_VARIANT";
    public const string InvalidHref = "LANDING_CONTENT_INVALID_HREF";
    public const string InvalidLength = "LANDING_CONTENT_INVALID_LENGTH";
}
