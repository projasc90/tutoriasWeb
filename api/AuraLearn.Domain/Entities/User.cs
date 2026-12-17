using AuraLearn.Domain.Enums;

namespace AuraLearn.Domain.Entities;

/// <summary>
/// Usuario de la plataforma (estudiante, tutor o admin).
/// El hash de contraseña nunca se expone fuera de la capa de persistencia.
/// </summary>
public class User
{
    public Guid Id { get; set; }

    /// <summary>Email único del usuario (índice unique en BD).</summary>
    public required string Email { get; set; }

    /// <summary>
    /// Hash PBKDF2 generado por PasswordHasher de ASP.NET Core.
    /// Es null cuando la cuenta se creó únicamente con un proveedor externo
    /// (Google/Firebase): no existe contraseña local que verificar.
    /// </summary>
    public string? PasswordHash { get; set; }

    public required string FullName { get; set; }

    public Role Role { get; set; } = Role.Estudiante;

    /// <summary>
    /// Proveedor de identidad externo vinculado (hoy solo "google").
    /// Null si la cuenta usa exclusivamente correo y contraseña.
    /// </summary>
    public string? ExternalProvider { get; set; }

    /// <summary>
    /// Identificador del usuario en el proveedor externo (claim <c>sub</c> de
    /// Firebase, estable por proyecto). Es el vínculo real de la cuenta: el email
    /// puede cambiar en Google, el subject no.
    /// </summary>
    public string? ExternalSubject { get; set; }

    /// <summary>
    /// URL de la foto de perfil del proveedor externo (claim <c>picture</c> del
    /// ID token ya verificado). Null en cuentas locales o cuando Google no
    /// publica foto: la UI cae a las iniciales.
    /// </summary>
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// Teléfono de contacto opcional del usuario (8 dígitos de Costa Rica, sin
    /// código de país). Se guarda normalizado con <c>TutorPhone.Normalize</c>.
    /// No es el número de cobro del tutor: ese vive en <c>tutors.phone</c>.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Cuenta habilitada. Una cuenta desactivada por el Admin no puede iniciar
    /// sesión y sus JWT vigentes se rechazan en la validación del token; su
    /// perfil de tutor deja de aparecer en el catálogo público.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Momento de la desactivación (UTC); null si la cuenta está activa.</summary>
    public DateTime? DeactivatedAt { get; set; }

    /// <summary>Motivo de la desactivación (auditoría funcional); null si no aplica.</summary>
    public string? DeactivationReason { get; set; }

    public DateTime CreatedAt { get; set; }
}
