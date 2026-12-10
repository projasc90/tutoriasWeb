"use client";

/**
 * Lienzo colaborativo.
 *
 * **Proyecta una escena, no acumula píxeles.** Cualquier cambio (trazo nuevo, goma,
 * deshacer, redimensionado) limpia y repinta la escena completa. Es lo que hace
 * posible todo lo demás: con pintado incremental no se puede despintar un trazo, ni
 * deshacerlo, ni repintarlo cuando cambia el tamaño del contenedor.
 *
 * Tres detalles que importan:
 *
 * - **El lienzo se ajusta al contenedor.** Antes tenía `width={1600} height={900}`
 *   fijos y el CSS lo estiraba, así que cualquier trazo salía deformado en una
 *   ventana que no fuera 16:9. Ahora el *backing store* es `tamaño CSS × devicePixelRatio`
 *   (nítido en pantallas retina) y el contexto se escala, de modo que se dibuja en
 *   píxeles CSS.
 * - **Coordenadas normalizadas (0-1).** El mismo trazo se ve igual en el panel pequeño
 *   y en el main stage a pantalla completa, con tamaños distintos.
 * - **Pintado local optimista.** El trazo en curso se dibuja sin esperar el eco del
 *   transporte (~100 ms), así que el lápiz responde al instante.
 */

import { useCallback, useEffect, useMemo, useRef } from "react";
import type { Chunk } from "@/hooks/use-whiteboard";
import {
  buildScene,
  drawStrokes,
  hitTest,
  renderScene,
  type SceneStroke,
} from "@/lib/whiteboard-scene";

export type WhiteboardTool = "pen" | "eraser";

/** Radio de la goma en píxeles CSS. */
const ERASER_RADIUS = 14;

/** Trazo en curso, aún no confirmado por el transporte. */
type LiveStroke = {
  id: string;
  color: string;
  width: number;
  opacity: number;
  points: [number, number][];
};

