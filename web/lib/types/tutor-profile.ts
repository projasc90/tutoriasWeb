/**
 * Tipos de dominio del perfil del tutor autenticado.
 *
 * Espejo de los DTOs del backend .NET
 * (AuraLearn.Application/Dto/TutorProfileDto.cs — GET/PUT /api/tutors/me/profile).
 */

import type { TutorApproachItem } from "@/lib/api";

export type VerificationStatusName =
  | "PendingReview"
  | "UnderReview"
  | "Verified"
  | "Rejected";

export type TutorProfile = {
  id: string;
  /** Nombre de la cuenta (no editable desde el perfil). */
  name: string;
  credentials: string;
  specialization: string | null;
  institution: string;
  /** Todos los centros educativos del tutor (`institution` es el primero). */
  institutions?: string[];
  bio: string;
  subjects: string[];
  priceCrc: number;
  priceUsd: number;
  verificationStatus: VerificationStatusName;
  rejectionReason: string | null;
  /** URL pública relativa de la foto de perfil (null = sin foto, mostrar iniciales). */
  photoUrl: string | null;
  /** Título del bloque de metodología (null = título por defecto de la UI). */
  approachTitle: string | null;
  /** Pasos de metodología (0-3). */
  approachItems: TutorApproachItem[];
  /** Oculta el bloque de metodología en el perfil público. */
  approachHidden: boolean;
  /** Oculta la sección de reseñas en el perfil público. */
  reviewsHidden: boolean;
  /**
   * Teléfono de contacto/SINPE (8 dígitos). El Admin lo usa para el giro y el
   * estudiante lo ve en sus sesiones pagadas. null en perfiles antiguos.
   */
  phone: string | null;
};

/** Cuerpo del PUT /api/tutors/me/profile (solo campos editables por el tutor). */
export type UpdateTutorProfilePayload = {
  credentials: string;
  specialization: string | null;
  institution: string;
  /** Centros educativos (1-5). `institution` lleva el primero por compatibilidad. */
  institutions: string[];
  bio: string;
  subjects: string[];
  priceCrc: number;
  priceUsd: number;
  approachTitle: string | null;
  approachItems: TutorApproachItem[];
  approachHidden: boolean;
  reviewsHidden: boolean;
  /** Teléfono de contacto/SINPE: obligatorio, 8 dígitos (se normaliza en el API). */
  phone: string;
};
