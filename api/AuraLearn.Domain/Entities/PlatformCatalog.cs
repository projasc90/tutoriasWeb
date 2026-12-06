namespace AuraLearn.Domain.Entities;

/// <summary>
/// Catálogos de la plataforma (fila única). Agrupa las listas que los clientes
/// necesitan para poblar filtros y formularios —instituciones, niveles,
/// disponibilidades, valoraciones, zonas horarias, materias sugeridas y límites
/// de negocio— en un solo documento JSON.
///
/// <para>
/// Mismo patrón que <see cref="LandingSettings"/> (ADR-016): el esquema no se
/// normaliza porque el contenido se lee y se escribe como una unidad y no se
/// consulta por dentro. La forma del JSON la define <c>CatalogsDto</c> en
/// Application, no la base de datos.
/// </para>
///
/// <para>
/// Existe para que el cliente móvil (ADR-023) no duplique constantes de negocio
/// que antes solo vivían en <c>web/lib/data/*.ts</c>.
/// </para>
/// </summary>
public class PlatformCatalog
{
    /// <summary>Id fijo de la fila única (singleton de configuración).</summary>
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000003");

    public Guid Id { get; set; } = SingletonId;

    /// <summary>Documento JSON (camelCase) con todas las listas y límites.</summary>
    public string Content { get; set; } = "{}";

    /// <summary>Última actualización (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Admin que guardó los catálogos por última vez (auditoría, sin FK).</summary>
    public Guid? UpdatedByUserId { get; set; }
}
