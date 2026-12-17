/**
 * Cliente HTTP tipado para la API de TutHoras (.NET).
 *
 * Contrato espejo de `AuraLearn.Application/Dto/TutorDto.cs` (backend).
 * Base URL configurable vía NEXT_PUBLIC_API_URL (ver web/.env.example).
 */

import type {
  TutorApplicationPayload,
  TutorApplicationResponse,
  TutorApplicationStatus,
  TutorDocumentItem,
  TutorDocumentKindName,
} from "@/lib/types/tutor-application";
import type {
  TutorProfile,
  UpdateTutorProfilePayload,
} from "@/lib/types/tutor-profile";
import type {
  CreateReviewPayload,
  MyReview,
  Review,
  UpdateReviewPayload,
} from "@/lib/types/review";
import type { LandingContent } from "@/lib/types/landing";
import type { MyProfile, UpdateMyProfilePayload } from "@/lib/types/user-profile";
import { normalizeLandingContent } from "@/lib/landing/defaults";

// ── Contratos (espejo de los DTOs del backend) ─────────────────────

export type Tutor = {
  id: string;
  name: string;
  credentials: string;
  /** Especialización o énfasis del título (opcional). */
  specialization: string | null;
  institution: string;
  /** Todos los centros educativos del tutor (`institution` es el primero). */
  institutions?: string[];
  rating: number;
  reviews: number;
  subjects: string[];
  priceCrc: number;
  priceUsd: number;
  bio: string;
  featured: boolean;
  /** Próximo cupo disponible en UTC (ISO 8601). Formateo a zona CR en presentación. */
  nextSlotAt: string | null;
  /** URL pública relativa de la foto de perfil (null = sin foto, mostrar iniciales). */
  photoUrl: string | null;
  /** Zona horaria IANA del tutor (null = usar la de negocio). */
  timeZoneId?: string | null;
  /** Título del bloque de metodología (null = título por defecto de la UI). */
  approachTitle?: string | null;
  /** Pasos de metodología configurados por el tutor (0-3). */
  approachItems?: TutorApproachItem[] | null;
  /** El tutor ocultó el bloque de metodología. */
  approachHidden?: boolean;
  /** El tutor ocultó la sección de reseñas (el rating del header se mantiene). */
  reviewsHidden?: boolean;
};

/** Paso del bloque «Enfoque pedagógico» (espejo de TutorApproachItemDto). */
export type TutorApproachItem = {
  title: string;
  description: string;
};

// ── Contratos de slots/reservas/pagos (espejo de ReservationDto.cs) ─

export type Slot = {
  id: string;
  tutorId: string;
  /** Inicio en UTC (ISO 8601). */
  startAt: string;
  /** Fin en UTC (ISO 8601). */
  endAt: string;
};

export type PaymentInfo = {
  receptorPhone: string;
  amountCrc: number;
  currency: string;
  /** ISO 8601 UTC. */
  expiresAt: string;
  /** Nombre del titular de la cuenta receptora (lo configura el Admin). */
  receptorName?: string | null;
  /** Motivo que el estudiante debe escribir en el pase SINPE. */
  paymentReason?: string | null;
};

export type ReservationStatus =
  | "PendingPayment"
  | "Confirmed"
  | "Rejected"
  | "Expired"
  | "Cancelled"
  | "Completed";

export type Reservation = {
  id: string;
  slotId: string;
  tutorId: string;
  tutorName: string;
  studentName: string;
  /** Inicio de la sesión en UTC (ISO 8601). */
  startAt: string;
  /** Fin de la sesión en UTC (ISO 8601). */
  endAt: string;
  status: ReservationStatus;
  priceCrc: number;
  /**
   * Comisión fija de servicio congelada al reservar (CRC). 0 = sin cargo: el
   * checkout no muestra la fila y `totalCrc` iguala `priceCrc`.
   */
  platformFeeCrc: number;
  /** Monto que debe cubrir el comprobante: `priceCrc` + `platformFeeCrc`. */
  totalCrc: number;
  /**
   * Teléfono de contacto/SINPE del tutor. Solo llega con la reserva
   * `Confirmed` o `Completed`: en `PendingPayment` el API lo omite.
   */
  tutorPhone?: string | null;
  /** ISO 8601 UTC. */
  expiresAt: string;
  confirmationNumber: string | null;
  decisionReason: string | null;
  /**
   * Justificación del tutor al cancelar. `null` cuando la reserva no está
   * cancelada o cuando la canceló el estudiante (él no necesita motivo): si hay
   * texto, el estudiante sabe que fue el tutor y por qué.
   */
  cancellationReason?: string | null;
  /** ISO 8601 UTC. */
  createdAt: string;
  /**
   * Enlace de la videollamada (Google Meet). Solo existe en reservas
   * confirmadas: se genera al confirmar el pago y se borra al cancelar.
   */
  meetLink: string | null;
  /** Diagnóstico del último intento de crear el enlace (Admin y tutor dueño). */
  meetSyncError?: string | null;
  /** Bloque de sesiones continuas al que pertenece (null si es suelta). */
  bookingGroupId?: string | null;
  /** Materia elegida de las que imparte el tutor. */
  subject?: string | null;
  /** Temas o ejercicios que el estudiante escribió en el checkout. */
  topics?: string | null;
  /** Resumen del bloque: todas sus sesiones y el monto total a pagar. */
  group?: BookingGroup | null;
  /** Solo presente en la respuesta 201 de creación. */
  paymentInfo?: PaymentInfo;
};

export type AdminPayment = {
  reservationId: string;
  studentId: string;
  studentName: string;
  tutorId: string;
  tutorName: string;
  startAt: string;
  priceCrc: number;
  /** Comisión fija de servicio incluida en el comprobante (0 = sin cargo). */
  platformFeeCrc: number;
  /** Número de referencia del comprobante (null si el estudiante no lo escribió). */
  confirmationNumber: string | null;
  comprobanteAmountCrc: number | null;
  comprobantePhone: string | null;
  submittedAt: string;
};

export type WalletBalance = {
  balanceCrc: number;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
};

/**
 * Sala de pizarra devuelta por el API. No trae secretos: la autorización real son
 * las reglas de RTDB, que leen el *grant* que escribe el servidor.
 */
export type WhiteboardRoom = {
  roomId: string;
  /** Path dentro de la base (`whiteboard/{roomId}`). */
  rtdbPath: string;
  databaseUrl: string;
  /** ISO-8601: la sala deja de aceptar escrituras. */
  expiresAt: string;
};

/**
 * Evento del lienzo al cerrar. `seq` es la clave de orden (ordenable
 * lexicográficamente y única entre clientes).
 *
 * `hide` y `show` no son trazos: son operaciones sobre trazos ya existentes
 * (goma y deshacer/rehacer). El servidor las trata como opacas —solo valida que
 * `seq`, `type` y `authorUid` no estén vacíos—, así que el log es un historial
 * reproducible sin estado mutable.
 */
export type WhiteboardEvent = {
  seq: string;
  type: "stroke" | "clear" | "hide" | "show";
  authorUid: string;
  data?: unknown;
};

export type WhiteboardSession = {
  id: string;
  reservationId: string;
  roomId: string;
  closedAt: string;
  strokeCount: number;
  eventCount: number;
};

/**
 * Pizarra guardada **con su log**, para verla y descargarla desde el historial.
 *
 * Es un tipo aparte de `WhiteboardSession` porque el de `finalize` no reenvía los
 * eventos (el cliente acaba de enviarlos) y este sí.
 */
export type WhiteboardStoredSession = WhiteboardSession & {
  events: WhiteboardEvent[];
};

export type TutorSearchParams = {
  query?: string;
  institution?: string;
  minRating?: number;
  priceMin?: number;
  priceMax?: number;
  /** «Cualquiera» | «Hoy» | «Esta semana» | «Fines de semana» (filtro por slots reales). */
  availability?: string;
  page?: number;
  pageSize?: number;
};

// ── Cliente ────────────────────────────────────────────────────────

// Validado en lib/env.ts: en producción exige NEXT_PUBLIC_API_URL y rechaza
// localhost, en lugar de fallar en tiempo de ejecución con un mensaje opaco.
import { API_URL as BASE_URL } from "@/lib/env";

/** Resultado de una llamada: éxito con datos o error con mensaje accionable. */
/**
 * Error de validación ligado a un campo del contrato
 * (`chrome.nav.items[2]`, `hero.showcase.imagePath`…). Lo devuelve el API en el
 * 422 y permite señalar el campo culpable en lugar de un mensaje genérico.
 */
export type ApiFieldError = {
  property: string;
  code: string;
  message: string;
};

export type ApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; error: string; fieldErrors?: ApiFieldError[] };

/** Clave de la sesión en localStorage (token JWT del backend). */
export const AUTH_STORAGE_KEY = "auralearn.auth";

function buildQuery(params: TutorSearchParams): string {
  const search = new URLSearchParams();
  if (params.query) search.set("query", params.query);
  if (params.institution && params.institution !== "Todas") search.set("institution", params.institution);
  if (params.minRating !== undefined) search.set("minRating", String(params.minRating));
  if (params.priceMin !== undefined) search.set("priceMin", String(params.priceMin));
  if (params.priceMax !== undefined) search.set("priceMax", String(params.priceMax));
  if (params.availability && params.availability !== "Cualquiera") {
    search.set("availability", params.availability);
  }
  if (params.page !== undefined) search.set("page", String(params.page));
  if (params.pageSize !== undefined) search.set("pageSize", String(params.pageSize));
  const qs = search.toString();
  return qs ? `?${qs}` : "";
}

/** GET /api/tutors — catálogo público de tutores verificados. */
export async function fetchTutors(
  params: TutorSearchParams,
  signal?: AbortSignal,
): Promise<ApiResult<PagedResult<Tutor>>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors${buildQuery(params)}`, { signal });

    if (!res.ok) {
      return { ok: false, error: `El servidor respondió con el error ${res.status}` };
    }

    const data = (await res.json()) as PagedResult<Tutor>;
    return { ok: true, data };
  } catch (err) {
    if (err instanceof DOMException && err.name === "AbortError") {
      // Request cancelado por un cambio de filtros: no es un error de usuario.
      return { ok: false, error: "aborted" };
    }
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/tutors/{id} — detalle público de un tutor (perfil /tutores/[id]). */
export async function fetchTutor(id: string): Promise<ApiResult<Tutor>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/${id}`);
    if (res.status === 404) {
      return { ok: false, error: "Tutor no encontrado." };
    }
    if (!res.ok) {
      return { ok: false, error: `El servidor respondió con el error ${res.status}` };
    }
    const data = (await res.json()) as Tutor;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Auth (registro/login, espejo de AuthController) ────────────────

