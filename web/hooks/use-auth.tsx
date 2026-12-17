"use client";

/**
 * Contexto global de sesión: AuthProvider + useAuth.
 *
 * Centraliza login/registro/logout y la restauración de la sesión al montar
 * (localStorage con validación de expiración del JWT, ver lib/auth.ts).
 * El wizard /postular sigue usando readSession/saveSession directamente;
 * este proveedor añade el estado reactivo para header y páginas de auth.
 */

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { clearSession, readSession, saveSession, toSession, type StoredSession } from "@/lib/auth";
import {
  fetchMe,
  googleLoginUser,
  loginUser,
  registerUser,
  updateMyProfile as updateMyProfileRequest,
  type LoginPayload,
  type RegisterPayload,
} from "@/lib/api";
import { describeGoogleAuthError, signInWithGoogleIdToken, signOutFromFirebase } from "@/lib/firebase";
import type { MyProfile, UpdateMyProfilePayload } from "@/lib/types/user-profile";

type AuthState =
  | { status: "loading" } // restaurando del storage (evita flash del header)
  | { status: "authenticated"; session: StoredSession }
  | { status: "anonymous" };

type AuthContextValue = {
  state: AuthState;
  login: (payload: LoginPayload) => Promise<{ ok: boolean; error?: string }>;
  register: (payload: RegisterPayload) => Promise<{ ok: boolean; error?: string }>;
  /**
   * Inicia sesión con Google: abre el popup de Firebase, canjea el ID token en
   * el backend por el JWT de la app y persiste la sesión. Proveedor único de
   * autenticación de la UI (login y registro comparten este flujo).
   */
  loginWithGoogle: () => Promise<{ ok: boolean; error?: string }>;
  /**
   * Guarda el nombre y el teléfono propios (PATCH /api/auth/me) y fusiona el
   * perfil canónico en la sesión: el header muestra el nombre nuevo sin re-login.
   */
  updateProfile: (
    payload: UpdateMyProfilePayload,
  ) => Promise<{ ok: true; data: MyProfile } | { ok: false; error: string }>;
  /**
   * Relee el perfil del servidor (GET /api/auth/me) y actualiza la sesión
   * persistida. Sin datos nuevos no hace nada; un fallo se ignora en silencio
   * para no romper la página que lo invoca.
   */
  refreshProfile: () => Promise<void>;
  logout: () => void;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [state, setState] = useState<AuthState>({ status: "loading" });

  // Restauración al montar: lee la sesión y descarta tokens expirados.
  // Se difiere al siguiente tick para no llamar setState sincrónicamente en el efecto.
  useEffect(() => {
    const id = setTimeout(() => {
      const session = readSession();
      setState(session ? { status: "authenticated", session } : { status: "anonymous" });
    }, 0);
    return () => clearTimeout(id);
  }, []);

  const login = useCallback(async (payload: LoginPayload) => {
    const result = await loginUser(payload);
    if (!result.ok) return { ok: false, error: result.error };
    const session = toSession(result.data);
    saveSession(session);
    setState({ status: "authenticated", session });
    return { ok: true };
  }, []);

  const register = useCallback(async (payload: RegisterPayload) => {
    const result = await registerUser(payload);
    if (!result.ok) return { ok: false, error: result.error };
    const session = toSession(result.data);
    saveSession(session);
    setState({ status: "authenticated", session });
    return { ok: true };
  }, []);

  const loginWithGoogle = useCallback(async () => {
    let idToken: string;
    try {
      idToken = await signInWithGoogleIdToken();
    } catch (err) {
      return { ok: false, error: describeGoogleAuthError(err) };
    }

    const result = await googleLoginUser(idToken);
    if (!result.ok) return { ok: false, error: result.error };

    const session = toSession(result.data);
    saveSession(session);
    setState({ status: "authenticated", session });
    return { ok: true };
  }, []);

  // Ambos leen la sesión de localStorage en vez de depender de `state`: así el
  // callback es estable (no cambia de identidad al renovar la sesión) y nunca
  // trabaja con un token obsoleto por un cierre de render.
  const updateProfile = useCallback(async (payload: UpdateMyProfilePayload) => {
    const session = readSession();
    if (!session) return { ok: false as const, error: "Tu sesión expiró. Vuelve a iniciar sesión." };

    const result = await updateMyProfileRequest(session.token, payload);
    if (!result.ok) return { ok: false as const, error: result.error };

    const next: StoredSession = {
      ...session,
      fullName: result.data.fullName,
      photoUrl: result.data.photoUrl,
      phone: result.data.phone,
    };
    saveSession(next);
    setState({ status: "authenticated", session: next });
    return { ok: true as const, data: result.data };
  }, []);

  const refreshProfile = useCallback(async () => {
    const session = readSession();
    if (!session) return;

    const result = await fetchMe(session.token);
    if (!result.ok) return;

    // Relee la sesión tras la espera: si el usuario cerró sesión mientras
    // tanto, no se debe resucitar una sesión que ya no existe.
    const current = readSession();
    if (!current) return;

    const next: StoredSession = {
      ...current,
      fullName: result.data.fullName,
      photoUrl: result.data.photoUrl,
      phone: result.data.phone,
    };
    saveSession(next);
    setState({ status: "authenticated", session: next });
  }, []);

  const logout = useCallback(() => {
    clearSession();

    // Cerrar también en Firebase: si no, el siguiente login reutilizaría la
    // sesión de Google sin pedir la cuenta (y el usuario cree que cerró sesión).
    // El cierre remoto tiene tope: si el popup queda colgado, el usuario sale
    // igual (el JWT local ya está borrado).
    const firebaseSignOut = signOutFromFirebase().catch(() => {
      // Sin sesión de Firebase no hay nada que cerrar; el JWT local ya se limpió.
    });
    const withTimeout = Promise.race([
      firebaseSignOut,
      new Promise<void>((resolve) => setTimeout(resolve, 1200)),
    ]);

    // Navegación dura a la portada, SIEMPRE y para cualquier rol.
    //
    // No se hace `setState({ status: "anonymous" })` a propósito: ese estado
    // activa las guardas de /panel, /admin/*, /tutor/* y /estudiante/*, que
    // hacen `router.replace("/login")` y ganarían la carrera contra este
    // redirect. Con `location.replace` no hay carrera y además el botón
    // «atrás» no devuelve a la página autenticada. Las guardas siguen intactas
    // para el caso real que cubren: sesión expirada o cuenta desactivada.
    void withTimeout.then(() => {
      window.location.replace("/");
    });
  }, []);

  const value = useMemo(
    () => ({
      state,
      login,
      register,
      loginWithGoogle,
      updateProfile,
      refreshProfile,
      logout,
    }),
    [state, login, register, loginWithGoogle, updateProfile, refreshProfile, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth debe usarse dentro de <AuthProvider>");
  return ctx;
}
