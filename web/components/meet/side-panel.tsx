"use client";

/**
 * Panel lateral del add-on de Google Meet.
 *
 * Estado de la **Fase 0** del plan `2026-12-09-pizarra-meet`: el único objetivo
 * es demostrar dos cosas dentro de una reunión real.
 *
 *  1. Que Google Meet puede incrustar `/meet/sidepanel` (cabeceras de
 *     `proxy.ts` en vez del `X-Frame-Options: DENY` del sitio).
 *  2. Que `createAddonSession` completa y el SDK queda operativo.
 *
 * Todavía **no** hay pizarra: ni canvas, ni RTDB, ni `startActivity`. Eso es la
 * Fase 2 y se construye cuando este stub abre en Meet.
 *
 * El SDK se importa de forma diferida (no en el módulo) por dos motivos: el
 * bundle valida el parámetro `meet_sdk` de la URL y lanza si no está, y durante
 * el prerender del build no existe `window`.
 */

import { useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { getMeetAddonProjectNumber } from "@/lib/env";

type State =
  | { kind: "connecting" }
  | { kind: "ready"; frameType: string }
  | { kind: "outside" }
  | { kind: "unconfigured" }
  | { kind: "error"; message: string };

export function SidePanelView() {
  const projectNumber = getMeetAddonProjectNumber();
  const [state, setState] = useState<State>(
    projectNumber ? { kind: "connecting" } : { kind: "unconfigured" },
  );

  useEffect(() => {
    if (!projectNumber) return;

    let cancelled = false;

    (async () => {
      try {
        // Import dinámico: el bundle del SDK sólo tiene sentido dentro de Meet.
        const { meet } = await import("@googleworkspace/meet-addons");

        const frameType = meet.addon.getFrameType();
        await meet.addon.createAddonSession({ cloudProjectNumber: projectNumber });

        if (!cancelled) setState({ kind: "ready", frameType });
      } catch (error) {
        if (cancelled) return;

        const message = error instanceof Error ? error.message : String(error);

        // El SDK lanza «Missing required Meet SDK URL parameter» cuando la
        // página se abre fuera de una reunión (pestaña normal, o `next dev`).
        if (/meet sdk/i.test(message)) {
          setState({ kind: "outside" });
          return;
        }

        setState({ kind: "error", message });
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [projectNumber]);

  return (
    <div className="flex flex-1 flex-col gap-4 p-4">
      <header className="flex items-center gap-2">
        <MaterialIcon name="draw" className="text-primary" aria-hidden={false} />
        <h1 className="text-title-md text-on-surface">Pizarra</h1>
      </header>

      {state.kind === "connecting" && (
        <p className="flex items-center gap-2 text-body-md text-on-surface-variant">
          <MaterialIcon name="progress_activity" className="animate-spin" />
          Conectando con Google Meet…
        </p>
      )}

      {state.kind === "ready" && (
        <div className="rounded-lg border border-outline-variant bg-surface-container-low p-3">
          <p className="flex items-center gap-2 text-body-md text-on-surface">
            <MaterialIcon name="check_circle" className="text-success" filled />
            Add-on cargado correctamente.
          </p>
          <p className="mt-2 text-label-md text-on-surface-variant">
            Marco: {state.frameType} · Proyecto {projectNumber}
          </p>
          <p className="mt-3 text-label-md text-on-surface-variant">
            El lienzo colaborativo llega en la siguiente fase. Si ves este mensaje
            dentro de Meet, el iframe y la sesión del SDK funcionan.
          </p>
        </div>
      )}

      {state.kind === "unconfigured" && (
        <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
          <p className="text-body-md">
            Falta <code className="font-numeric">NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER</code>.
          </p>
          <p className="mt-2 text-label-md">
            Es el <strong>número</strong> del proyecto de Google Cloud (no el id
            «tuthoras»). Se configura en Vercel → Settings → Environment Variables.
          </p>
        </div>
      )}

      {state.kind === "outside" && (
        <div className="rounded-lg border border-outline-variant bg-surface-container-low p-3">
          <p className="text-body-md text-on-surface">
            Esta página solo funciona dentro de Google Meet.
          </p>
          <p className="mt-2 text-label-md text-on-surface-variant">
            Abre una reunión, entra en <strong>Actividades → Tus complementos</strong> y
            elige TutHoras.
          </p>
        </div>
      )}

      {state.kind === "error" && (
        <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
          <p className="text-body-md">No se pudo iniciar el add-on.</p>
          <p className="mt-2 break-words font-numeric text-label-md">
            {state.message}
          </p>
        </div>
      )}
    </div>
  );
}
