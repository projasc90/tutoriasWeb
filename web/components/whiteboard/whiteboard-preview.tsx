"use client";

/**
 * Vista de una pizarra **ya guardada**, con descarga en PNG.
 *
 * Reutiliza `buildScene` + `renderScene` del lienzo en vivo: el motor de dibujo es
 * el mismo, así que lo descargado es exactamente lo que se vio en la reunión, sin
 * un segundo renderizador que se desincronice con el primero.
 *
 * La escena se pinta una sola vez (no hay interacción), así que no hace falta
 * `requestAnimationFrame` ni `ResizeObserver`: basta con repintar al cambiar de
 * tamaño, porque el canvas es vectorial desde el log.
 */

import { useCallback, useEffect, useMemo, useRef } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { buildScene, renderScene, visibleObjects } from "@/lib/whiteboard-scene";
import type { Chunk } from "@/lib/whiteboard-scene";
import type { WhiteboardStoredSession } from "@/lib/api";

/** Escala de la exportación: 2× para que el PNG se vea nítido al imprimir. */
const EXPORT_SCALE = 2;

/** Relación de aspecto del lienzo exportado (16:9, el mismo del main stage). */
const EXPORT_WIDTH = 1600;
const EXPORT_HEIGHT = 900;

export function WhiteboardPreview({ session }: { session: WhiteboardStoredSession }) {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  const scene = useMemo(
    // `events` viene del API con la misma forma que un `Chunk`; el `data` anidado se
    // aplana aquí porque `buildScene` trabaja sobre el evento plano.
    //
    // El casteo es a `Partial<Chunk>` y **no** a una lista de campos: con una lista
    // cerrada, cada campo nuevo (`kind`, `text`, `fontSize`) se quedaría fuera del
    // tipado —y del dibujo— sin que nada fallara (GOTCHA-082).
    () =>
      buildScene(
        session.events.map((event) => {
          const data = (event.data ?? {}) as Partial<Chunk>;

          return {
            seq: event.seq,
            type: event.type,
            authorUid: event.authorUid,
            at: 0,
            ...data,
          };
        }),
      ),
    [session.events],
  );

  const visible = useMemo(() => visibleObjects(scene).length, [scene]);

  useEffect(() => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext("2d");
    if (!canvas || !context) return;

    // El canvas ya tiene el tamaño de exportación fijo: no hay DPR que aplicar
    // porque el bitmap se descarga tal cual.
    renderScene(context, scene, canvas.width, canvas.height);
  }, [scene]);

  const handleDownload = useCallback(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    canvas.toBlob((blob) => {
      if (!blob) return;

      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = `pizarra-${session.reservationId.slice(0, 8)}.png`;
      link.click();

      // Liberar el blob después del click: si se revoca antes, la descarga se corta
      // en algunos navegadores.
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    }, "image/png");
  }, [session.reservationId]);

  return (
    <div className="flex flex-col gap-3">
      <div className="overflow-hidden rounded-xl border border-outline-variant bg-surface-container-lowest">
        <canvas
          ref={canvasRef}
          width={EXPORT_WIDTH * EXPORT_SCALE}
          height={EXPORT_HEIGHT * EXPORT_SCALE}
          aria-label={`Pizarra de la sesión con ${visible} trazo(s)`}
          role="img"
          className="block h-auto w-full"
        />
      </div>

      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="text-label-md text-on-surface-variant">
          {visible} trazo(s) · guardada el{" "}
          <span className="font-numeric text-on-surface">
            {new Date(session.closedAt).toLocaleDateString("es-CR", {
              day: "2-digit",
              month: "long",
            })}
          </span>
        </p>

        <button
          type="button"
          onClick={handleDownload}
          className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-bold text-on-primary hover:bg-on-primary-fixed-variant"
        >
          <MaterialIcon name="download" className="text-[16px]" />
          Descargar PNG
        </button>
      </div>
    </div>
  );
}
