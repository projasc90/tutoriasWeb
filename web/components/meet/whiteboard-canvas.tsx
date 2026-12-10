"use client";

/**
 * Lienzo colaborativo.
 *
 * Tres decisiones que importan:
 *
 * - **Se repinta por chunks, no por punto.** El canvas aplica cada `Chunk` una vez
 *   (`painted` evita repetir trabajo) en lugar de redibujar todo en cada llegada.
 * - **Coordenadas normalizadas (0-1).** Así el trazo se ve igual en el panel
 *   pequeño y en el main stage a pantalla completa, que tienen tamaños distintos.
 * - **Pintado local optimista.** El trazo se dibuja mientras se mueve el puntero, sin
 *   esperar el eco del transporte. Antes el lienzo solo pintaba lo que llegaba por
 *   `onChildAdded`, así que un fallo de escritura se veía como «no puedo dibujar» sin
 *   ningún error (GOTCHA-080).
 *
 * El volcado de puntos se hace cada `FLUSH_MS` mientras se dibuja: enviar un
 * evento por punto saturaría el transporte y el throttle de la skill.
 */

import { useCallback, useEffect, useRef } from "react";
import type { Chunk } from "@/hooks/use-whiteboard";

const STROKE_COLOR = "#3c59d5";
const STROKE_WIDTH = 2;

/**
 * Tope del registro de chunks ya pintados. Sin cota, un lienzo de una hora acumula
 * decenas de miles de claves; al vaciarlo se repintan trazos idénticos encima, lo
 * que no cambia nada visualmente.
 */
const MAX_PAINTED = 20_000;

export function WhiteboardCanvas({
  chunks,
  onChunk,
}: {
  chunks: Chunk[];
  onChunk: (payload: {
    type: "stroke";
    strokeId: string;
    color: string;
    width: number;
    points: [number, number][];
  }) => unknown;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const currentStroke = useRef<string | null>(null);
  const pendingPoints = useRef<[number, number][]>([]);
  const lastPoint = useRef<[number, number] | null>(null);
  const painted = useRef(new Set<string>());

  // ── Render de lo recibido ─────────────────────────────────────────
  useEffect(() => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext("2d");
    if (!canvas || !context) return;

    for (const chunk of chunks) {
      if (painted.current.has(chunk.seq)) continue;

      // Cota del registro: repintar encima de lo ya dibujado es inofensivo.
      if (painted.current.size >= MAX_PAINTED) painted.current.clear();
      painted.current.add(chunk.seq);

      if (chunk.type === "clear") {
        context.clearRect(0, 0, canvas.width, canvas.height);
        continue;
      }

      if (!chunk.points || chunk.points.length === 0) continue;

      context.strokeStyle = chunk.color ?? STROKE_COLOR;
      context.lineWidth = chunk.width ?? STROKE_WIDTH;
      context.lineCap = "round";
      context.lineJoin = "round";
      context.beginPath();

      chunk.points.forEach(([x, y], index) => {
        const px = x * canvas.width;
        const py = y * canvas.height;
        if (index === 0) context.moveTo(px, py);
        else context.lineTo(px, py);
      });

      context.stroke();
    }
  }, [chunks]);

  // ── Volcado periódico del trazo en curso ──────────────────────────
  useEffect(() => {
    const timer = setInterval(() => {
      const strokeId = currentStroke.current;
      if (!strokeId || pendingPoints.current.length === 0) return;

      onChunk({
        type: "stroke",
        strokeId,
        color: STROKE_COLOR,
        width: STROKE_WIDTH,
        points: pendingPoints.current.splice(0),
      });
    }, 100);

    return () => clearInterval(timer);
  }, [onChunk]);

  /** Coordenada normalizada: el mismo trazo se ve igual en cualquier tamaño. */
  const normalizedPoint = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>): [number, number] => {
      const rect = event.currentTarget.getBoundingClientRect();
      return [
        (event.clientX - rect.left) / rect.width,
        (event.clientY - rect.top) / rect.height,
      ];
    },
    [],
  );

  /**
   * Pinta en local un tramo del trazo en curso. Es lo que hace que el lápiz
   * responda al instante: el eco del transporte llega ~100 ms después y aplica los
   * mismos puntos, así que no se nota ninguna diferencia visual.
   */
  const paintSegment = useCallback(
    (from: [number, number], to: [number, number]) => {
      const canvas = canvasRef.current;
      const context = canvas?.getContext("2d");
      if (!canvas || !context) return;

      context.strokeStyle = STROKE_COLOR;
      context.lineWidth = STROKE_WIDTH;
      context.lineCap = "round";
      context.lineJoin = "round";
      context.beginPath();
      context.moveTo(from[0] * canvas.width, from[1] * canvas.height);
      context.lineTo(to[0] * canvas.width, to[1] * canvas.height);
      context.stroke();
    },
    [],
  );

  // ── Captura del puntero ───────────────────────────────────────────
  const handlePointerDown = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      event.currentTarget.setPointerCapture(event.pointerId);
      const point = normalizedPoint(event);

      currentStroke.current = crypto.randomUUID();
      pendingPoints.current = [point];
      lastPoint.current = point;
    },
    [normalizedPoint],
  );

  const handlePointerMove = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (!currentStroke.current) return;

      const point = normalizedPoint(event);
      const previous = lastPoint.current;

      pendingPoints.current.push(point);
      lastPoint.current = point;

      if (previous) paintSegment(previous, point);
    },
    [normalizedPoint, paintSegment],
  );

  /** Cierra el trazo enviando lo que quede pendiente (no se pierde la cola). */
  const finishStroke = useCallback(() => {
    const strokeId = currentStroke.current;
    currentStroke.current = null;
    lastPoint.current = null;
    if (!strokeId || pendingPoints.current.length === 0) return;

    onChunk({
      type: "stroke",
      strokeId,
      color: STROKE_COLOR,
      width: STROKE_WIDTH,
      points: pendingPoints.current.splice(0),
    });
  }, [onChunk]);

  return (
    <canvas
      ref={canvasRef}
      // Resolución fija del lienzo; el tamaño visual lo da la clase CSS.
      width={1600}
      height={900}
      onPointerDown={handlePointerDown}
      onPointerMove={handlePointerMove}
      onPointerUp={finishStroke}
      onPointerCancel={finishStroke}
      onPointerLeave={finishStroke}
      aria-label="Lienzo colaborativo de la sesión"
      role="img"
      className="h-full w-full cursor-crosshair touch-none rounded-xl border border-outline-variant bg-surface-container-lowest"
    />
  );
}
