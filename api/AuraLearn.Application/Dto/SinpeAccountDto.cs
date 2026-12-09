namespace AuraLearn.Application.Dto;

/// <summary>
/// Cuenta SINPE Móvil publicada al estudiante en el checkout (GET /api/sinpe-account).
/// No contiene PII de usuarios: los tres valores se muestran al estudiante por
/// diseño, que es quien debe escribir el número, el titular y el motivo.
/// </summary>
public record SinpeAccountDto(
    string ReceptorPhone,
    string ReceptorName,
    string PaymentReason,
    DateTime UpdatedAt);

/// <summary>Solicitud del Admin para configurar la cuenta SINPE.</summary>
public record UpdateSinpeAccountRequest(
    string ReceptorPhone,
    string ReceptorName,
    string PaymentReason);

/// <summary>Valores por defecto cuando aún no hay fila (migración sin aplicar o BD vacía).</summary>
public static class SinpeAccountDefaults
{
    public const string ReceptorName = "TutHoras Centroamérica S.A.";
    public const string PaymentReason = "AURALEARN-TUTORIA";
}

/// <summary>Códigos de error de la configuración SINPE (UPPER_SNAKE, 422).</summary>
public static class SinpeAccountErrors
{
    public const string Invalid = "SINPE_ACCOUNT_INVALID";
    public const string InvalidPhone = "SINPE_ACCOUNT_INVALID_PHONE";
    public const string InvalidName = "SINPE_ACCOUNT_INVALID_NAME";
    public const string InvalidReason = "SINPE_ACCOUNT_INVALID_REASON";
}
