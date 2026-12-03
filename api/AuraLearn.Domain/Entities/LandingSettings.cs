namespace AuraLearn.Domain.Entities;

/// <summary>
/// Contenido de la página de inicio (fila única definida por el Admin). El
/// documento completo vive serializado en <see cref="Content"/>: la forma del
/// JSON la define <c>LandingContentDto</c> en Application, no el esquema.
///
/// <para>
/// Se eligió una fila con documento JSON en lugar de tablas normalizadas por
/// sección: la landing se edita como una unidad y el contrato tipado + la
/// validación ya viven en Application, así que 3+ tablas no aportarían nada a
/// cambio de muchas migraciones y endpoints.
/// </para>
/// </summary>
public class LandingSettings
{
    /// <summary>Id fijo de la fila única (singleton de configuración).</summary>
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000002");

    public Guid Id { get; set; } = SingletonId;

    /// <summary>Documento JSON (camelCase) con textos, iconos, tonos y orden.</summary>
    public string Content { get; set; } = "{}";

    /// <summary>Última actualización (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Admin que guardó el contenido por última vez (auditoría informativa, sin FK).</summary>
    public Guid? UpdatedByUserId { get; set; }
}
