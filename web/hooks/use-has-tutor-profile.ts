"use client";

/**
 * Sonda: ¿el usuario autenticado tiene perfil de tutor?
 *
 * La usa el menú del header para mostrar (o no) el grupo «Mi panel de tutor» a
 * un Admin. `GET /api/tutors/me/profile` responde 404 cuando no existe perfil,
 * así que basta con saber si la petición tuvo éxito.
 *
 * El resultado se cachea en memoria por token: el menú se monta en todas las
 * páginas y no tiene sentido repetir la sonda en cada navegación. El estado
 * guarda el token al que corresponde y se reajusta durante el render (patrón
 * recomendado por React) cuando cambia la sesión; el efecto solo hace la
 * petición y su setState vive en el callback async.
 */

import { useEffect, useState } from "react";
import { fetchTutorProfile } from "@/lib/api";

const cache = new Map<string, boolean>();

type Result = { token: string | null; has: boolean };

export function useHasTutorProfile(token: string | null): boolean {
  const [result, setResult] = useState<Result>(() => ({
    token,
    has: token ? (cache.get(token) ?? false) : false,
  }));

  // Cambio de sesión: se recalcula durante el render, sin efecto intermedio.
  if (result.token !== token) {
    setResult({ token, has: token ? (cache.get(token) ?? false) : false });
  }

  useEffect(() => {
    if (!token || cache.has(token)) return;

    let cancelled = false;
    (async () => {
      const response = await fetchTutorProfile(token);
      if (cancelled) return;
      cache.set(token, response.ok);
      setResult({ token, has: response.ok });
    })();

    return () => {
      cancelled = true;
    };
  }, [token]);

  return result.has;
}
