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
import { googleLoginUser, loginUser, registerUser, type LoginPayload, type RegisterPayload } from "@/lib/api";
import { describeGoogleAuthError, signInWithGoogleIdToken, signOutFromFirebase } from "@/lib/firebase";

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
    () => ({ state, login, register, loginWithGoogle, logout }),
    [state, login, register, loginWithGoogle, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth debe usarse dentro de <AuthProvider>");
  return ctx;
}
