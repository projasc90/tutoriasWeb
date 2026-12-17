using AuraLearn.Domain.Enums;

namespace AuraLearn.Domain.Entities;

/// <summary>
/// Tutor verificado de la plataforma. La visibilidad en el catálogo público
/// depende de <see cref="VerificationStatus.Verified"/> (regla de negocio:
/// solo tutores verificados son reservables).
/// </summary>
public class Tutor
{
    public Guid Id { get; set; }

    /// <summary>Usuario propietario de esta postulación/perfil (FK a users).</summary>
    public Guid? UserId { get; set; }

    public required string Name { get; set; }

    /// <summary>Título o credencial académica (ej. "PhD Matemáticas").</summary>
    public required string Credentials { get; set; }

    /// <summary>Especialización o énfasis del título (opcional; ej. "Matemática Aplicada").</summary>
    public string? Specialization { get; set; }

    /// <summary>
    /// Centros educativos de procedencia (colegio o universidad), máximo 5.
    /// Se guarda como <c>text[]</c>, igual que <see cref="Subjects"/>; el primero
    /// se expone como <c>Institution</c> en los contratos heredados.
    /// </summary>
    public List<string> Institutions { get; set; } = [];

    /// <summary>Valoración promedio (0-5).</summary>
    public decimal Rating { get; set; }

    public int Reviews { get; set; }

    /// <summary>Materias que imparte (etiquetas simples).</summary>
    public List<string> Subjects { get; set; } = [];

    /// <summary>Tarifa por hora en colones (CRC).</summary>
    public int PriceCrc { get; set; }

    /// <summary>Tarifa por hora en dólares (USD).</summary>
    public int PriceUsd { get; set; }

    public required string Bio { get; set; }

    /// <summary>Destacado en la landing.</summary>
    public bool Featured { get; set; }

    public VerificationStatus VerificationStatus { get; set; }

    /// <summary>Motivo del rechazo (auditoría funcional; null si no aplica).</summary>
    public string? RejectionReason { get; set; }

    /// <summary>
    /// Teléfono de contacto y de cobro (SINPE Móvil), 8 dígitos sin separadores.
    /// Lo registra el tutor en su alta y lo edita en su perfil; el Admin lo usa para
    /// el giro de liquidaciones y el estudiante lo ve cuando su sesión está pagada.
    /// Null = perfil creado antes de existir el campo (el alta actual lo exige).
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Ruta de storage relativa de la foto de perfil (pública, no es documento
    /// de verificación). Null = sin foto (el frontend muestra iniciales).
    /// </summary>
    public string? PhotoPath { get; set; }

    /// <summary>
    /// Zona horaria IANA en la que el tutor define sus franjas (los alumnos ven
    /// las horas convertidas a la suya). Default: horario de negocio CR.
    /// </summary>
    public string TimeZoneId { get; set; } = "America/Costa_Rica";

    /// <summary>
    /// Título del bloque de metodología del perfil público. Null = usa el título
    /// por defecto del frontend («Enfoque Pedagógico &amp; Metodología»).
    /// </summary>
    public string? ApproachTitle { get; set; }

    /// <summary>
    /// Hasta 3 pasos de metodología, cada uno con formato «Título|Descripción».
    /// Lista vacía = el frontend no pinta el bloque. Se guarda como <c>text[]</c>,
    /// igual que <see cref="Subjects"/>.
    /// </summary>
    public List<string> ApproachItems { get; set; } = [];

    /// <summary>Oculta el bloque de metodología del perfil público (conserva el texto).</summary>
    public bool ApproachHidden { get; set; }

    /// <summary>Oculta la sección de reseñas del perfil público (el rating del header se mantiene).</summary>
    public bool ReviewsHidden { get; set; }

    public DateTime CreatedAt { get; set; }
}
