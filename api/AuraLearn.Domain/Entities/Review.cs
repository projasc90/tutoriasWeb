namespace AuraLearn.Domain.Entities;

/// <summary>
/// Reseña de un estudiante sobre una sesión (reserva) ya finalizada.
/// Invariante: una sola reseña por reserva (índice único en BD).
/// El tutor se deriva de <see cref="Reservation"/>.Slot.TutorId y se
/// desnormaliza en <see cref="TutorId"/> para consultar por perfil sin joins.
/// </summary>
public class Review
{
    public Guid Id { get; set; }

    /// <summary>Reserva (sesión) calificada. Única: 1 reseña por sesión.</summary>
    public Guid ReservationId { get; set; }

    /// <summary>Tutor calificado (desnormalizado desde Slot.TutorId).</summary>
    public Guid TutorId { get; set; }

    /// <summary>Estudiante autor de la reseña.</summary>
    public Guid StudentId { get; set; }

    /// <summary>Calificación en estrellas (1-5).</summary>
    public int Stars { get; set; }

    /// <summary>Comentario libre opcional (máx. 1000 caracteres).</summary>
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Última edición dentro de la ventana de 24 h (null si nunca se editó).</summary>
    public DateTime? UpdatedAt { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public Tutor Tutor { get; set; } = null!;
    public User Student { get; set; } = null!;
}
