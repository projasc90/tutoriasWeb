/**
 * Tipos de dominio de reseñas.
 *
 * Espejo de los DTOs del backend .NET (AuraLearn.Application/Dto/ReviewDto.cs).
 * El autor se identifica con nombre abreviado ("Mariana C.") calculado en el
 * servidor: el nombre completo nunca llega al cliente en el contrato público.
 */

/**
 * Agregado real de reseñas de la plataforma (GET /api/landing/rating).
 * `count` 0 ⇒ el badge del hero no se muestra.
 */
export type PlatformRatingStats = {
  /** Media de estrellas con 2 decimales (0 si no hay reseñas). */
  average: number;
  count: number;
};

/** Reseña pública de un tutor (perfil /tutores/[id]). */
export type Review = {
  id: string;
  tutorId: string;
  /** Calificación en estrellas (1-5). */
  stars: number;
  comment: string | null;
  /** Nombre abreviado del autor calculado en el servidor. */
  studentDisplayName: string;
  createdAt: string;
  updatedAt: string | null;
};

/** Reseña desde la perspectiva de su autor (panel del estudiante). */
export type MyReview = {
  id: string;
  reservationId: string;
  tutorId: string;
  stars: number;
  comment: string | null;
  createdAt: string;
  updatedAt: string | null;
};

export type CreateReviewPayload = {
  reservationId: string;
  stars: number;
  comment: string | null;
};

export type UpdateReviewPayload = {
  stars: number;
  comment: string | null;
};