export function WhiteboardCanvas({
  chunks,
  tool,
  color,
  width,
  opacity,
  readOnly = false,
  onChunk,
}: {
  chunks: Chunk[];
  tool: WhiteboardTool;
  color: string;
  width: number;
  opacity: number;
  /**
   * Solo lectura: el lienzo pinta la escena pero no captura el puntero.
   *
   * Se activa tras guardar: el servidor marca la sala como `closed` y las reglas
   * rechazan las escrituras, así que permitir dibujar convierte cada trazo en un
   * `PERMISSION_DENIED` que parece una desconexión.
   */
  readOnly?: boolean;
  onChunk: (payload: {
    type: "stroke" | "hide";
    strokeId?: string;
    color?: string;
    width?: number;
    opacity?: number;
    points?: [number, number][];
    targetIds?: string[];
  }) => unknown;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  const liveStroke = useRef<LiveStroke | null>(null);
  const pendingPoints = useRef<[number, number][]>([]);
  const erasedInDrag = useRef<Set<string>>(new Set());
  const drawing = useRef(false);

  /** Tamaño CSS del lienzo. Se actualiza con `ResizeObserver`. */
  const size = useRef<{ width: number; height: number }>({ width: 0, height: 0 });
  const frame = useRef<number | null>(null);

  const scene = useMemo(() => buildScene(chunks), [chunks]);

  /**
   * Repinta escena + trazo en curso.
   *
   * Coalescido con `requestAnimationFrame`: con 10 eventos/s y el puntero a 60 Hz, sin
   * esto se programarían decenas de repintados por segundo.
   */
  const paint = useCallback(() => {
    if (frame.current !== null) return;

    frame.current = requestAnimationFrame(() => {
      frame.current = null;

      const canvas = canvasRef.current;
      const context = canvas?.getContext("2d");
      const { width: cssWidth, height: cssHeight } = size.current;
      if (!canvas || !context || cssWidth === 0 || cssHeight === 0) return;

      const live = liveStroke.current;

      // El trazo en curso se excluye de la escena mientras se dibuja: si no, sus
      // tramos ya volcados se pintarían dos veces y con opacidad < 1 se vería más
      // oscuro que el resultado final.
      const visible = live ? scene.filter((stroke) => stroke.id !== live.id) : scene;

      // Una sola limpieza + dos capas: escena confirmada y trazo en curso. Llamar a
      // `renderScene` dos veces borraría la primera capa.
      renderScene(context, visible, cssWidth, cssHeight);

      if (live && live.points.length > 0) {
        const overlay: SceneStroke = { ...live, hidden: false };
        drawStrokes(context, [overlay], cssWidth, cssHeight);
      }
    });
  }, [scene]);

  // ── Tamaño: seguir al contenedor y al zoom del navegador ──────────
  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const resize = () => {
      const rect = canvas.getBoundingClientRect();
      const dpr = window.devicePixelRatio || 1;

      // `round` evita un canvas de 1599.6 px, que el navegador trunca y deja una
      // franja de un píxel mal escalada.
      const pixelWidth = Math.max(1, Math.round(rect.width * dpr));
      const pixelHeight = Math.max(1, Math.round(rect.height * dpr));

      if (canvas.width !== pixelWidth || canvas.height !== pixelHeight) {
        canvas.width = pixelWidth;
        canvas.height = pixelHeight;
      }

      size.current = { width: rect.width, height: rect.height };

      // Cambiar `canvas.width` borra el contenido y reinicia la transformación, así
      // que se reaplica en cada resize.
      const context = canvas.getContext("2d");
      context?.setTransform(dpr, 0, 0, dpr, 0, 0);

      paint();
    };

    resize();

    const observer = new ResizeObserver(resize);
    observer.observe(canvas);

    return () => observer.disconnect();
  }, [paint]);

  // ── Repintar cuando cambia la escena (trazo ajeno, goma, deshacer) ─
  useEffect(() => {
    paint();
  }, [paint]);

  useEffect(() => () => {
    if (frame.current !== null) cancelAnimationFrame(frame.current);
  }, []);

  // ── Volcado periódico del trazo en curso ──────────────────────────
  useEffect(() => {
    const timer = setInterval(() => {
      const live = liveStroke.current;
      if (!live || pendingPoints.current.length === 0) return;

      onChunk({
        type: "stroke",
        strokeId: live.id,
        color: live.color,
        width: live.width,
        opacity: live.opacity,
        points: pendingPoints.current.splice(0),
      });
    }, 100);

    return () => clearInterval(timer);
  }, [onChunk]);

  /** Coordenada normalizada: el mismo trazo se ve igual en cualquier tamaño. */
  const normalizedPoint = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>): [number, number] => {
      const rect = event.currentTarget.getBoundingClientRect();
      // Acotado a [0,1]: con `setPointerCapture` el puntero puede salir del lienzo y
      // generar puntos fuera del área que luego no se pueden borrar con la goma.
      return [
        Math.min(1, Math.max(0, (event.clientX - rect.left) / rect.width)),
        Math.min(1, Math.max(0, (event.clientY - rect.top) / rect.height)),
      ];
    },
    [],
  );

  /** Goma: oculta los trazos alcanzados, una sola vez por arrastre. */
  const eraseAt = useCallback(
    (point: [number, number]) => {
      const { width: cssWidth, height: cssHeight } = size.current;
      const hits = hitTest(scene, point, ERASER_RADIUS, cssWidth, cssHeight);

      const fresh = hits.filter((id) => !erasedInDrag.current.has(id));
      if (fresh.length === 0) return;

      for (const id of fresh) erasedInDrag.current.add(id);
      onChunk({ type: "hide", targetIds: fresh });
    },
    [onChunk, scene],
  );

  // ── Captura del puntero ───────────────────────────────────────────
  const handlePointerDown = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (readOnly) return;

      event.currentTarget.setPointerCapture(event.pointerId);
      drawing.current = true;

      const point = normalizedPoint(event);

      if (tool === "eraser") {
        erasedInDrag.current.clear();
        eraseAt(point);
        return;
      }

      liveStroke.current = {
        id: crypto.randomUUID(),
        color,
        width,
        opacity,
        points: [point],
      };
      // El primer punto también entra en la cola: si el usuario solo toca el lienzo
      // (un punto, sin arrastrar), sin esto no se enviaría nada y el trazo se vería
      // en local pero nunca llegaría al otro participante ni al log.
      pendingPoints.current = [point];
      paint();
    },
    [color, eraseAt, normalizedPoint, opacity, paint, readOnly, tool, width],
  );

  const handlePointerMove = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (!drawing.current) return;

      const point = normalizedPoint(event);

      if (tool === "eraser") {
        eraseAt(point);
        return;
      }

      const live = liveStroke.current;
      if (!live) return;

      live.points.push(point);
      pendingPoints.current.push(point);
      paint();
    },
    [eraseAt, normalizedPoint, paint, tool],
  );

  const finishStroke = useCallback(() => {
    if (!drawing.current) return;
    drawing.current = false;

    if (tool === "eraser") {
      erasedInDrag.current.clear();
      return;
    }

    const live = liveStroke.current;
    liveStroke.current = null;
    if (!live || pendingPoints.current.length === 0) {
      paint();
      return;
    }

    // Se envía la cola completa: los puntos que no llegaron a entrar en un volcado.
    onChunk({
      type: "stroke",
      strokeId: live.id,
      color: live.color,
      width: live.width,
      opacity: live.opacity,
      points: pendingPoints.current.splice(0),
    });

    paint();
  }, [onChunk, paint, tool]);

  return (
    <canvas
      ref={canvasRef}
      onPointerDown={handlePointerDown}
      onPointerMove={handlePointerMove}
      onPointerUp={finishStroke}
      onPointerCancel={finishStroke}
      onPointerLeave={finishStroke}
      aria-label={
        readOnly
          ? "Lienzo colaborativo de la sesión, en solo lectura"
          : "Lienzo colaborativo de la sesión"
      }
      role="img"
      // `absolute inset-0` + `block`: el canvas se ciñe exactamente al contenedor
      // relativo del main stage. Como elemento inline, además, deja un hueco de
      // línea (~4 px) debajo que basta para provocar scroll en un marco ajustado.
      className={`absolute inset-0 block h-full w-full touch-none rounded-xl border border-outline-variant ${
        readOnly ? "cursor-default" : tool === "eraser" ? "cursor-cell" : "cursor-crosshair"
      }`}
      // Fondo de puntos en CSS: no ensucia el bitmap (que algún día se exportará a
      // PDF) y no hay que repintarlo en cada fotograma.
      style={{
        backgroundColor: "var(--color-surface-container-lowest)",
        backgroundImage:
          "radial-gradient(circle, var(--color-outline-variant) 1px, transparent 1px)",
        backgroundSize: "22px 22px",
      }}
    />
  );
}
