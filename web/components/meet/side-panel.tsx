"use client";

/**
 * Panel lateral del add-on de Google Meet.
 *
 * Responsabilidades, en orden:
 *
 *  1. Crear la sesión del SDK (sin ella Meet no considera cargado el add-on).
 *  2. Autenticar al usuario **una sola vez**: el main stage comparte la misma
 *     partición de storage, así que no vuelve a pedir login.
 *  3. Listar las sesiones de pizarra en ventana y lanzar la actividad en el
 *     escenario principal con `startActivity`.
 *
 * El `roomId` viaja en `additionalData` (≤ 4096 caracteres) y **no es un
 * secreto**: la autorización son las reglas del transporte, que leen el *grant*
 * escrito por el servidor al abrir la sala.
 */

import { useCallback, useEffect, useRef, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { getMeetAddonProjectNumber } from "@/lib/env";
import { readSession, saveSession, toSession } from "@/lib/auth";
import {
  createWhiteboardRoom,
  fetchMyReservations,
  fetchTutorSessions,
  googleLoginUser,
  type Reservation,
} from "@/lib/api";
import { signInWithGoogleIdToken } from "@/lib/firebase";
import {
  getAddonSession,
  getMainStageUrl,
  getSidePanelClient,
  isOutsideMeetError,
} from "@/lib/meet-addon";
import { whiteboardWindow } from "@/lib/sessions";

type State =
  | { kind: "connecting" }
  | { kind: "no-session" }
  | { kind: "loading-sessions" }
  | { kind: "ready" }
  | { kind: "launching" }
  | { kind: "outside" }
  | { kind: "unconfigured" }
  | { kind: "error"; message: string };

/**
 * Reservas con la pizarra abierta para este usuario.
 *
 * Se consultan **las dos** fuentes porque el mismo add-on lo usa el estudiante y
 * el tutor: `/api/reservations` devuelve las del alumno y `/api/reservations/tutor-sessions`
 * las que imparte. La que no aplique responde 403 y se ignora en silencio (pedir
 * solo una obligaría a que el panel supiera el rol antes de tener sesión).
 */
async function fetchBookableSessions(
  token: string,
): Promise<{ sessions: Reservation[]; error: string | null }> {
  const [asStudent, asTutor] = await Promise.all([
    fetchMyReservations(token),
    fetchTutorSessions(token),
  ]);

  const byId = new Map<string, Reservation>();
  if (asStudent.ok) for (const item of asStudent.data) byId.set(item.id, item);
  if (asTutor.ok) for (const item of asTutor.data) byId.set(item.id, item);

  // Si ninguna de las dos respondió, hay un problema real (sesión expirada, red).
  if (!asStudent.ok && !asTutor.ok) {
    return { sessions: [], error: asStudent.error };
  }

  const sessions = [...byId.values()].filter(
    (reservation) => whiteboardWindow(reservation.status, reservation.startAt, reservation.endAt) === "open",
  );

  return { sessions, error: null };
}

export function SidePanelView() {
  const projectNumber = getMeetAddonProjectNumber();
  const [state, setState] = useState<State>(() =>
    projectNumber ? { kind: "connecting" } : { kind: "unconfigured" },
  );
  const [sessions, setSessions] = useState<Reservation[]>([]);
  const [notice, setNotice] = useState<string | null>(null);

  // ── 1. Sesión del SDK ─────────────────────────────────────────────
  useEffect(() => {
    if (!projectNumber) return;

    let cancelled = false;

    (async () => {
      try {
        // `getAddonSession` está memoizado: montar la vista y lanzar la actividad
        // piden la misma sesión, y el SDK solo permite crear una por frame.
        await getAddonSession(projectNumber);
        if (!cancelled) setState({ kind: "ready" });
      } catch (thrown) {
        if (cancelled) return;

        const message = thrown instanceof Error ? thrown.message : String(thrown);
        setState(isOutsideMeetError(message) ? { kind: "outside" } : { kind: "error", message });
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [projectNumber]);

  // ── 2. Sesiones del usuario en ventana ────────────────────────────
  const signIn = useCallback(async () => {
    setNotice(null);
    try {
      const idToken = await signInWithGoogleIdToken();
      const result = await googleLoginUser(idToken);
      if (!result.ok) {
        setNotice(result.error);
        return;
      }

      const stored = toSession(result.data);
      saveSession(stored);

      setState({ kind: "loading-sessions" });

      const { sessions: bookable, error } = await fetchBookableSessions(stored.token);
      setSessions(bookable);
      if (error) setNotice(error);
      setState({ kind: "ready" });
    } catch (thrown) {
      setNotice(thrown instanceof Error ? thrown.message : "No se pudo iniciar sesión.");
      setState({ kind: "no-session" });
    }
  }, []);

  // Al quedar listo el SDK (`ready`), una única IIFE async resuelve todo: si hay
  // sesión carga las reservas; si no, pasa a `no-session`. No se encadena desde
  // el effect hacia otro estado intermedio para evitar `setState` síncronos, que
  // la regla de react-hooks v6 marca como error (GOTCHA-008).
  const bootstrapped = useRef(false);

  useEffect(() => {
    if (state.kind !== "ready" || bootstrapped.current) return;
    bootstrapped.current = true;

    (async () => {
      const token = readSession()?.token;
      if (!token) {
        setState({ kind: "no-session" });
        return;
      }

      const { sessions: bookable, error } = await fetchBookableSessions(token);
      setSessions(bookable);
      if (error) setNotice(error);
    })();
  }, [state.kind]);

  // ── 3. Lanzar la actividad en el main stage ───────────────────────
  const launch = useCallback(
    async (reservation: Reservation) => {
      const token = readSession()?.token;
      if (!token) {
        setState({ kind: "no-session" });
        return;
      }

      setState({ kind: "launching" });
      setNotice(null);

      // El API valida la participación y escribe el *grant* que leen las reglas.
      const created = await createWhiteboardRoom(token, reservation.id);
      if (!created.ok) {
        setNotice(created.error);
        setState({ kind: "ready" });
        return;
      }

      try {
        const client = await getSidePanelClient(projectNumber!);

        await client.startActivity({
          // Mismo origen que este panel: es lo que exige el SDK y garantiza que
          // coincida con `addOnOrigins` del manifest sin depender de variables.
          mainStageUrl: getMainStageUrl(),
          // Sin secretos: solo el identificador de la sala.
          additionalData: JSON.stringify({ roomId: created.data.roomId }),
        });

        setState({ kind: "ready" });
      } catch (thrown) {
        setNotice(thrown instanceof Error ? thrown.message : "No se pudo abrir la pizarra.");
        setState({ kind: "ready" });
      }
    },
    [projectNumber],
  );

  // ── Render ────────────────────────────────────────────────────────
  if (state.kind === "unconfigured") {
    return (
      <Shell>
        <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
          <p className="text-body-md">
            Falta <code className="font-numeric">NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER</code>.
          </p>
          <p className="mt-2 text-label-md">
            Es el <strong>número</strong> del proyecto de Google Cloud (no el id «tuthoras»).
          </p>
        </div>
      </Shell>
    );
  }

  if (state.kind === "outside") {
    return (
      <Shell>
        <p className="text-body-md text-on-surface">
          Esta página solo funciona dentro de Google Meet.
        </p>
        <p className="mt-2 text-label-md text-on-surface-variant">
          Entra a una reunión y elige <strong>Actividades → Tus complementos → TutHoras</strong>.
        </p>
      </Shell>
    );
  }

  if (state.kind === "error") {
    return (
      <Shell>
        <div className="rounded-lg border border-error bg-error-container p-3 text-on-error-container">
          <p className="text-body-md">No se pudo iniciar el add-on.</p>
          <p className="mt-1 break-words font-numeric text-label-md">{state.message}</p>
        </div>
      </Shell>
    );
  }

  if (state.kind === "connecting") {
    return (
      <Shell>
        <p className="flex items-center gap-2 text-body-md text-on-surface-variant">
          <MaterialIcon name="progress_activity" className="animate-spin" />
          Conectando con Google Meet…
        </p>
      </Shell>
    );
  }

  if (state.kind === "no-session") {
    return (
      <Shell>
        <p className="text-body-md text-on-surface">Entra con tu cuenta de TutHoras.</p>
        <p className="mt-1 text-label-md text-on-surface-variant">
          Solo se pide una vez por reunión: la pizarra reutiliza esta sesión.
        </p>
        <button
          type="button"
          onClick={signIn}
          className="mt-3 inline-flex items-center gap-2 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant"
        >
          <MaterialIcon name="login" className="text-[16px]" />
          Entrar con Google
        </button>
        {notice && (
          <p role="alert" className="mt-2 text-label-md text-error">
            {notice}
          </p>
        )}
      </Shell>
    );
  }

  if (state.kind === "loading-sessions" || state.kind === "launching") {
    return (
      <Shell>
        <p className="flex items-center gap-2 text-body-md text-on-surface-variant">
          <MaterialIcon name="progress_activity" className="animate-spin" />
          {state.kind === "launching" ? "Abriendo la pizarra…" : "Buscando tus sesiones…"}
        </p>
      </Shell>
    );
  }

  return (
    <Shell>
      {sessions.length === 0 ? (
        <>
          <p className="text-body-md text-on-surface">No tienes sesiones abiertas ahora.</p>
          <p className="mt-1 text-label-md text-on-surface-variant">
            La pizarra se habilita desde 15 minutos antes de una sesión confirmada.
          </p>
        </>
      ) : (
        <>
          <p className="text-label-md font-bold text-on-surface">Sesiones en curso</p>
          <ul className="mt-2 space-y-2">
            {sessions.map((reservation) => (
              <li
                key={reservation.id}
                className="rounded-lg border border-outline-variant bg-surface-container-low p-3"
              >
                <p className="text-body-md text-on-surface">
                  {reservation.subject ?? "Sesión de tutoría"}
                </p>
                <p className="text-label-sm text-on-surface-variant">
                  {new Date(reservation.startAt).toLocaleString("es-CR", {
                    dateStyle: "short",
                    timeStyle: "short",
                  })}
                </p>
                <button
                  type="button"
                  onClick={() => launch(reservation)}
                  className="mt-2 inline-flex items-center gap-1.5 rounded-lg bg-primary px-3 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant"
                >
                  <MaterialIcon name="draw" className="text-[16px]" />
                  Abrir pizarra
                </button>
              </li>
            ))}
          </ul>
        </>
      )}

      {notice && (
        <p role="alert" className="mt-2 text-label-md text-error">
          {notice}
        </p>
      )}
    </Shell>
  );
}

function Shell({ children }: { children: React.ReactNode }) {
  return (
    // El layout de `/meet` mide exactamente el viewport (`h-dvh overflow-hidden`),
    // así que el panel es quien decide si su contenido cabe o necesita scroll
    // interno. `min-h-0` permite que el `overflow-y-auto` tenga efecto: sin él el
    // hijo flex se queda con su altura de contenido y desborda el marco.
    <div className="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto p-4">
      <header className="flex items-center gap-2">
        <MaterialIcon name="draw" className="text-primary" aria-hidden={false} />
        <h1 className="text-title-md text-on-surface">Pizarra</h1>
      </header>
      {children}
    </div>
  );
}
