using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Dto;

/// <summary>
/// DTO de usuario para el panel de administración de estudiantes.
/// Expone solo datos no sensibles (sin PasswordHash ni documentos).
/// </summary>
/// <param name="IsActive">
/// Cuenta habilitada. El Admin puede desactivarla (bloquea el login y revoca
/// las sesiones vigentes) y reactivarla desde el mismo panel.
/// </param>
public record AdminUserDto(
    Guid Id,
    string Email,
    string FullName,
    Role Role,
    DateTime CreatedAt,
    bool IsActive = true,
    DateTime? DeactivatedAt = null);

/// <summary>
/// Solicitud de cambio de rol de un usuario (panel Admin).
/// <see cref="Role"/> llega como texto (<c>Estudiante</c> | <c>Tutor</c> | <c>Admin</c>)
/// para que el cliente no dependa de los valores numéricos del enum.
/// </summary>
public record ChangeUserRoleRequest(string? Role);

/// <summary>
/// Edición de los datos editables de una cuenta (panel Admin).
/// Cada campo null significa «no tocar»; el email no es editable porque es la
/// llave de vinculación con Google (<c>external_subject</c> es estable, el email no).
/// </summary>
/// <param name="IsActive">true reactiva la cuenta (limpia fecha y motivo); false la desactiva.</param>
/// <param name="Reason">Motivo de la desactivación (auditoría funcional, ≤300).</param>
public record UpdateAdminUserRequest(string? FullName, bool? IsActive, string? Reason);

/// <summary>Códigos de error del cambio de rol (body <c>{ error }</c> con 422).</summary>
public static class AdminUserErrors
{
    /// <summary>El rol recibido no es un valor válido de <see cref="Role"/>.</summary>
    public const string InvalidRole = "USER_ROLE_INVALID";

    /// <summary>El usuario ya tiene ese rol: no hay nada que cambiar.</summary>
    public const string RoleUnchanged = "USER_ROLE_UNCHANGED";

    /// <summary>
    /// Quitar el rol Admin al último administrador dejaría la plataforma sin
    /// nadie capaz de aprobar pagos, verificar tutores ni editar reglas.
    /// </summary>
    public const string LastAdmin = "USER_ROLE_LAST_ADMIN_REQUIRED";

    /// <summary>Nombre vacío o fuera de rango (3-200).</summary>
    public const string InvalidFullName = "USER_FULL_NAME_INVALID";

    /// <summary>Ningún campo cambió: el request no tiene efecto.</summary>
    public const string NothingToUpdate = "USER_UPDATE_EMPTY";

    /// <summary>
    /// Desactivar al último administrador activo dejaría la plataforma sin nadie
    /// que pueda reactivar cuentas, aprobar pagos o verificar tutores.
    /// </summary>
    public const string LastActiveAdmin = "USER_LAST_ADMIN_ACTIVE_REQUIRED";

    /// <summary>El Admin no puede desactivar su propia cuenta (se autobloquearía).</summary>
    public const string CannotDeactivateSelf = "USER_CANNOT_DEACTIVATE_SELF";
}
