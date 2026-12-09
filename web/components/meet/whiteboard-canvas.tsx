"use client";

/**
 * Lienzo colaborativo.
 *
 * Dos decisiones que importan:
 *
 * - **Se repinta por chunks, no por punto.** El canvas aplica cada `Chunk` una vez
 *   (`painted` evita repetir trabajo) en lugar de redibujar todo en cada llegada.
 * - **Coordenadas normalizadas (0-1).** Así el trazo se ve igual en el panel
 *   pequeño y en el main stage a pantalla completa, que tienen tamaños distintos.
 *
 * El volcado de puntos se hace cada `FLUSH_MS` mientras se dibuja: enviar un
 * evento por punto saturaría el transporte y el throttle de la skill.
 */

import { useCallback, useEffect, useRef } from "react";
import type { Chunk } from "@/hooks/use-whiteboard";

const STROKE_COLOR = "#3c59d5";
const STROKE_WIDTH = 2;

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
  }) => void;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const currentStroke = useRef<string | null>(null);
  const pendingPoints = useRef<[number, number][]>([]);
  const painted = useRef(new Set<string>());

  // ── Render de lo recibido ─────────────────────────────────────────
  useEffect(() => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext("2d");
    if (!canvas || !context) return;

    for (const chunk of chunks) {
      if (painted.current.has(chunk.seq)) continue;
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

  // ── Captura del puntero ───────────────────────────────────────────
  const handlePointerDown = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      event.currentTarget.setPointerCapture(event.pointerId);
      currentStroke.current = crypto.randomUUID();
      pendingPoints.current = [normalizedPoint(event)];
    },
    [normalizedPoint],
  );

  const handlePointerMove = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (!currentStroke.current) return;
      pendingPoints.current.push(normalizedPoint(event));
    },
    [normalizedPoint],
  );

  /** Cierra el trazo enviando lo que quede pendiente (no se pierde la cola). */
  const finishStroke = useCallback(() => {
    const strokeId = currentStroke.current;
    currentStroke.current = null;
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
