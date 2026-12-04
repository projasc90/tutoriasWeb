"use client";

/**
 * Avatar del usuario autenticado para el header.
 *
 * Orden de prioridad:
 *   1. Tutor: su foto de perfil propia (`/api/tutors/{id}/photo`), que sube
 *      desde `/tutor/perfil` y forma parte del producto.
 *   2. Cualquier rol: la foto del proveedor externo (`users.photo_url`, claim
 *      `picture` de Google, ya verificada por el backend).
 *   3. Sin foto: la UI muestra las iniciales (lo resuelve el componente).
 *
 * La foto del tutor se consulta al montar el header: la URL pública no cambia
 * al reemplazarla, así que se versiona con la marca de la consulta para no
 * servir una imagen cacheada. Sin caché de módulo: el header se remonta en cada
 * navegación y así refleja un cambio de foto sin esperar a recargar.
 */

import { useEffect, useState } from "react";
import { fetchTutorProfile, tutorPhotoUrl } from "@/lib/api";
import type { StoredSession } from "@/lib/auth";

export function useUserAvatar(session: StoredSession | null): { photoUrl: string | null } {
  const token = session?.token ?? null;
  const role = session?.role ?? null;
  const googlePhoto = session?.photoUrl ?? null;

  const [tutorPhoto, setTutorPhoto] = useState<string | null>(null);

  useEffect(() => {
    if (!token || role !== "Tutor") return;

    let cancelled = false;
    void (async () => {
      const result = await fetchTutorProfile(token);
      if (cancelled) return;

      setTutorPhoto(
        result.ok && result.data.photoUrl
          ? `${tutorPhotoUrl(result.data.id)}?v=${Date.now()}`
          : null,
      );
    })();

    return () => {
      cancelled = true;
    };
  }, [token, role]);

  return { photoUrl: tutorPhoto ?? googlePhoto };
}

