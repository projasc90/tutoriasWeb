/**
 * Configuración de entorno del frontend, validada en un solo lugar.
 *
 * Antes cada módulo hacía `process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5037"`.
 * Ese fallback es cómodo en local y catastrófico en producción: un deploy al que
 * le falta la variable arranca igual y todo el sitio dice "No se pudo conectar
 * con el servidor", sin mencionar la causa real.
 *
 * Aquí se centraliza la lectura y se aplican dos reglas:
 *  - `NEXT_PUBLIC_API_URL` es obligatoria fuera de desarrollo. El fallback a
 *    localhost solo se usa cuando `NODE_ENV !== "production"`.
 *  - `NEXT_PUBLIC_SITE_URL` da el dominio canónico (metadataBase, OG, sitemap).
 *
 * `web/scripts/check-env.mjs` replica estas reglas en el build para fallar
 * antes de publicar (ver `package.json` → `prebuild`).
 */

/** Fallback de desarrollo: puerto de `launchSettings.json` del API. */
export const DEV_API_URL = "http://localhost:5037";

/** Dominio público real de producción. */
export const DEFAULT_SITE_URL = "https://tuthoras.study";

function requireEnv(name: string, value: string | undefined): string {
  if (!value || value.trim().length === 0) {
    throw new Error(
      `Falta la variable de entorno ${name}. En local define web/.env.local (ver web/.env.example); ` +
        `en Vercel configúrala en Settings → Environment Variables.`,
    );
  }
  return value.trim().replace(/\/+$/, "");
}

/**
 * URL base del API .NET, sin slash final.
 *
 * En producción es obligatoria: `localhost` en un bundle desplegado no apunta a
 * nada. En desarrollo se permite el fallback para no exigir `.env.local`.
 */
export function getApiUrl(): string {
  const fromEnv = process.env.NEXT_PUBLIC_API_URL?.trim().replace(/\/+$/, "");

  if (fromEnv && fromEnv.length > 0) {
    if (process.env.NODE_ENV === "production" && /localhost|127\.0\.0\.1/.test(fromEnv)) {
      throw new Error(
        "NEXT_PUBLIC_API_URL apunta a localhost en un build de producción. " +
          "Configura la URL pública del API en Vercel.",
      );
    }
    return fromEnv;
  }

  if (process.env.NODE_ENV === "production") {
    return requireEnv("NEXT_PUBLIC_API_URL", undefined);
  }

  return DEV_API_URL;
}

/** Dominio canónico del sitio, sin slash final. */
export function getSiteUrl(): string {
  const fromEnv = process.env.NEXT_PUBLIC_SITE_URL?.trim().replace(/\/+$/, "");

  if (fromEnv && fromEnv.length > 0) return fromEnv;

  if (process.env.NODE_ENV === "production") {
    // El dominio real es un valor de despliegue, no de código: si falta, el
    // canonical y la tarjeta OG apuntarían a un dominio equivocado.
    console.warn(
      `[web] NEXT_PUBLIC_SITE_URL no definida en producción; se usa ${DEFAULT_SITE_URL}. ` +
        "Defínela para evitar canonical/OG incorrectos.",
    );
  }

  return DEFAULT_SITE_URL;
}

/**
 * Número de proyecto de Google Cloud del add-on de Meet.
 *
 * Es el **Project Number** (numérico), no el `projectId` (`tuthoras`): el SDK lo
 * exige en `createAddonSession`. Es un valor público —viaja al navegador— pero
 * se mantiene en entorno para no atar el código a un proyecto concreto.
 *
 * Devuelve `null` cuando no está configurado: el resto del sitio compila y
 * funciona sin ella; solo las rutas de `/meet` muestran un aviso accionable.
 */
export function getMeetAddonProjectNumber(): string | null {
  const value = process.env.NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER?.trim();
  if (!value) return null;
  return /^\d+$/.test(value) ? value : null;
}

/**
 * URL base del API para módulos que se evalúan en tiempo de módulo (constantes
 * de nivel superior). En desarrollo nunca lanza; en producción el error aparece
 * en el build, que es donde debe aparecer.
 */
export const API_URL = getApiUrl();
