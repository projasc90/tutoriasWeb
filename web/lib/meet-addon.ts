"use client";

/**
 * Acceso memoizado al SDK del add-on de Meet.
 *
 * **Por qué existe este módulo:** `createAddonSession` solo puede llamarse **una vez
 * por frame**. Volver a invocarlo lanza:
 *
 * ```
 * The addon session has already been created. - Only instantiate the AddonSession once.
 * ```
 *
 * Y sucede con facilidad, porque hay dos motivos legítimos para pedir la sesión en el
 * mismo frame: montar la vista (para señalar que el add-on terminó de cargar) y actuar
 * sobre ella (abrir la actividad desde el panel). Además, React en modo estricto
 * ejecuta los efectos dos veces.
 *
 * La solución no es «acordarse de no llamar dos veces», sino cachear el *promise*: la
 * primera llamada crea la sesión y las siguientes reciben la misma.
 *
 * Como cada frame (side panel y main stage) es un iframe distinto con su propio
 * bundle, esta caché es por frame por construcción: no hay riesgo de compartir la
 * sesión del panel con la del escenario.
 */

import type { AddonSession, MeetMainStageClient, MeetSidePanelClient } from "@googleworkspace/meet-addons";

/** Una sola sesión por frame. Se guarda el promise para cubrir llamadas concurrentes. */
let sessionPromise: Promise<AddonSession> | null = null;

/** Cliente del panel lateral, creado una vez por frame. */
let sidePanelClientPromise: Promise<MeetSidePanelClient> | null = null;

/** Cliente del escenario principal, creado una vez por frame. */
let mainStageClientPromise: Promise<MeetMainStageClient> | null = null;

/**
 * Devuelve la sesión del add-on, creándola la primera vez.
 *
 * Propaga el error del SDK tal cual: el llamador distingue «no estamos dentro de
 * Meet» (`Missing required Meet SDK URL parameter`) de un fallo real.
 */
export function getAddonSession(cloudProjectNumber: string): Promise<AddonSession> {
  sessionPromise ??= (async () => {
    const { meet } = await import("@googleworkspace/meet-addons");
    return meet.addon.createAddonSession({ cloudProjectNumber });
  })();

  return sessionPromise;
}

/** Cliente del panel lateral (idempotente). */
export async function getSidePanelClient(cloudProjectNumber: string) {
  const session = await getAddonSession(cloudProjectNumber);
  sidePanelClientPromise ??= session.createSidePanelClient();
  return sidePanelClientPromise;
}

/** Cliente del escenario principal (idempotente). */
export async function getMainStageClient(cloudProjectNumber: string) {
  const session = await getAddonSession(cloudProjectNumber);
  mainStageClientPromise ??= session.createMainStageClient();
  return mainStageClientPromise;
}

/**
 * Tipo del marco donde corre el add-on. No crea sesión: solo lee el SDK, por lo que
 * es seguro llamarlo antes de `getAddonSession`.
 */
export async function getAddonFrameType(): Promise<string> {
  const { meet } = await import("@googleworkspace/meet-addons");
  return meet.addon.getFrameType();
}

/**
 * ¿El error viene de abrir la página fuera de una reunión? El bundle del SDK lo
 * señala así y no es un fallo de la aplicación: es el caso de pegar la URL en una
 * pestaña normal.
 */
export function isOutsideMeetError(message: string): boolean {
  return /meet sdk/i.test(message);
}

/**
 * Origen con el que se deben construir las URLs de `startActivity`.
 *
 * ⚠️ **No usar `NEXT_PUBLIC_SITE_URL` para esto.** El SDK exige que el origen de
 * `mainStageUrl` coincida **exactamente** con uno de `addOnOrigins` del manifest;
 * si no, lanza:
 *
 * ```
 * Origin of the ActivityStartingState iframeURLs does not match the origin of the
 * URLs provided in the Add-on manifest.
 * ```
 *
 * Y la variable de entorno no es fiable aquí: puede apuntar a `www.` mientras el
 * manifest declara el apex (o al revés), o faltar. En cambio, **este frame ya está
 * incrustado**, así que su propio origen es por definición uno de los permitidos:
 * Google no habría cargado el panel si no estuviera en `addOnOrigins`.
 *
 * Es la única fuente de verdad que no requiere coordinación con la consola.
 */
export function getAddonOrigin(): string {
  if (typeof window === "undefined") {
    throw new Error("getAddonOrigin solo puede llamarse en el navegador.");
  }
  return window.location.origin;
}

/** URL del escenario principal en el mismo origen que el panel. */
export function getMainStageUrl(): string {
  return `${getAddonOrigin()}/meet/mainstage`;
}
