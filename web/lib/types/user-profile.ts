/**
 * Tipos de dominio del perfil propio del usuario autenticado.
 *
 * Espejo de los DTOs del backend .NET (AuraLearn.Application/Dto/AuthDto.cs —
 * GET/PATCH /api/auth/me). El teléfono es un dato de contacto opcional del
 * usuario; el número de cobro SINPE del tutor vive en su perfil de tutor.
 */

export type MyProfile = {
  id: string;
  email: string;
  role: string;
  fullName: string;
  /** Foto del proveedor externo (Google). */
  photoUrl: string | null;
  /** Teléfono de contacto (8 dígitos) o null si no se ha definido. */
  phone: string | null;
};

/**
 * Campos editables con semántica PATCH: `null`/`undefined` = no tocar.
 * Para borrar el teléfono se envía cadena vacía.
 */
export type UpdateMyProfilePayload = {
  fullName?: string | null;
  phone?: string | null;
};
