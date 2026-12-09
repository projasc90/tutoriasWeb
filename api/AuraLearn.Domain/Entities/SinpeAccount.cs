namespace AuraLearn.Domain.Entities;

/// <summary>
/// Cuenta SINPE Móvil publicada al estudiante en el checkout (fila única,
/// editable por el Admin). Guarda el número receptor, el nombre del titular y
/// el motivo que el estudiante debe escribir en su transferencia.
///
/// <para>
/// El número venía solo de <c>Sinpe__ReceptorPhone</c> (appsettings/env) y el
/// titular y el motivo estaban escritos a mano en el JSX del checkout: el Admin
/// no podía corregirlos sin un despliegue. La configuración de arranque se
/// conserva como red de seguridad (fail-fast) y como seed de este registro.
/// </para>
/// </summary>
public class SinpeAccount
{
    /// <summary>Id fijo de la fila única (singleton de configuración).</summary>
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000003");

    public Guid Id { get; set; } = SingletonId;

    /// <summary>Número SINPE Móvil receptor (8 dígitos, formato local CR).</summary>
    public string ReceptorPhone { get; set; } = string.Empty;

    /// <summary>Nombre del titular que aparece en la app del banco.</summary>
    public string ReceptorName { get; set; } = string.Empty;

    /// <summary>Motivo que el estudiante debe escribir en el pase SINPE.</summary>
    public string PaymentReason { get; set; } = string.Empty;

    /// <summary>Última actualización (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Admin que guardó la configuración por última vez (auditoría informativa, sin FK).</summary>
    public Guid? UpdatedByUserId { get; set; }
}
