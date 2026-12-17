"use client";

/**
 * Hook del perfil propio del usuario autenticado (GET/PATCH /api/auth/me).
 * Espejo de `use-tutor-profile`: estados tipados, `save()` con banderas
 * saving/saved/saveError y el perfil canónico que devuelve la escritura.
 */

import { useCallback, useEffect, useState } from "react";
import { fetchMe } from "@/lib/api";
import { useAuth } from "@/hooks/use-auth";
import type { MyProfile, UpdateMyProfilePayload } from "@/lib/types/user-profile";

export type MyProfileState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; error: string }
  | { status: "success"; data: MyProfile };

export function useMyProfile(token: string | null) {
  const { updateProfile } = useAuth();
  const [state, setState] = useState<MyProfileState>(() =>
    token ? { status: "loading" } : { status: "idle" },
  );
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  useEffect(() => {
    if (!token) return;

    let cancelled = false;
    (async () => {
      const result = await fetchMe(token);
      if (cancelled) return;
      if (result.ok) {
        setState({ status: "success", data: result.data });
      } else {
        setState({ status: "error", error: result.error });
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [token]);

  const save = useCallback(
    async (payload: UpdateMyProfilePayload): Promise<boolean> => {
      if (!token) return false;
      setSaving(true);
      setSaveError(null);
      setSaved(false);

      const result = await updateProfile(payload);
      setSaving(false);

      if (result.ok) {
        setState({ status: "success", data: result.data });
        setSaved(true);
        return true;
      }
      setSaveError(result.error);
      return false;
    },
    [token, updateProfile],
  );

  return {
    state,
    profile: state.status === "success" ? state.data : null,
    isLoading: state.status === "loading",
    isError: state.status === "error",
    error: state.status === "error" ? state.error : null,
    saving,
    saved,
    saveError,
    save,
  };
}