export type RegisterPayload = { email: string; password: string; fullName: string };
export type LoginPayload = { email: string; password: string };

export type AuthResponse = {
  id: string;
  email: string;
  fullName: string;
  role: string;
  token: string;
  /** Foto del proveedor externo (Google). Opcional: sesiones antiguas no la traen. */
  photoUrl?: string | null;
  /** Teléfono de contacto opcional. Opcional: sesiones antiguas no lo traen. */
  phone?: string | null;
};

/** Datos de /api/auth/me (se leen de la base, no de los claims del JWT). */
export type MeResponse = MyProfile;

/** POST /api/auth/register — crea la cuenta (rol Estudiante) y devuelve el JWT. */
export async function registerUser(payload: RegisterPayload): Promise<ApiResult<AuthResponse>> {
  try {
    const res = await fetch(`${BASE_URL}/api/auth/register`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });

    if (res.status === 409) {
      return { ok: false, error: "Este correo ya está registrado. Inicia sesión para continuar." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo crear la cuenta. Revisa los datos e inténtalo de nuevo." };
    }

    const data = (await res.json()) as AuthResponse;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * POST /api/auth/google — canjea el ID token de Firebase (Google) por el JWT
 * propio del API. El backend verifica la firma del token; aquí solo se envía.
 */
export async function googleLoginUser(idToken: string): Promise<ApiResult<AuthResponse>> {
  try {
    const res = await fetch(`${BASE_URL}/api/auth/google`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ idToken }),
    });

    if (res.status === 401) {
      return { ok: false, error: "No se pudo validar tu sesión de Google. Inténtalo de nuevo." };
    }
    if (res.status === 400) {
      return { ok: false, error: "La sesión de Google llegó incompleta. Inténtalo de nuevo." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo iniciar sesión con Google. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as AuthResponse;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** POST /api/auth/login — autentica y devuelve el JWT. */
export async function loginUser(payload: LoginPayload): Promise<ApiResult<AuthResponse>> {
  try {
    const res = await fetch(`${BASE_URL}/api/auth/login`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });

    if (res.status === 401) {
      return { ok: false, error: "Correo o contraseña incorrectos." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo iniciar sesión. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as AuthResponse;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Postulación de tutores (espejo de TutorApplicationsController) ──

/** POST /api/tutor-applications — envía la postulación (queda PendingReview). */
export async function submitTutorApplication(
  payload: TutorApplicationPayload,
  token: string,
): Promise<ApiResult<TutorApplicationResponse>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutor-applications`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (res.status === 409) {
      return { ok: false, error: "Ya tienes una postulación activa en revisión." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo enviar la postulación. Revisa los datos e inténtalo de nuevo." };
    }

    const data = (await res.json()) as TutorApplicationResponse;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/tutor-applications/status — estado de la postulación del usuario. */
export async function fetchTutorApplicationStatus(
  token: string,
): Promise<ApiResult<TutorApplicationStatus | null>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutor-applications/status`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 404) {
      return { ok: true, data: null };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo consultar el estado de tu postulación." };
    }

    const data = (await res.json()) as TutorApplicationStatus;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/auth/me — valida un Bearer token y devuelve los datos del usuario. */
export async function fetchMe(token: string): Promise<ApiResult<MeResponse>> {
  try {
    const res = await fetch(`${BASE_URL}/api/auth/me`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo validar tu sesión." };
    }

    const data = (await res.json()) as MeResponse;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PATCH /api/auth/me — edita el nombre visible y el teléfono opcional del
 * usuario autenticado. Devuelve el perfil canónico tras la escritura.
 */
export async function updateMyProfile(
  token: string,
  payload: UpdateMyProfilePayload,
): Promise<ApiResult<MyProfile>> {
  try {
    const res = await fetch(`${BASE_URL}/api/auth/me`, {
      method: "PATCH",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({
        fullName: payload.fullName ?? null,
        phone: payload.phone ?? null,
      }),
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "PROFILE_FULL_NAME_INVALID":
          return { ok: false, error: "El nombre debe tener entre 3 y 200 caracteres." };
        case "PROFILE_PHONE_INVALID":
          return { ok: false, error: "El teléfono debe tener 8 dígitos (por ejemplo 8888-1234)." };
        case "PROFILE_UPDATE_EMPTY":
          return { ok: false, error: "No hay cambios que guardar." };
        default:
          return { ok: false, error: "No se pudo guardar tu perfil." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar tu perfil." };
    }

    const data = (await res.json()) as MyProfile;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Cola admin de postulaciones (espejo de AdminTutorApplicationsController) ──

/** Postulación pendiente visible para el administrador. */
export type AdminTutorApplication = {
  id: string;
  userId: string;
  name: string;
  credentials: string;
  specialization: string | null;
  institution: string;
  institutions?: string[];
  bio: string;
  subjects: string[];
  priceCrc: number;
  priceUsd: number;
  status: string;
  submittedAt: string;
  documents: TutorDocumentItem[];
};

export type VerifyDecision = "approve" | "reject";

/** Usuario visto desde el panel de administración (sin datos sensibles). */
export type AdminUser = {
  id: string;
  email: string;
  fullName: string;
  role: "Estudiante" | "Tutor" | "Admin";
  createdAt: string;
  /** Cuenta habilitada. Desactivarla bloquea el login y revoca las sesiones. */
  isActive: boolean;
  /** ISO UTC; null si la cuenta está activa. */
  deactivatedAt: string | null;
};

export type AdminUsersSearchParams = {
  query?: string;
  role?: AdminUser["role"];
  page?: number;
  pageSize?: number;
};

/** GET /api/admin/users — listado paginado de usuarios (solo Admin). */
export async function fetchAdminUsers(
  token: string,
  params: AdminUsersSearchParams = {},
): Promise<ApiResult<PagedResult<AdminUser>>> {
  try {
    const search = new URLSearchParams();
    if (params.query) search.set("query", params.query);
    if (params.role) search.set("role", params.role);
    if (params.page !== undefined) search.set("page", String(params.page));
    if (params.pageSize !== undefined) search.set("pageSize", String(params.pageSize));
    const qs = search.toString();

    const res = await fetch(`${BASE_URL}/api/admin/users${qs ? `?${qs}` : ""}`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar el listado de usuarios." };
    }

    const data = (await res.json()) as PagedResult<AdminUser>;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Gestión de cuentas y tutores (panel Admin) ────────────────────

/**
 * PATCH /api/admin/users/{id}/role — cambia el rol de una cuenta.
 * El rol viaja en el JWT (8 h): el afectado debe volver a iniciar sesión.
 */
export async function changeUserRole(
  token: string,
  userId: string,
  role: AdminUser["role"],
): Promise<ApiResult<AdminUser>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/users/${userId}/role`, {
      method: "PATCH",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({ role }),
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 404) {
      return { ok: false, error: "El usuario ya no existe." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "USER_ROLE_UNCHANGED":
          return { ok: false, error: "La cuenta ya tiene ese rol." };
        case "USER_ROLE_LAST_ADMIN_REQUIRED":
          return { ok: false, error: "No puedes quitar el rol al último administrador." };
        default:
          return { ok: false, error: "No se pudo cambiar el rol." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cambiar el rol." };
    }

    const data = (await res.json()) as AdminUser;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

export type UpdateAdminUserPayload = {
  fullName?: string;
  isActive?: boolean;
  /** Motivo de la desactivación (auditoría; ≤300). */
  reason?: string;
};

/**
 * PATCH /api/admin/users/{id} — edita nombre y/o estado de la cuenta.
 * Desactivar bloquea el login, revoca las sesiones vigentes y saca al tutor del
 * catálogo público; reactivar lo deshace.
 */
export async function updateAdminUser(
  token: string,
  userId: string,
  payload: UpdateAdminUserPayload,
): Promise<ApiResult<AdminUser>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/users/${userId}`, {
      method: "PATCH",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({
        fullName: payload.fullName ?? null,
        isActive: payload.isActive ?? null,
        reason: payload.reason ?? null,
      }),
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 404) {
      return { ok: false, error: "El usuario ya no existe." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "USER_FULL_NAME_INVALID":
          return { ok: false, error: "El nombre debe tener entre 3 y 200 caracteres." };
        case "USER_UPDATE_EMPTY":
          return { ok: false, error: "No hay cambios que guardar." };
        case "USER_LAST_ADMIN_ACTIVE_REQUIRED":
          return { ok: false, error: "No puedes desactivar al último administrador activo." };
        case "USER_CANNOT_DEACTIVATE_SELF":
          return { ok: false, error: "No puedes desactivar tu propia cuenta." };
        default:
          return { ok: false, error: "No se pudo guardar el cambio." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar el cambio." };
    }

    const data = (await res.json()) as AdminUser;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** Tutor visto desde el panel de administración. */
export type AdminTutor = {
  id: string;
  userId: string | null;
  name: string;
  /** Vacío en los tutores del seed demo (sin usuario vinculado). */
  email: string;
  credentials: string;
  specialization: string | null;
  institution: string;
  institutions?: string[];
  subjects: string[];
  priceCrc: number;
  priceUsd: number;
  bio: string;
  featured: boolean;
  verificationStatus: "PendingReview" | "UnderReview" | "Verified" | "Rejected";
  rating: number;
  reviews: number;
  isActive: boolean;
  completedSessions: number;
  /** Créditos TutorPayout aún no girados al tutor. */
  pendingPayoutCrc: number;
  createdAt: string;
};

export type AdminTutorsSearchParams = {
  query?: string;
  verificationStatus?: AdminTutor["verificationStatus"];
  isActive?: boolean;
  page?: number;
  pageSize?: number;
};

/** GET /api/admin/tutors — listado paginado (solo Admin). */
export async function fetchAdminTutors(
  token: string,
  params: AdminTutorsSearchParams = {},
): Promise<ApiResult<PagedResult<AdminTutor>>> {
  try {
    const search = new URLSearchParams();
    if (params.query) search.set("query", params.query);
    if (params.verificationStatus) search.set("verificationStatus", params.verificationStatus);
    if (params.isActive !== undefined) search.set("isActive", String(params.isActive));
    if (params.page !== undefined) search.set("page", String(params.page));
    if (params.pageSize !== undefined) search.set("pageSize", String(params.pageSize));
    const qs = search.toString();

    const res = await fetch(`${BASE_URL}/api/admin/tutors${qs ? `?${qs}` : ""}`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar el listado de tutores." };
    }

    const data = (await res.json()) as PagedResult<AdminTutor>;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** Campos editables del perfil del tutor (null = no tocar). */
export type AdminTutorUpdatePayload = {
  name?: string;
  credentials?: string;
  specialization?: string;
  institution?: string;
  /** Si viene, tiene prioridad sobre `institution`. */
  institutions?: string[];
  priceCrc?: number;
  bio?: string;
  subjects?: string[];
  featured?: boolean;
};

/** PUT /api/admin/tutors/{id} — edita el perfil profesional (solo Admin). */
export async function updateAdminTutor(
  token: string,
  tutorId: string,
  payload: AdminTutorUpdatePayload,
): Promise<ApiResult<AdminTutor>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/tutors/${tutorId}`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({
        name: payload.name ?? null,
        credentials: payload.credentials ?? null,
        specialization: payload.specialization ?? null,
        institution: payload.institution ?? null,
        institutions: payload.institutions ?? null,
        priceCrc: payload.priceCrc ?? null,
        bio: payload.bio ?? null,
        subjects: payload.subjects ?? null,
        featured: payload.featured ?? null,
      }),
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 404) {
      return { ok: false, error: "El tutor ya no existe." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "ADMIN_TUTOR_PRICE_INVALID":
          return { ok: false, error: "El precio debe estar entre ₡1.000 y ₡500.000." };
        case "ADMIN_TUTOR_SUBJECTS_INVALID":
          return { ok: false, error: "Indica entre 1 y 12 materias de hasta 60 caracteres." };
        case "ADMIN_TUTOR_BIO_INVALID":
          return { ok: false, error: "La biografía debe tener entre 20 y 1.000 caracteres." };
        case "ADMIN_TUTOR_UPDATE_EMPTY":
          return { ok: false, error: "No hay cambios que guardar." };
        default:
          return { ok: false, error: "Hay campos con formato inválido." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar el perfil del tutor." };
    }

    const data = (await res.json()) as AdminTutor;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Liquidaciones al tutor (ADR-019) ──────────────────────────────

/** Sesión completada pendiente de girar al tutor. */
export type PendingTutorPayout = {
  reservationId: string;
  tutorId: string;
  tutorUserId: string;
  tutorName: string;
  studentId: string;
  studentName: string;
  /** ISO UTC. */
  startAt: string;
  /** ISO UTC. */
  endAt: string;
  /** Neto devengado (ya con comisión aplicada). */
  amountCrc: number;
  /** Teléfono de contacto/SINPE del tutor (null si no lo registró). */
  tutorPhone: string | null;
};

/** Giro registrado. */
export type TutorPayoutBatch = {
  id: string;
  tutorId: string;
  tutorName: string;
  totalCrc: number;
  confirmationNumber: string;
  amountCrc: number;
  phone: string | null;
  sessionCount: number;
  hasComprobante: boolean;
  notes: string | null;
  /** ISO UTC. */
  createdAt: string;
};

/** Ganancias del tutor autenticado (portal /tutor/sesiones). */
export type TutorEarnings = {
  pendingCrc: number;
  settledCrc: number;
  balanceCrc: number;
  payouts: TutorPayoutBatch[];
};

/** GET /api/admin/payouts/pending — sesiones con crédito pendiente (solo Admin). */
export async function fetchPendingPayouts(
  token: string,
  tutorId?: string,
): Promise<ApiResult<PendingTutorPayout[]>> {
  try {
    const qs = tutorId ? `?tutorId=${tutorId}` : "";
    const res = await fetch(`${BASE_URL}/api/admin/payouts/pending${qs}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar las sesiones por liquidar." };
    }
    return { ok: true, data: (await res.json()) as PendingTutorPayout[] };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/admin/payouts — historial de giros (solo Admin). */
export async function fetchPayoutHistory(
  token: string,
): Promise<ApiResult<TutorPayoutBatch[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/payouts`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar el historial de giros." };
    }
    return { ok: true, data: (await res.json()) as TutorPayoutBatch[] };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** Referencia al comprobante ya subido al storage. */
export type PayoutComprobante = {
  storagePath: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
};

export type CreatePayoutPayload = {
  reservationIds: string[];
  confirmationNumber: string;
  amountCrc: number;
  phone?: string;
  comprobante: PayoutComprobante;
  notes?: string;
};

/**
 * Sube un comprobante (imagen o PDF) y devuelve su referencia.
 *
 * Preferente: subida directa al store (categoría `comprobante`); fallback
 * multipart contra el API .NET cuando el store no está conectado (dev local).
 *
 * `reservationId` es opcional: el giro del Admin no tiene reserva (la evidencia
 * cuelga del Admin), pero el pago del estudiante sí (el archivo va colgado de su
 * reserva y el servidor comprueba que sea suya).
 */
export async function uploadComprobante(
  token: string,
  file: File,
  reservationId?: string,
): Promise<ApiResult<PayoutComprobante>> {
  if (await isBlobEnabled()) {
    const pathname = buildBlobPathname(token, ["comprobante"], file);
    if (pathname) {
      const direct = await uploadDirect(token, pathname, file);
      if (direct.ok) {
        return {
          ok: true,
          data: {
            storagePath: direct.pathname,
            fileName: file.name,
            contentType: file.type,
            sizeBytes: file.size,
          },
        };
      }
      if (!direct.disabled) return { ok: false, error: direct.error };
    }
  }

  // Fallback multipart (dev local sin Blob).
  try {
    const form = new FormData();
    form.append("file", file);
    const url = reservationId
      ? `${BASE_URL}/api/reservations/${reservationId}/comprobante/file`
      : `${BASE_URL}/api/admin/payouts/comprobante`;
    const res = await fetch(url, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });
    if (!res.ok) {
      return { ok: false, error: "No se pudo subir el comprobante." };
    }
    return { ok: true, data: (await res.json()) as PayoutComprobante };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** Alias histórico del giro (misma implementación, sin reserva). */
export const uploadPayoutComprobante = (
  token: string,
  file: File,
): Promise<ApiResult<PayoutComprobante>> => uploadComprobante(token, file);

/**
 * POST /api/admin/payouts — registra el giro de una o varias sesiones.
 * El monto debe coincidir con el total calculado por el servidor.
 */
export async function createPayout(
  token: string,
  payload: CreatePayoutPayload,
): Promise<ApiResult<TutorPayoutBatch>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/payouts`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify(payload),
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as
        | { error?: string; expectedAmountCrc?: number }
        | null;
      switch (body?.error) {
        case "PAYOUT_ALREADY_SETTLED":
          return { ok: false, error: "Alguna de las sesiones ya fue girada al tutor." };
        case "PAYOUT_MIXED_TUTORS":
          return { ok: false, error: "Todas las sesiones deben ser del mismo tutor." };
        case "PAYOUT_CONFIRMATION_REUSED":
          return { ok: false, error: "Ese número de comprobante ya se usó en otro giro." };
        case "PAYOUT_AMOUNT_MISMATCH":
          return {
            ok: false,
            error: body.expectedAmountCrc
              ? `El monto no coincide: el total calculado es ₡${body.expectedAmountCrc.toLocaleString("es-CR")}.`
              : "El monto no coincide con el total de las sesiones.",
          };
        case "PAYOUT_PROOF_INVALID":
          return { ok: false, error: "El comprobante no es válido (PDF, JPG o PNG de hasta 5 MB)." };
        case "PAYOUT_INSUFFICIENT_BALANCE":
          return { ok: false, error: "El monedero del tutor no cubre el total del giro." };
        case "PAYOUT_TUTOR_WITHOUT_USER":
          return { ok: false, error: "El tutor no tiene cuenta vinculada: no hay monedero que debitar." };
        case "PAYOUT_RESERVATION_NOT_PAYOUTABLE":
          return { ok: false, error: "Alguna sesión no está completada o no tiene crédito pendiente." };
        case "PAYOUT_EMPTY_SELECTION":
          return { ok: false, error: "Selecciona al menos una sesión." };
        default:
          return { ok: false, error: "No se pudo registrar el giro." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo registrar el giro." };
    }

    return { ok: true, data: (await res.json()) as TutorPayoutBatch };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * Abre el comprobante de un giro en una pestaña nueva.
 *
 * El endpoint exige `Authorization: Bearer`, así que un `<a href>` plano
 * recibiría 401: se descarga el blob con el token y se abre vía object URL.
 *
 * `scope` decide la ruta: el Admin usa `/api/admin/payouts/...` y el tutor
 * `/api/tutors/me/payouts/...` (que además filtra por dueño en el servidor).
 */
export async function openPayoutComprobante(
  token: string,
  batchId: string,
  scope: "admin" | "tutor" = "admin",
): Promise<{ ok: true } | { ok: false; error: string }> {
  const base = scope === "admin" ? "/api/admin/payouts" : "/api/tutors/me/payouts";
  try {
    const res = await fetch(`${BASE_URL}${base}/${batchId}/comprobante`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 404) {
      return { ok: false, error: "El giro no tiene comprobante adjunto." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo abrir el comprobante." };
    }

    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    window.open(url, "_blank", "noopener,noreferrer");
    // Se libera al cabo de un minuto: el visor ya cargó el contenido.
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
    return { ok: true };
  } catch {
    return { ok: false, error: "No se pudo abrir el comprobante." };
  }
}

/** GET /api/tutors/me/payouts — ganancias del tutor autenticado. */export async function fetchTutorEarnings(  token: string,
): Promise<ApiResult<TutorEarnings>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/payouts`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes un perfil de tutor asociado." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar tus ganancias." };
    }
    return { ok: true, data: (await res.json()) as TutorEarnings };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/admin/tutor-applications — cola pendiente de revisión (solo Admin). */export async function fetchAdminApplications(
  token: string,
): Promise<ApiResult<AdminTutorApplication[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/tutor-applications`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar la cola de verificación." };
    }

    const data = (await res.json()) as AdminTutorApplication[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PATCH /api/admin/tutor-applications/{id}/verify — aprueba o rechaza una
 * postulación. El rechazo exige motivo (validado también en el backend).
 */
export async function verifyApplication(
  token: string,
  id: string,
  decision: VerifyDecision,
  reason?: string,
): Promise<ApiResult<null>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/tutor-applications/${id}/verify`, {
      method: "PATCH",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify({ decision, reason: decision === "reject" ? reason ?? "" : null }),
    });

    if (res.status === 400) {
      return { ok: false, error: "El rechazo exige un motivo." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La postulación ya no existe." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    // Gate de documentos: aprobar sin los 3 tipos cargados → 409 con detalle.
    if (res.status === 409) {
      const body = (await res.json().catch(() => null)) as { detail?: string } | null;
      return {
        ok: false,
        error: body?.detail ?? "Faltan documentos de verificación para aprobar.",
      };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo registrar la decisión." };
    }

    return { ok: true, data: null };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Subida directa a Vercel Blob (ADR-009) ──────────────────────
//
// Vercel Functions rechaza cuerpos > 4.5 MB y los documentos admiten 5 MB, así
// que el navegador sube el archivo directo al store y el API .NET solo recibe
// la referencia (POST .../attach), validando los metadatos reales del blob.
// Si el store no está conectado (dev local sin BLOB_READ_WRITE_TOKEN) se cae
// al multipart clásico, que sigue funcionando contra LocalFileStorage.

const BLOB_ROUTE = "/api/blob/upload";

/** Caché de capacidad por carga de página: una sola sonda. */
let blobEnabled: boolean | null = null;

async function isBlobEnabled(): Promise<boolean> {
  if (blobEnabled !== null) return blobEnabled;
  try {
    const res = await fetch(BLOB_ROUTE);
    blobEnabled = res.ok ? Boolean(((await res.json()) as { enabled?: boolean }).enabled) : false;
  } catch {
    blobEnabled = false;
  }
  return blobEnabled;
}

/** `sub` del JWT (id del usuario). La firma la valida el API, no el cliente. */
function jwtSubject(token: string): string | null {
  try {
    const payload = token.split(".")[1];
    const claims = JSON.parse(atob(payload + "=".repeat(-payload.length % 4))) as { sub?: string };
    return claims.sub ?? null;
  } catch {
    return null;
  }
}

/**
 * Pathname del blob: `{userId}/<categoria>/<uuid><ext>`. El prefijo con el id
 * del usuario es lo que el API usa para rechazar blobs ajenos, y el UUID
 * evita colisiones sin depender de `addRandomSuffix`.
 */
function buildBlobPathname(token: string, segments: string[], file: File): string | null {
  const subject = jwtSubject(token);
  if (!subject) return null;

  const dot = file.name.lastIndexOf(".");
  const extension = dot >= 0 ? file.name.slice(dot).toLowerCase() : "";
  return `${subject.replace(/-/g, "").toLowerCase()}/${segments.join("/")}/${crypto.randomUUID()}${extension}`;
}

type DirectUploadOutcome =
  | { ok: true; pathname: string }
  | { ok: false; disabled: true }
  | { ok: false; disabled: false; error: string };

/** Sube el archivo directo al store usando el endpoint de tokens de Next. */
async function uploadDirect(
  token: string,
  pathname: string,
  file: File,
): Promise<DirectUploadOutcome> {
  try {
    const { upload } = await import("@vercel/blob/client");
    const blob = await upload(pathname, file, {
      access: "private",
      handleUploadUrl: BLOB_ROUTE,
      // El route verifica este JWT contra el API antes de firmar el token.
      clientPayload: token,
    });
    return { ok: true, pathname: blob.pathname };
  } catch {
    return {
      ok: false,
      disabled: false,
      error: "No se pudo subir el archivo al almacenamiento. Inténtalo de nuevo.",
    };
  }
}

// ── Documentos de verificación (espejo de TutorDocumentsController) ──

/**
 * POST /api/tutors/me/documents — sube un documento.
 * Preferente: subida directa al store + confirmación (`.../attach`).
 * Fallback: multipart clásico (dev local sin Blob).
 * Titulo/Identificacion reemplazan el archivo previo; Certificacion acumula (máx 5).
 */
export async function uploadTutorDocument(
  token: string,
  kind: TutorDocumentKindName,
  file: File,
): Promise<ApiResult<TutorDocumentItem>> {
  if (await isBlobEnabled()) {
    // {userId}/{kind}/{uuid}.{ext} — mismo esquema que genera el API .NET.
    const pathname = buildBlobPathname(token, [kind.toLowerCase()], file);
    if (pathname) {
      const direct = await uploadDirect(token, pathname, file);
      if (direct.ok) {
        const attached = await attachTutorDocument(token, kind, direct.pathname, file);
        if (attached) return attached;
      } else if (!direct.disabled) {
        return { ok: false, error: direct.error };
      }
    }
  }

  return uploadTutorDocumentMultipart(token, kind, file);
}

/** POST /api/tutors/me/documents/attach — confirma una subida directa. */
async function attachTutorDocument(
  token: string,
  kind: TutorDocumentKindName,
  pathname: string,
  file: File,
): Promise<ApiResult<TutorDocumentItem> | null> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/documents/attach`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        kind,
        storagePath: pathname,
        fileName: file.name,
        contentType: file.type,
        sizeBytes: file.size,
      }),
    });

    // 404/400/409 son señales de negocio: se devuelve null para que el caller
    // caiga al multipart y dé el mensaje específico de esa ruta.
    if (!res.ok) return null;

    const data = (await res.json()) as TutorDocumentItem;
    return { ok: true, data };
  } catch {
    return null;
  }
}

/** Camino multipart histórico (sigue vigente en local y como fallback). */
async function uploadTutorDocumentMultipart(
  token: string,
  kind: TutorDocumentKindName,
  file: File,
): Promise<ApiResult<TutorDocumentItem>> {
  try {
    const form = new FormData();
    form.append("kind", kind);
    form.append("file", file);

    const res = await fetch(`${BASE_URL}/api/tutors/me/documents`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });

    if (res.status === 400) {
      return {
        ok: false,
        error: "Formato o tamaño inválido: PDF/JPEG/PNG, ≤ 5 MB (certificaciones máx. 5).",
      };
    }
    if (res.status === 404) {
      return { ok: false, error: "No tienes una postulación de tutor activa." };
    }
    if (res.status === 409) {
      return {
        ok: false,
        error: "Tu postulación ya fue verificada; los documentos quedaron bloqueados.",
      };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo subir el documento. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as TutorDocumentItem;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/tutors/me/documents — metadatos de los documentos del tutor. */
export async function fetchTutorDocuments(
  token: string,
): Promise<ApiResult<TutorDocumentItem[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/documents`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 404) {
      return { ok: true, data: [] };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo consultar tus documentos." };
    }

    const data = (await res.json()) as TutorDocumentItem[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * GET /api/admin/tutor-documents/{id}/file — descarga el contenido como blob
 * URL para abrirlo en una pestaña nueva (solo Admin; el caller revoca la URL).
 */
export async function fetchTutorDocumentBlobUrl(
  token: string,
  id: string,
): Promise<ApiResult<string>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/tutor-documents/${id}/file`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo abrir el documento." };
    }

    const blob = await res.blob();
    return { ok: true, data: URL.createObjectURL(blob) };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Foto de perfil (espejo de TutorPhotosController) ────────────

/**
 * URL absoluta de la foto pública de un tutor (GET /api/tutors/{id}/photo).
 * El backend sirve la imagen sin autenticación; null-safe para tutores sin foto.
 */
export function tutorPhotoUrl(tutorId: string): string {
  return `${BASE_URL}/api/tutors/${tutorId}/photo`;
}

/**
 * POST /api/tutors/me/photo — sube o reemplaza la foto de perfil del tutor.
 * Preferente: subida directa al store + confirmación (`.../attach`);
 * fallback: multipart clásico. Devuelve la URL pública relativa.
 */
export async function uploadTutorPhoto(
  token: string,
  file: File,
): Promise<ApiResult<{ photoUrl: string }>> {
  if (await isBlobEnabled()) {
    const pathname = buildBlobPathname(token, ["photo"], file);
    if (pathname) {
      const direct = await uploadDirect(token, pathname, file);
      if (direct.ok) {
        const attached = await attachTutorPhoto(token, direct.pathname, file);
        if (attached) return attached;
      } else if (!direct.disabled) {
        return { ok: false, error: direct.error };
      }
    }
  }

  return uploadTutorPhotoMultipart(token, file);
}

/** POST /api/tutors/me/photo/attach — confirma una subida directa de la foto. */
async function attachTutorPhoto(
  token: string,
  pathname: string,
  file: File,
): Promise<ApiResult<{ photoUrl: string }> | null> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/photo/attach`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        storagePath: pathname,
        fileName: file.name,
        contentType: file.type,
        sizeBytes: file.size,
      }),
    });

    if (!res.ok) return null;

    const data = (await res.json()) as { photoUrl: string };
    return { ok: true, data };
  } catch {
    return null;
  }
}

/** Camino multipart histórico (sigue vigente en local y como fallback). */
async function uploadTutorPhotoMultipart(
  token: string,
  file: File,
): Promise<ApiResult<{ photoUrl: string }>> {
  try {
    const form = new FormData();
    form.append("file", file);

    const res = await fetch(`${BASE_URL}/api/tutors/me/photo`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });

    if (res.status === 400) {
      return {
        ok: false,
        error: "Imagen inválida: usa JPEG, PNG o WebP de hasta 5 MB.",
      };
    }
    if (res.status === 404) {
      return { ok: false, error: "No tienes un perfil de tutor activo." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo subir la foto. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as { photoUrl: string };
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Slots disponibles (espejo de SlotsController) ───────────────

/**
 * GET /api/tutors/{id}/slots?from=&to= — slots disponibles del tutor en el
 * rango [from, to) UTC. Por defecto: próximos 14 días desde ahora.
 */
export async function fetchTutorSlots(
  tutorId: string,
  token?: string,
): Promise<ApiResult<Slot[]>> {
  try {
    const headers: HeadersInit = token ? { Authorization: `Bearer ${token}` } : {};
    const res = await fetch(`${BASE_URL}/api/tutors/${tutorId}/slots`, { headers });

    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar los horarios del tutor." };
    }

    const data = (await res.json()) as Slot[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Reservas + pago SINPE (espejo de ReservationsController) ──────

export type CreateReservationPayload = {
  slotId: string;
  idempotencyKey: string;
  useWalletBalance?: boolean;
  /** Materia elegida (obligatoria; se valida contra las del tutor). */
  subject?: string;
};
export type SubmitComprobantePayload = {
  /** Número de referencia (opcional): vacío o null equivale a «sin número». */
  confirmationNumber: string | null;
  amountCrc: number;
  phone?: string | null;
  /** Archivo del comprobante (obligatorio): se sube antes con `uploadComprobante`. */
  comprobante?: PayoutComprobante | null;
};

/**
 * Bloque de sesiones continuas pagado con un solo comprobante SINPE.
 * `totalCrc` es lo que debe transferir el estudiante; el backend lo recalcula
 * sumando los precios de las sesiones del grupo.
 */
export type BookingGroup = {
  groupId: string;
  reservationIds: string[];
  /** ISO UTC. */
  startAt: string;
  /** ISO UTC. */
  endAt: string;
  sessionCount: number;
  totalCrc: number;
  /**
   * Comisión fija de servicio incluida en `totalCrc`. Se cobra una sola vez por
   * compra, aunque el bloque tenga varias sesiones.
   */
  platformFeeCrc: number;
  /** Precio de las sesiones sin el cargo de servicio (`totalCrc - platformFeeCrc`). */
  subtotalCrc: number;
};

export type CreateBookingBlockPayload = {
  /** Horas consecutivas (cualquier orden; el servidor las ordena). */
  slotIds: string[];
  idempotencyKey: string;
  useWalletBalance?: boolean;
  /** Materia elegida (obligatoria; se valida contra las del tutor). */
  subject?: string;
};

/**
 * POST /api/reservations/block — reserva 1..4 horas continuas de un tutor con
 * un solo pago. Todo o nada: si una hora está tomada, devuelve 409 y no crea nada.
 */
export async function createBookingBlock(
  token: string,
  payload: CreateBookingBlockPayload,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/block`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (res.status === 409) {
      return {
        ok: false,
        error: "Alguna de las horas ya fue reservada. Actualiza los horarios e inténtalo de nuevo.",
      };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "BLOCK_NOT_CONTIGUOUS":
          return { ok: false, error: "Las sesiones deben ser horas consecutivas sin huecos." };
        case "BLOCK_MIXED_TUTORS":
          return { ok: false, error: "Todas las sesiones deben ser del mismo tutor." };
        case "BLOCK_INVALID_COUNT":
          return { ok: false, error: "Puedes reservar entre 1 y 4 sesiones continuas." };
        default:
          return { ok: false, error: "El bloque seleccionado ya no está disponible." };
      }
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo crear la reserva. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** POST /api/reservations — crea reserva idempotente; devuelve 201 con PaymentInfo. */
export async function createReservation(
  token: string,
  payload: CreateReservationPayload,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (res.status === 409) {
      return { ok: false, error: "Este horario ya fue reservado por otro estudiante." };
    }
    if (res.status === 422) {
      return { ok: false, error: "El horario seleccionado ya no está disponible." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo crear la reserva. Inténtalo de nuevo." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/reservations — reservas del estudiante autenticado. */
export async function fetchMyReservations(token: string): Promise<ApiResult<Reservation[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar tus reservas." };
    }
    const data = (await res.json()) as Reservation[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/reservations/{id} — detalle de una reserva (polling del checkout). */
export async function fetchReservation(
  token: string,
  id: string,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${id}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 404) {
      return { ok: false, error: "La reserva ya no existe." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo consultar la reserva." };
    }
    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PUT /api/reservations/{id}/topics — guarda los temas de la sesión.
 *
 * Es independiente del comprobante: se envía antes o después y un fallo no
 * bloquea el pago (el checkout lo trata como best-effort con aviso).
 */
export async function updateReservationTopics(
  token: string,
  reservationId: string,
  topics: string,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/topics`, {
      method: "PUT",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify({ topics }),
    });

    if (res.status === 409) {
      return { ok: false, error: "La reserva ya no admite cambios." };
    }
    if (res.status === 422) {
      return { ok: false, error: "El texto de los temas supera los 300 caracteres." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron guardar los temas de la sesión." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** POST /api/reservations/{id}/comprobante — sube comprobante SINPE (queda en cola). */
export async function submitComprobante(
  token: string,
  reservationId: string,
  payload: SubmitComprobantePayload,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/comprobante`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (res.status === 409) {
      return { ok: false, error: "Este comprobante ya fue usado en otra reserva, o la reserva ya no espera pago." };
    }
    if (res.status === 422) {
      return { ok: false, error: "Los datos del comprobante no son válidos (monto, teléfono o vigencia)." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo subir el comprobante." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * Abre el comprobante de pago que subió el estudiante (solo Admin).
 *
 * El endpoint exige `Authorization: Bearer`, así que un `<a href>` recibiría 401:
 * se descarga el blob con el token y se abre vía object URL (GOTCHA-028).
 */
export async function openStudentComprobante(
  token: string,
  reservationId: string,
): Promise<{ ok: true } | { ok: false; error: string }> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/payments/${reservationId}/comprobante`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 404) {
      return { ok: false, error: "Esta reserva no tiene comprobante adjunto." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo abrir el comprobante." };
    }

    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    window.open(url, "_blank", "noopener,noreferrer");
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
    return { ok: true };
  } catch {
    return { ok: false, error: "No se pudo abrir el comprobante." };
  }
}

/** PATCH /api/reservations/{id}/cancel — cancela la reserva del estudiante. */
export async function cancelReservation(
  token: string,
  reservationId: string,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/cancel`, {
      method: "PATCH",
      headers: { Authorization: `Bearer ${token}` },
    });

    if (res.status === 409) {
      return { ok: false, error: "Esta reserva ya no se puede cancelar." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cancelar la reserva." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PATCH /api/reservations/{id}/tutor-cancel — el tutor cancela una sesión con
 * justificación obligatoria (10–300 caracteres). Si el estudiante ya había
 * pagado, el monto **íntegro** vuelve a su monedero: la causa es del tutor, así
 * que no aplica la ventana de anticipación del estudiante.
 *
 * Una sesión confirmada cuya hora ya pasó no se cancela: se completa (422).
 */
export async function cancelReservationByTutor(
  token: string,
  reservationId: string,
  reason: string,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/tutor-cancel`, {
      method: "PATCH",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ reason }),
    });

    if (res.status === 403) {
      return { ok: false, error: "Solo el tutor de esta sesión puede cancelarla." };
    }
    if (res.status === 409) {
      return { ok: false, error: "Esta sesión ya no se puede cancelar." };
    }
    if (res.status === 422) {
      return { ok: false, error: "La sesión ya terminó: complétala en lugar de cancelarla." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cancelar la sesión." };
    }

    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Cola admin de pagos (espejo de AdminPaymentsController) ────────

export type DecidePaymentDecision = "approve" | "reject";

/** GET /api/admin/payments — comprobantes pendientes de revisión. */
export async function fetchAdminPayments(token: string): Promise<ApiResult<AdminPayment[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/payments`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar la cola de pagos." };
    }
    const data = (await res.json()) as AdminPayment[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Ingresos de la plataforma (espejo de AdminRevenueController) ──

/** Origen de un ingreso: cargo fijo cobrado al estudiante o comisión al tutor. */
export type PlatformRevenueKind = "fee" | "commission";

/** Un movimiento de ingreso de la plataforma (una fila por reserva y origen). */
export type PlatformRevenueMovement = {
  reservationId: string;
  kind: PlatformRevenueKind;
  /** ISO UTC: cobro del pago (fee) o cierre de la sesión (commission). */
  occurredAt: string;
  tutorId: string;
  tutorName: string;
  studentName: string;
  /** Precio del tutor en esa sesión (sin el cargo fijo). */
  sessionPriceCrc: number;
  /** Monto que se queda la plataforma. */
  amountCrc: number;
};

/** Ingresos agrupados por mes (`yyyy-MM`, hora de Costa Rica). */
export type PlatformRevenueMonth = {
  month: string;
  feeCrc: number;
  commissionCrc: number;
  totalCrc: number;
};

/** Ingresos agrupados por tutor. */
export type PlatformRevenueTutor = {
  tutorId: string;
  tutorName: string;
  feeCrc: number;
  commissionCrc: number;
  movementCount: number;
  totalCrc: number;
};

/** Informe de ingresos (solo Admin). Montos en colones. */
export type PlatformRevenue = {
  /** `yyyy-MM-dd` del primer día consultado. */
  from: string;
  /** `yyyy-MM-dd` del último día consultado (inclusivo). */
  to: string;
  feeRevenueCrc: number;
  commissionRevenueCrc: number;
  /** Precio de las sesiones que originaron esos ingresos (cada reserva una vez). */
  tutorSalesCrc: number;
  totalRevenueCrc: number;
  page: number;
  pageSize: number;
  totalCount: number;
  items: PlatformRevenueMovement[];
  months: PlatformRevenueMonth[];
  tutors: PlatformRevenueTutor[];
};

/**
 * GET /api/admin/revenue — cargos fijos y comisiones del rango (solo Admin).
 * Sin fechas el backend devuelve los últimos 6 meses; el rango máximo es de 3 años.
 */
export async function fetchPlatformRevenue(
  token: string,
  params: { from?: string; to?: string; page?: number; pageSize?: number } = {},
): Promise<ApiResult<PlatformRevenue>> {
  const search = new URLSearchParams();
  if (params.from) search.set("from", params.from);
  if (params.to) search.set("to", params.to);
  if (params.page !== undefined) search.set("page", String(params.page));
  if (params.pageSize !== undefined) search.set("pageSize", String(params.pageSize));
  const qs = search.toString();

  try {
    const res = await fetch(`${BASE_URL}/api/admin/revenue${qs ? `?${qs}` : ""}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 422) {
      return { ok: false, error: "El rango de fechas no es válido (máximo 3 años)." };
    }
    if (res.status === 404) {
      return {
        ok: false,
        error:
          "El servidor del API no reconoce la ruta del informe (404). Revisa que el API " +
          "desplegado sea la versión más reciente.",
      };
    }
    if (!res.ok) {
      return { ok: false, error: `No se pudo cargar el informe de ingresos (error ${res.status}).` };
    }
    const data = (await res.json()) as PlatformRevenue;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** PATCH /api/admin/payments/{reservationId} — aprueba o rechaza un comprobante. */
export async function decidePayment(
  token: string,
  reservationId: string,
  decision: DecidePaymentDecision,
  reason?: string,
): Promise<ApiResult<null>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/payments/${reservationId}`, {
      method: "PATCH",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify({ decision, reason: decision === "reject" ? reason ?? "" : null }),
    });

    if (res.status === 400) {
      return { ok: false, error: "El rechazo exige un motivo." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La reserva ya no existe." };
    }
    if (res.status === 409) {
      return { ok: false, error: "La reserva ya no está esperando pago." };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo registrar la decisión." };
    }
    return { ok: true, data: null };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Disponibilidad del tutor (espejo de AvailabilityController) ────

/** Regla semanal de disponibilidad (franja local CR en un día de la semana). */
export type AvailabilityRule = {
  /** 0=domingo … 6=sábado (igual que Date.getDay). */
  weekday: number;
  /** "HH:mm" hora local (zona del tutor; incluida). */
  startLocal: string;
  /** "HH:mm" hora local (zona del tutor; excluida). */
  endLocal: string;
  /** true = se repite todas las semanas; false = aplica una sola vez (fecha ancla). */
  isRecurring: boolean;
  /** Fecha local (YYYY-MM-DD) en la que aplica una franja no recurrente. */
  anchorDate: string | null;
};

/** Día de excepción (feriado/vacaciones): no se generan cupos esa fecha. */
export type AvailabilityException = {
  /** Fecha local (YYYY-MM-DD) en la zona del tutor. */
  date: string;
  reason: string | null;
};

/** Configuración completa de la agenda del tutor (GET/PUT me/availability). */
export type AvailabilitySettings = {
  /** Zona horaria IANA en la que el tutor define sus franjas. */
  timeZoneId: string;
  /** Interruptor maestro: false = el horario semanal no genera cupos. */
  weeklyEnabled: boolean;
  rules: AvailabilityRule[];
  exceptions: AvailabilityException[];
};

/** Zonas horarias ofrecidas en el selector del portal (espejo del backend). */
export const SUPPORTED_TIME_ZONES = [
  { id: "America/Costa_Rica", label: "Costa Rica (GMT-6)" },
  { id: "America/Mexico_City", label: "México (GMT-6)" },
  { id: "America/Bogota", label: "Colombia (GMT-5)" },
  { id: "America/Lima", label: "Perú (GMT-5)" },
  { id: "America/Guatemala", label: "Guatemala (GMT-6)" },
  { id: "America/New_York", label: "Nueva York (GMT-5/-4)" },
  { id: "America/Chicago", label: "Chicago (GMT-6/-5)" },
  { id: "America/Los_Angeles", label: "Los Ángeles (GMT-8/-7)" },
  { id: "Europe/Madrid", label: "España (GMT+1/+2)" },
  { id: "UTC", label: "UTC" },
] as const;

/** Zona de negocio por defecto (la misma que `Tutor.TimeZoneId`). */
export const DEFAULT_TIME_ZONE = "America/Costa_Rica";

/**
 * Etiqueta legible de una zona IANA, para mostrar junto al motor de reserva.
 * Una zona desconocida devuelve el propio id (nunca queda vacío).
 */
export function timeZoneLabelOf(timeZoneId: string | null | undefined): string {
  const id = timeZoneId?.trim() || DEFAULT_TIME_ZONE;
  return SUPPORTED_TIME_ZONES.find((z) => z.id === id)?.label ?? id;
}

/** GET /api/tutors/me/availability — configuración completa de la agenda. */
export async function fetchAvailability(
  token: string,
): Promise<ApiResult<AvailabilitySettings>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/availability`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Este panel es solo para tutores verificados." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar tu disponibilidad." };
    }
    const data = (await res.json()) as AvailabilitySettings;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PUT /api/tutors/me/availability — reemplazo completo de la configuración
 * (zona horaria, toggle maestro, franjas y excepciones). Al cambiar la zona
 * horaria, los cupos se regeneran en la zona seleccionada.
 */
export async function replaceAvailability(
  token: string,
  settings: AvailabilitySettings,
): Promise<ApiResult<null>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/availability`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({
        timeZoneId: settings.timeZoneId,
        weeklyEnabled: settings.weeklyEnabled,
        rules: settings.rules,
        exceptions: settings.exceptions,
      }),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Este panel es solo para tutores verificados." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      if (body?.error === "AVAILABILITY_OVERLAP") {
        return { ok: false, error: "Tienes franjas que se traslapan o duplicadas el mismo día." };
      }
      if (body?.error === "AVAILABILITY_INVALID_TIMEZONE") {
        return { ok: false, error: "La zona horaria seleccionada no es válida." };
      }
      if (body?.error === "AVAILABILITY_INVALID_EXCEPTIONS") {
        return { ok: false, error: "Las excepciones deben ser fechas de hoy en adelante y no repetirse." };
      }
      return { ok: false, error: "Hay franjas inválidas (inicio ≥ fin o minutos distintos de :00)." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar tu disponibilidad." };
    }
    return { ok: true, data: null };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Reglas de reserva de la plataforma (espejo de BookingRulesController) ──

/**
 * Reglas de reserva definidas por el Admin (fila única en BD). Cada regla es
 * opcional: null = el Admin no la definió (no se muestra en el portal del
 * tutor y la lógica del backend usa el default de BOOKING_RULES_DEFAULTS).
 */
export type BookingRules = {
  /** Anticipación mínima de cancelación (horas; default 12). */
  cancellationNoticeHours: number | null;
  /** Ventana para subir el comprobante SINPE (minutos; default 60). */
  paymentWindowMinutes: number | null;
  /** Duración de los slots (minutos; default 60; aún sin efecto en la generación). */
  slotDurationMinutes: number | null;
  /** Horizonte máximo de reserva (días; default 14). */
  bookingHorizonDays: number | null;
  /** Comisión de la plataforma en % (default 10). No se aplica retroactivamente. */
  platformCommissionPercent: number | null;
  /**
   * Comisión fija de servicio que se suma al total del estudiante (CRC).
   * `null` = sin cargo (no se muestra en la reserva ni en el checkout).
   */
  platformFeeCrc: number | null;
  /** Descripción del cargo fijo que ve el estudiante (obligatoria si hay monto). */
  platformFeeDescription: string | null;
  /** Última actualización (ISO UTC). */
  updatedAt: string;
};

/** Valores editables (para el PUT del Admin). */
export type BookingRulesInput = Pick<
  BookingRules,
  | "cancellationNoticeHours"
  | "paymentWindowMinutes"
  | "slotDurationMinutes"
  | "bookingHorizonDays"
  | "platformCommissionPercent"
  | "platformFeeCrc"
  | "platformFeeDescription"
>;

/** Defaults de plataforma cuando una regla quedó sin definir (espejo del backend). */
export const BOOKING_RULES_DEFAULTS = {
  cancellationNoticeHours: 12,
  paymentWindowMinutes: 60,
  slotDurationMinutes: 60,
  bookingHorizonDays: 14,
  platformCommissionPercent: 10,
  platformFeeCrc: null,
  platformFeeDescription: null,
  /** Monto máximo del cargo fijo (espejo de BookingRulesDefaults). */
  maxPlatformFeeCrc: 100_000,
  /** Longitud máxima de la descripción del cargo (espejo de la columna). */
  maxPlatformFeeDescriptionLength: 120,
} as const;

/** GET /api/booking-rules — reglas vigentes (endpoint público, sin PII). */
export async function fetchBookingRules(): Promise<ApiResult<BookingRules>> {
  try {
    const res = await fetch(`${BASE_URL}/api/booking-rules`);
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar las reglas de reserva." };
    }
    const data = (await res.json()) as BookingRules;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PUT /api/admin/booking-rules — define las reglas de reserva (solo Admin).
 * Campos null = dejar sin definir (usa el default y no se muestra al tutor).
 */
export async function updateBookingRules(
  token: string,
  rules: BookingRulesInput,
): Promise<ApiResult<BookingRules>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/booking-rules`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify(rules),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "BOOKING_RULES_INVALID_CANCELLATION_NOTICE":
          return { ok: false, error: "La anticipación mínima debe estar entre 0 y 168 horas." };
        case "BOOKING_RULES_INVALID_PAYMENT_WINDOW":
          return { ok: false, error: "La ventana de pago SINPE debe estar entre 15 y 240 minutos." };
        case "BOOKING_RULES_INVALID_SLOT_DURATION":
          return { ok: false, error: "La duración de slots debe estar entre 15 y 180 minutos." };
        case "BOOKING_RULES_INVALID_HORIZON":
          return { ok: false, error: "La ventana máxima de reserva debe estar entre 1 y 56 días." };
        case "BOOKING_RULES_INVALID_COMMISSION":
          return { ok: false, error: "La comisión debe estar entre 0 y 50 %." };
        case "BOOKING_RULES_INVALID_FEE":
          return { ok: false, error: "El cargo de servicio debe estar entre 0 y ₡100 000." };
        case "BOOKING_RULES_INVALID_FEE_DESCRIPTION":
          return { ok: false, error: "Escribe una descripción para el cargo de servicio." };
        default:
          return { ok: false, error: "Hay valores fuera de los rangos permitidos." };
      }
    }
    if (res.status === 404) {
      // Ruta inexistente: casi siempre un API desplegado desactualizado o una
      // URL base mal configurada, no un problema de los datos enviados.
      return {
        ok: false,
        error:
          "El servidor del API no reconoce la ruta de las reglas (404). Revisa que el API " +
          "desplegado sea la versión más reciente y que NEXT_PUBLIC_API_URL apunte a él.",
      };
    }
    if (!res.ok) {
      return { ok: false, error: `No se pudieron guardar las reglas (error ${res.status}).` };
    }
    const data = (await res.json()) as BookingRules;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Cuenta SINPE de plataforma (espejo de SinpeAccountController) ──

/**
 * Cuenta SINPE Móvil publicada al estudiante en el checkout. La configura el
 * Admin (número, titular y motivo); el número sigue validándose en el arranque
 * de la API como red de seguridad.
 */
export type SinpeAccount = {
  receptorPhone: string;
  receptorName: string;
  paymentReason: string;
  /** Última actualización (ISO UTC); fecha mínima si nunca se configuró. */
  updatedAt: string;
};

/** Cuerpo del PUT /api/admin/sinpe-account. */
export type SinpeAccountInput = Pick<
  SinpeAccount,
  "receptorPhone" | "receptorName" | "paymentReason"
>;

/** Valores que usaba el código antes de ser configurable (respaldo de UI). */
export const SINPE_ACCOUNT_DEFAULTS: SinpeAccountInput = {
  receptorPhone: "",
  receptorName: "TutHoras Centroamérica S.A.",
  paymentReason: "AURALEARN-TUTORIA",
};

/** GET /api/sinpe-account — cuenta vigente (endpoint público, sin PII). */
export async function fetchSinpeAccount(): Promise<ApiResult<SinpeAccount>> {
  try {
    const res = await fetch(`${BASE_URL}/api/sinpe-account`);
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar la cuenta SINPE." };
    }
    const data = (await res.json()) as SinpeAccount;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** PUT /api/admin/sinpe-account — configura la cuenta SINPE (solo Admin). */
export async function updateSinpeAccount(
  token: string,
  account: SinpeAccountInput,
): Promise<ApiResult<SinpeAccount>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/sinpe-account`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify(account),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as { error?: string } | null;
      switch (body?.error) {
        case "SINPE_ACCOUNT_INVALID_PHONE":
          return { ok: false, error: "El número receptor debe tener exactamente 8 dígitos." };
        case "SINPE_ACCOUNT_INVALID_NAME":
          return { ok: false, error: "El nombre del titular debe tener entre 3 y 120 caracteres." };
        case "SINPE_ACCOUNT_INVALID_REASON":
          return { ok: false, error: "El motivo debe tener entre 3 y 40 caracteres." };
        default:
          return { ok: false, error: "Hay valores inválidos en la cuenta SINPE." };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar la cuenta SINPE." };
    }
    const data = (await res.json()) as SinpeAccount;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Perfil del tutor autenticado (espejo de TutorProfileController) ──

/** GET /api/tutors/me/profile — datos de alta del tutor autenticado. */
export async function fetchTutorProfile(
  token: string,
): Promise<ApiResult<TutorProfile>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/profile`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 404) {
      return { ok: false, error: "No tienes un perfil de tutor. Postula en /postular." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar tu perfil de tutor." };
    }
    const data = (await res.json()) as TutorProfile;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PUT /api/tutors/me/profile — actualiza los datos de alta del tutor.
 * Devuelve el estado canónico del perfil tras la escritura.
 */
export async function updateTutorProfile(
  token: string,
  payload: UpdateTutorProfilePayload,
): Promise<ApiResult<TutorProfile>> {
  try {
    const res = await fetch(`${BASE_URL}/api/tutors/me/profile`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify(payload),
    });
    if (res.status === 400) {
      return { ok: false, error: "Datos inválidos: revisa título, materias y tarifas." };
    }
    if (res.status === 404) {
      return { ok: false, error: "No tienes un perfil de tutor. Postula en /postular." };
    }
    if (res.status === 409) {
      return {
        ok: false,
        error: "Tu postulación fue rechazada: reenvíala desde /postular para actualizar tus datos.",
      };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar tu perfil." };
    }
    const data = (await res.json()) as TutorProfile;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Monedero del estudiante (espejo de WalletController) ───────────

/** GET /api/wallet — saldo actual del monedero del estudiante. */
export async function fetchWallet(token: string): Promise<ApiResult<WalletBalance>> {
  try {
    const res = await fetch(`${BASE_URL}/api/wallet`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar tu monedero." };
    }
    const data = (await res.json()) as WalletBalance;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Panel del tutor (espejo de ReservationsController) ─────────────

/** GET /api/reservations/tutor-sessions — sesiones que imparte el tutor autenticado. */
export async function fetchTutorSessions(token: string): Promise<ApiResult<Reservation[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/tutor-sessions`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Este panel es solo para tutores verificados." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar tus sesiones." };
    }
    const data = (await res.json()) as Reservation[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** PATCH /api/reservations/{id}/complete — el tutor cierra la sesión (liquidación). */
export async function completeSession(
  token: string,
  reservationId: string,
): Promise<ApiResult<null>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/complete`, {
      method: "PATCH",
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Solo el tutor de esta sesión puede completarla." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La sesión ya no existe." };
    }
    if (res.status === 409) {
      return { ok: false, error: "La sesión no está confirmada." };
    }
    if (res.status === 422) {
      return { ok: false, error: "La sesión aún no termina." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo completar la sesión." };
    }
    return { ok: true, data: null };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * POST /api/reservations/{id}/meet — reintenta crear el enlace de la sesión
 * cuando la creación automática al confirmar el pago falló (ADR-017).
 * Solo Admin o el tutor dueño; idempotente.
 */
export async function retryMeetLink(
  token: string,
  reservationId: string,
): Promise<ApiResult<Reservation>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reservations/${reservationId}/meet`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Solo el admin o el tutor de la sesión pueden generar el enlace." };
    }
    if (res.status === 409) {
      return { ok: false, error: "La reserva aún no está confirmada." };
    }
    if (res.status === 503) {
      return { ok: false, error: "La videollamada no está configurada en la plataforma." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La reserva ya no existe." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo generar el enlace de la sesión." };
    }
    const data = (await res.json()) as Reservation;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/reviews/tutor/{tutorId} — reseñas públicas paginadas del tutor. */
export async function fetchTutorReviews(
  tutorId: string,
  page = 1,
  pageSize = 10,
): Promise<ApiResult<PagedResult<Review>>> {
  try {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    const res = await fetch(`${BASE_URL}/api/reviews/tutor/${tutorId}?${params}`);
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar las reseñas." };
    }
    const data = (await res.json()) as PagedResult<Review>;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** GET /api/reviews/mine — reseñas escritas por el estudiante autenticado. */
export async function fetchMyReviews(token: string): Promise<ApiResult<MyReview[]>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reviews/mine`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudieron cargar tus reseñas." };
    }
    const data = (await res.json()) as MyReview[];
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** POST /api/reviews — califica una sesión finalizada. */
export async function createReview(
  token: string,
  payload: CreateReviewPayload,
): Promise<ApiResult<MyReview>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reviews`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Solo el estudiante de esta sesión puede calificarla." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La sesión ya no existe." };
    }
    if (res.status === 409) {
      return { ok: false, error: "Esta sesión ya tiene una reseña." };
    }
    if (res.status === 422) {
      return {
        ok: false,
        error: "Todavía no puedes calificar esta sesión: debe haber terminado.",
      };
    }
    if (res.status === 400) {
      return {
        ok: false,
        error: "Revisa la calificación: de 1 a 5 estrellas y el comentario de 10 a 1000 caracteres.",
      };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo publicar la reseña. Inténtalo de nuevo." };
    }
    const data = (await res.json()) as MyReview;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** PUT /api/reviews/{id} — edita una reseña propia (24 h desde su creación). */
export async function updateReview(
  token: string,
  reviewId: string,
  payload: UpdateReviewPayload,
): Promise<ApiResult<MyReview>> {
  try {
    const res = await fetch(`${BASE_URL}/api/reviews/${reviewId}`, {
      method: "PUT",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "Solo el autor puede editar esta reseña." };
    }
    if (res.status === 404) {
      return { ok: false, error: "La reseña ya no existe." };
    }
    if (res.status === 409) {
      return { ok: false, error: "El plazo de 24 horas para editar ya venció." };
    }
    if (res.status === 400) {
      return {
        ok: false,
        error: "Revisa la calificación: de 1 a 5 estrellas y el comentario de 10 a 1000 caracteres.",
      };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo actualizar la reseña. Inténtalo de nuevo." };
    }
    const data = (await res.json()) as MyReview;
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Contenido de la página de inicio (espejo de LandingController) ──────

/**
 * GET /api/landing — documento de contenido de la portada (endpoint público).
 * Devuelve los textos por defecto mientras el Admin no guarde los suyos.
 *
 * `no-store`: lo consume el editor, que debe ver siempre el documento vigente.
 * La portada (server component) usa su propia ventana ISR de 60 s.
 */
export async function fetchLandingContent(): Promise<ApiResult<LandingContent>> {
  try {
    const res = await fetch(`${BASE_URL}/api/landing`, { cache: "no-store" });
    if (!res.ok) {
      return { ok: false, error: "No se pudo cargar el contenido de la página de inicio." };
    }
    const data = (await res.json()) as LandingContent;
    return { ok: true, data: normalizeLandingContent(data) };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * PUT /api/admin/landing — reemplaza el contenido completo (solo Admin).
 * El servidor valida secciones, iconos, tonos, enlaces y longitudes.
 */
export async function updateLandingContent(
  token: string,
  content: LandingContent,
): Promise<ApiResult<LandingContent>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/landing`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify(content),
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 422) {
      const body = (await res.json().catch(() => null)) as
        | { error?: string; message?: string; errors?: ApiFieldError[] }
        | null;
      // Los errores por campo viajan aparte del mensaje: la UI los pinta junto
      // al bloque afectado en vez de un texto genérico.
      const fieldErrors = body?.errors ?? [];
      switch (body?.error) {
        case "LANDING_CONTENT_INVALID_SECTIONS":
          return { ok: false, error: "Deben estar todas las secciones y la portada no se puede ocultar.", fieldErrors };
        case "LANDING_CONTENT_INVALID_COUNT":
          return { ok: false, error: body?.message ?? "Hay una lista con demasiados o muy pocos elementos.", fieldErrors };
        case "LANDING_CONTENT_INVALID_ICON":
          return { ok: false, error: "Hay un icono que no está en el catálogo permitido.", fieldErrors };
        case "LANDING_CONTENT_INVALID_TONE":
          return { ok: false, error: "Hay un color que no está en la lista permitida.", fieldErrors };
        case "LANDING_CONTENT_INVALID_VARIANT":
          return { ok: false, error: "Una tarjeta tiene una variante no permitida.", fieldErrors };
        case "LANDING_CONTENT_INVALID_HREF":
          return {
            ok: false,
            error:
              "En el menú y el pie se admiten rutas internas («/tutores»), anclas («#seccion») o URLs https://…; el buscador solo rutas internas.",
            fieldErrors,
          };
        case "LANDING_CONTENT_INVALID_LENGTH":
          return { ok: false, error: body?.message ?? "Algún texto es obligatorio o supera el largo permitido.", fieldErrors };
        default:
          return { ok: false, error: body?.message ?? "El contenido tiene valores no válidos.", fieldErrors };
      }
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo guardar el contenido de la página." };
    }
    const data = (await res.json()) as LandingContent;
    return { ok: true, data: normalizeLandingContent(data) };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Imagen del recuadro del hero ────────────────────────────────

/**
 * Ruta pública de la imagen vigente del hero (la sirve el API, sin auth).
 *
 * `version` (normalmente la ruta del storage) se añade como query para
 * invalidar la caché del navegador y del `[ResponseCache]` del API cuando el
 * Admin reemplaza la imagen.
 */
export function landingHeroImageUrl(version?: string | null): string {
  const base = `${BASE_URL}/api/landing/hero-image`;
  return version ? `${base}?v=${encodeURIComponent(version)}` : base;
}

/**
 * POST /api/admin/landing/hero-image — sube la imagen del recuadro (Admin).
 *
 * Preferente: subida directa al store + ruta relativa (evita el límite de
 * 4.5 MB de Vercel Functions). Respaldo: multipart contra el API .NET, que
 * funciona en dev local con `LocalFileStorage`.
 *
 * Devuelve la ruta a persistir en `hero.showcase.imagePath`; el documento se
 * guarda aparte con el botón «Guardar cambios».
 */
export async function uploadLandingHeroImage(
  token: string,
  file: File,
): Promise<ApiResult<{ storagePath: string }>> {
  if (await isBlobEnabled()) {
    const pathname = buildBlobPathname(token, ["landing"], file);
    if (pathname) {
      const direct = await uploadDirect(token, pathname, file);
      if (direct.ok) {
        // El store no confirma nada al cliente: el API comprueba que el blob
        // exista de verdad antes de aceptar la ruta (si no, el hero mostraría
        // una imagen rota sin error al guardar).
        const confirmed = await confirmLandingHeroImage(
          token,
          direct.pathname,
          file.size,
          file.type,
        );
        if (confirmed.ok) return confirmed;
        return { ok: false, error: confirmed.error };
      }
      if (!direct.disabled) return { ok: false, error: direct.error };
    }
  }

  try {
    const form = new FormData();
    form.append("file", file);
    const res = await fetch(`${BASE_URL}/api/admin/landing/hero-image`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (res.status === 400) {
      return { ok: false, error: "Imagen inválida: usa JPEG, PNG o WebP de hasta 5 MB." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo subir la imagen." };
    }
    const data = (await res.json()) as { storagePath: string };
    return { ok: true, data };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/** POST /api/admin/landing/hero-image/attach — confirma una subida directa. */
async function confirmLandingHeroImage(
  token: string,
  storagePath: string,
  sizeBytes: number,
  contentType: string,
): Promise<ApiResult<{ storagePath: string }>> {
  try {
    const res = await fetch(`${BASE_URL}/api/admin/landing/hero-image/attach`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({ storagePath, sizeBytes, contentType }),
    });
    if (res.status === 400) {
      return {
        ok: false,
        error:
          "La imagen no se guardó en el almacenamiento. Revisa la conexión del store e inténtalo de nuevo.",
      };
    }
    if (res.status === 401) {
      return { ok: false, error: "Tu sesión expiró. Vuelve a iniciar sesión." };
    }
    if (res.status === 403) {
      return { ok: false, error: "No tienes permisos de administrador." };
    }
    if (!res.ok) {
      return { ok: false, error: "No se pudo confirmar la imagen subida." };
    }
    return { ok: true, data: (await res.json()) as { storagePath: string } };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

// ── Pizarra colaborativa (add-on de Google Meet) — ADR-026/027 ─────

/**
 * Traduce los códigos del contrato `{ error }` a mensajes accionables. Sin esto,
 * el usuario vería «error 422» al abrir una pizarra que aún no está en ventana.
 */
function describeWhiteboardError(code: string | null, status: number): string {
  switch (code) {
    case "WHITEBOARD_ROOM_NOT_FOUND":
      return "Esta pizarra no pertenece a tu reserva.";
    case "WHITEBOARD_RESERVATION_NOT_CONFIRMED":
      return "La pizarra se habilita cuando el pago de la sesión está confirmado.";
    case "WHITEBOARD_OUTSIDE_WINDOW":
      return "La pizarra abre 15 minutos antes de la sesión y cierra 2 horas después.";
    case "WHITEBOARD_ACCOUNT_NOT_LINKED":
      return "Alguno de los participantes no entró con Google. Sin esa identidad no se puede sincronizar.";
    case "WHITEBOARD_STORE_UNAVAILABLE":
      return "La pizarra no está disponible en este momento. Avisa al equipo.";
    case "WHITEBOARD_EVENTS_TOO_LARGE":
      return "La sesión dibujó demasiado para guardarse de una vez.";
    case "WHITEBOARD_EVENTS_OUT_OF_ORDER":
      return "El registro del lienzo llegó desordenado; se guardará lo que ya está en la sala.";
    case "WHITEBOARD_INVALID_REQUEST":
      return "El servidor no entendió la petición de la pizarra.";
    case "WHITEBOARD_SESSION_NOT_SAVED":
      return "Esta sesión no tiene una pizarra guardada.";
    default:
      return status === 401
        ? "Tu sesión expiró. Vuelve a iniciar sesión."
        : "No se pudo completar la operación de la pizarra.";
  }
}

/**
 * POST /api/whiteboard/rooms — abre (o recupera) la sala de una reserva.
 *
 * Es idempotente: el panel lateral y el main stage lo llaman por separado y el
 * segundo no falla. El servidor valida la participación y escribe el *grant* que
 * leen las reglas del transporte.
 */
export async function createWhiteboardRoom(
  token: string,
  reservationId: string,
): Promise<ApiResult<WhiteboardRoom>> {
  try {
    const res = await fetch(`${BASE_URL}/api/whiteboard/rooms`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      // Se envían los dos alias a propósito: el escenario principal solo conoce el
      // identificador que viajó en `additionalData` (formato "N", sin guiones) y el
      // servidor acepta cualquiera de los dos nombres con cualquier formato de GUID.
      // `web` y `api` se despliegan por separado, así que tolerar ambos lados evita
      // que un desfase de versiones rompa la apertura de la sala.
      body: JSON.stringify({ reservationId, roomId: reservationId }),
    });

    if (!res.ok) {
      const body = (await res.json().catch(() => ({}))) as {
        error?: string;
        details?: { field?: string; messages?: string[] }[];
      };

      // Un 400 de `[ApiController]` sin detalle es indepurable; si el servidor
      // explica qué campo falló, se muestra.
      const fieldDetail = body.details
        ?.map((detail) => [detail.field, ...(detail.messages ?? [])].filter(Boolean).join(": "))
        .filter(Boolean)
        .join(" · ");

      return {
        ok: false,
        error: fieldDetail
          ? `${describeWhiteboardError(body.error ?? null, res.status)} (${fieldDetail})`
          : describeWhiteboardError(body.error ?? null, res.status),
      };
    }

    return { ok: true, data: (await res.json()) as WhiteboardRoom };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * POST /api/whiteboard/rooms/{roomId}/finalize — guarda el log y cierra la sala.
 *
 * Idempotente en el servidor: reintentar con el mismo log devuelve la sesión ya
 * guardada sin duplicarla.
 */
export async function finalizeWhiteboardRoom(
  token: string,
  roomId: string,
  events: WhiteboardEvent[],
): Promise<ApiResult<WhiteboardSession>> {
  try {
    const res = await fetch(`${BASE_URL}/api/whiteboard/rooms/${roomId}/finalize`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
      body: JSON.stringify({ events }),
    });

    if (!res.ok) {
      const body = (await res.json().catch(() => ({}))) as { error?: string };
      return { ok: false, error: describeWhiteboardError(body.error ?? null, res.status) };
    }

    return { ok: true, data: (await res.json()) as WhiteboardSession };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}

/**
 * GET /api/whiteboard/sessions/{reservationId} — pizarra **ya guardada** de una
 * sesión pasada, con su log completo.
 *
 * No confundir con `createWhiteboardRoom`, que **reabre** la sala del transporte.
 * Este solo lee lo persistido.
 */
export async function getStoredWhiteboard(
  token: string,
  reservationId: string,
): Promise<ApiResult<WhiteboardStoredSession>> {
  try {
    const res = await fetch(`${BASE_URL}/api/whiteboard/sessions/${reservationId}`, {
      headers: { Authorization: `Bearer ${token}` },
    });

    if (!res.ok) {
      const body = (await res.json().catch(() => ({}))) as { error?: string };
      return { ok: false, error: describeWhiteboardError(body.error ?? null, res.status) };
    }

    return { ok: true, data: (await res.json()) as WhiteboardStoredSession };
  } catch {
    return { ok: false, error: "No se pudo conectar con el servidor" };
  }
}
