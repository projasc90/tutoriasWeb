/**
 * Cliente de Firebase Auth — único proveedor de identidad: Google.
 *
 * El navegador obtiene un ID token de Firebase y lo envía al backend
 * (POST /api/auth/google), que lo verifica contra las llaves públicas del
 * proyecto y emite el JWT propio de la aplicación. Este módulo NUNCA valida
 * identidad por sí solo: el token lo verifica el servidor.
 *
 * La configuración llega por variables NEXT_PUBLIC_FIREBASE_* (ver .env.example).
 * La apiKey de Firebase es un identificador público —el SDK la envía al
 * navegador— pero se mantiene fuera del código para poder cambiar de proyecto
 * sin tocar el repositorio.
 */

import { getApps, initializeApp, type FirebaseApp } from "firebase/app";
import { getAuth, GoogleAuthProvider, signInWithPopup, signOut, type Auth } from "firebase/auth";
import { getDatabase, type Database } from "firebase/database";

const REQUIRED_VARIABLES = [
  "NEXT_PUBLIC_FIREBASE_API_KEY",
  "NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN",
  "NEXT_PUBLIC_FIREBASE_PROJECT_ID",
  "NEXT_PUBLIC_FIREBASE_APP_ID",
] as const;

type FirebaseEnv = Record<(typeof REQUIRED_VARIABLES)[number], string>;

export class FirebaseConfigError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "FirebaseConfigError";
  }
}

function readConfig(): FirebaseEnv {
  const env = {
    NEXT_PUBLIC_FIREBASE_API_KEY: process.env.NEXT_PUBLIC_FIREBASE_API_KEY,
    NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN: process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN,
    NEXT_PUBLIC_FIREBASE_PROJECT_ID: process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID,
    NEXT_PUBLIC_FIREBASE_APP_ID: process.env.NEXT_PUBLIC_FIREBASE_APP_ID,
  } as Partial<FirebaseEnv>;

  const missing = REQUIRED_VARIABLES.filter((name) => !env[name]);
  if (missing.length > 0) {
    throw new FirebaseConfigError(
      `Falta configuración de Firebase: ${missing.join(", ")}. Copia los valores de .env.example a .env.local.`,
    );
  }

  return env as FirebaseEnv;
}

let cachedAuth: Auth | null = null;

/**
 * Auth de Firebase inicializado de forma perezosa. Se evita el arranque en el
 * módulo porque los componentes cliente también se ejecutan durante el
 * prerender del build, donde las variables NEXT_PUBLIC_ pueden no estar.
 */
function getFirebaseAuth(): Auth {
  if (cachedAuth) return cachedAuth;

  // `getApps()` evita el error de inicializar dos veces (Fast Refresh en dev).
  const app: FirebaseApp = getApps()[0] ?? initializeApp({
    apiKey: process.env.NEXT_PUBLIC_FIREBASE_API_KEY,
    authDomain: process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN,
    projectId: process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID,
    storageBucket: process.env.NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET,
    messagingSenderId: process.env.NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID,
    appId: process.env.NEXT_PUBLIC_FIREBASE_APP_ID,
  });

  cachedAuth = getAuth(app);
  return cachedAuth;
}

/**
 * Abre el popup de Google y devuelve el ID token ya verificado por Google.
 * Solo devuelve el token: la creación/vinculación de la cuenta y el JWT de
 * negocio son responsabilidad del backend.
 */
export async function signInWithGoogleIdToken(): Promise<string> {
  readConfig(); // falla temprano con un mensaje claro si falta configuración

  const provider = new GoogleAuthProvider();
  // Fuerza el selector de cuenta: evita reutilizar una sesión de Google que
  // ya no coincide con el usuario que quiere entrar.
  provider.setCustomParameters({ prompt: "select_account" });

  const credential = await signInWithPopup(getFirebaseAuth(), provider);
  return credential.user.getIdToken();
}

/** Cierra la sesión de Firebase (el JWT local se limpia aparte). */
export async function signOutFromFirebase(): Promise<void> {
  await signOut(getFirebaseAuth());
}

/**
 * Base de datos realtime del add-on de pizarra.
 *
 * Se crea con la URL que devuelve el API —no con la derivada del config— para que
 * una base con nombre propio o en otra región funcione sin tocar el bundle.
 *
 * La autenticación es implícita: `getDatabase(app)` reutiliza la sesión de
 * `getAuth(app)`, así que `auth.uid` en las reglas es el usuario logueado.
 */
let cachedDatabase: { url: string; db: Database } | null = null;

export function getFirebaseDatabase(databaseUrl: string): Database {
  if (cachedDatabase?.url === databaseUrl) return cachedDatabase.db;

  readConfig(); // falla temprano con un mensaje claro si falta configuración

  const app: FirebaseApp = getApps()[0] ?? initializeApp({
    apiKey: process.env.NEXT_PUBLIC_FIREBASE_API_KEY,
    authDomain: process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN,
    projectId: process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID,
    storageBucket: process.env.NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET,
    messagingSenderId: process.env.NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID,
    appId: process.env.NEXT_PUBLIC_FIREBASE_APP_ID,
  });

  const db = getDatabase(app, databaseUrl);
  cachedDatabase = { url: databaseUrl, db };
  return db;
}

/**
 * UID de Firebase del usuario actual. Es lo que comparan las reglas del
 * transporte (`auth.uid`), no el `sub` del JWT del API.
 */
export function currentFirebaseUid(): string | null {
  return getFirebaseAuth().currentUser?.uid ?? null;
}

/** Traduce los códigos de error del SDK a mensajes accionables en español. */
export function describeGoogleAuthError(error: unknown): string {
  if (error instanceof FirebaseConfigError) return error.message;

  const code = typeof error === "object" && error !== null && "code" in error
    ? String((error as { code: unknown }).code)
    : "";

  switch (code) {
    case "auth/popup-closed-by-user":
    case "auth/cancelled-popup-request":
      return "Cancelaste el inicio de sesión. Inténtalo de nuevo cuando quieras.";
    case "auth/popup-blocked":
      return "Tu navegador bloqueó la ventana de Google. Permite las ventanas emergentes e inténtalo de nuevo.";
    case "auth/network-request-failed":
      return "No se pudo conectar con Google. Revisa tu conexión e inténtalo de nuevo.";
    case "auth/too-many-requests":
      return "Demasiados intentos. Espera un momento e inténtalo de nuevo.";
    case "auth/unauthorized-domain":
      return "Este dominio no está autorizado en Firebase. Contacta al administrador.";
    case "auth/operation-not-allowed":
      return "El inicio de sesión con Google no está habilitado en Firebase. Contacta al administrador.";
    default:
      return "No se pudo iniciar sesión con Google. Inténtalo de nuevo.";
  }
}
