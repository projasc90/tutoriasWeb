"use client";

/**
 * Lienzo colaborativo.
 *
 * **Proyecta una escena, no acumula píxeles.** Cualquier cambio (objeto nuevo, goma,
 * deshacer, redimensionado) limpia y repinta la escena completa. Es lo que hace
 * posible todo lo demás: con pintado incremental no se puede despintar un objeto, ni
 * deshacerlo, ni repintarlo cuando cambia el tamaño del contenedor.
 *
 * Cuatro detalles que importan:
 *
 * - **El lienzo se ajusta al contenedor.** El *backing store* es
 *   `tamaño CSS × devicePixelRatio` (nítido en retina) y el contexto se escala, de
 *   modo que se dibuja en píxeles CSS.
 * - **Coordenadas normalizadas (0-1).** El mismo dibujo se ve igual en el panel
 *   pequeño y en el main stage a pantalla completa.
 * - **Dos ritmos de envío.** El lápiz vuelca cada 100 ms (un flujo continuo); las
 *   formas y el texto emiten **un solo** evento al terminar, porque no tiene sentido
 *   mandarlas a medias.
 * - **Pintado local optimista.** Lo que se está dibujando se pinta sin esperar el eco
 *   del transporte (~100 ms), así que el trazo responde al instante.
 */

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { Chunk } from "@/hooks/use-whiteboard";
import {
  buildScene,
  drawObjects,
  hitTest,
  renderScene,
  DEFAULT_FONT_SIZE,
  type ObjectKind,
  type SceneObject,
} from "@/lib/whiteboard-scene";

export type WhiteboardTool = ObjectKind | "eraser";

/** Radio de la goma en píxeles CSS. */
const ERASER_RADIUS = 14;

/** Herramientas que se dibujan arrastrando un rectángulo imaginario.
 *
 * `sqrt` va aquí y no como texto: se dibuja con trazos (gancho + barra) para que la
 * barra cubra exactamente lo que el tutor quiera encerrar bajo la raíz.
 */
const SHAPE_TOOLS: WhiteboardTool[] = ["line", "rect", "ellipse", "arrow", "sqrt"];

export function WhiteboardCanvas({
  chunks,
  tool,
  color,
  width,
  opacity,
  readOnly = false,
  armedSymbol = null,
  stampSize = DEFAULT_FONT_SIZE,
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
  /**
   * Símbolo elegido en la paleta de matemáticas. Mientras haya uno, el clic coloca
   * ese texto en vez de dibujar, y la herramienta vuelve a quedar disponible al
   * soltarlo (la paleta lo mantiene armado hasta `Escape`, que es lo cómodo para
   * escribir varias integrales seguidas).
   */
  armedSymbol?: string | null;
  /**
   * Tamaño del texto que se coloca, como fracción de la altura del lienzo.
   *
   * Lo comparten la estampa de la paleta y el texto escrito a mano: si solo lo usara
   * uno, escribir `∑` desde la paleta y `x` a mano daría dos tamaños distintos en la
   * misma fórmula.
   */
  stampSize?: number;
  onChunk: (payload: {
    type: "stroke" | "hide";
    strokeId?: string;
    kind?: ObjectKind;
    color?: string;
    width?: number;
    opacity?: number;
    points?: [number, number][];
    text?: string;
    fontSize?: number;
    targetIds?: string[];
  }) => unknown;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  /** Objeto en curso, aún no confirmado por el transporte. */
  const live = useRef<SceneObject | null>(null);
  const pendingPoints = useRef<[number, number][]>([]);
  const erasedInDrag = useRef<Set<string>>(new Set());
  const drawing = useRef(false);

  /** Tamaño CSS del lienzo. Se actualiza con `ResizeObserver`. */
  const size = useRef<{ width: number; height: number }>({ width: 0, height: 0 });
  const frame = useRef<number | null>(null);

  /** Texto que se está escribiendo: posición normalizada y valor. */
  const [draft, setDraft] = useState<{ x: number; y: number; value: string } | null>(null);

  /**
   * Guarda de idempotencia del texto. Ver `commitDraft`: sin ella, el `blur` que
   * provoca el desmontaje del `<input>` vuelve a confirmar y el texto se duplica.
   */
  const committed = useRef(false);

  const scene = useMemo(() => buildScene(chunks), [chunks]);

  /**
   * Repinta escena + objeto en curso.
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

      const current = live.current;

      // El objeto en curso se excluye de la escena mientras se dibuja: si no, sus
      // tramos ya volcados se pintarían dos veces y con opacidad < 1 se vería más
      // oscuro que el resultado final.
      const visible = current ? scene.filter((object) => object.id !== current.id) : scene;

      // Una sola limpieza + dos capas: escena confirmada y objeto en curso. Llamar a
      // `renderScene` dos veces borraría la primera capa.
      renderScene(context, visible, cssWidth, cssHeight);

      if (current && current.points.length > 0) {
        const overlay: SceneObject = { ...current, hidden: false };
        drawObjects(context, [overlay], cssWidth, cssHeight);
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

  // ── Repintar cuando cambia la escena (objeto ajeno, goma, deshacer) ─
  useEffect(() => {
    paint();
  }, [paint]);

  useEffect(() => () => {
    if (frame.current !== null) cancelAnimationFrame(frame.current);
  }, []);

  // ── Volcado periódico del lápiz ───────────────────────────────────
  useEffect(() => {
    const timer = setInterval(() => {
      const current = live.current;
      if (!current || current.kind !== "freehand" || pendingPoints.current.length === 0) return;

      onChunk({
        type: "stroke",
        strokeId: current.id,
        kind: "freehand",
        color: current.color,
        width: current.width,
        opacity: current.opacity,
        points: pendingPoints.current.splice(0),
      });
    }, 100);

    return () => clearInterval(timer);
  }, [onChunk]);

  /** Coordenada normalizada: el mismo dibujo se ve igual en cualquier tamaño. */
  const normalizedPoint = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>): [number, number] => {
      const rect = event.currentTarget.getBoundingClientRect();
      // Acotado a [0,1]: con `setPointerCapture` el puntero puede salir del lienzo y
      // generar puntos fuera del área que luego no se pueden borrar.
      return [
        Math.min(1, Math.max(0, (event.clientX - rect.left) / rect.width)),
        Math.min(1, Math.max(0, (event.clientY - rect.top) / rect.height)),
      ];
    },
    [],
  );

  /** Goma: oculta los objetos alcanzados, una sola vez por arrastre. */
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

  /**
   * Confirma el texto escrito y lo manda como un objeto más.
   *
   * **Es idempotente a propósito.** Al pulsar Enter se hace `setDraft(null)`, y el
   * desmontaje del `<input>` dispara `blur` → `onBlur` vuelve a llamar aquí con el
   * `draft` capturado todavía no nulo, así que el texto se creaba **dos veces**. La
   * guarda `committed` corta esa segunda llamada.
   */
  const commitDraft = useCallback(() => {
    const current = draft;
    if (!current || committed.current) return;

    // Se marca antes de tocar el estado: `setDraft(null)` es asíncrono y el `blur`
    // del desmontaje puede entrar antes de que React re-renderice.
    committed.current = true;
    setDraft(null);

    const text = current.value.trim();
    if (text.length === 0) return;

    onChunk({
      type: "stroke",
      strokeId: crypto.randomUUID(),
      kind: "text",
      color,
      width,
      opacity,
      points: [[current.x, current.y]],
      text,
      fontSize: stampSize,
    });
  }, [color, draft, onChunk, opacity, stampSize, width]);

  // ── Captura del puntero ───────────────────────────────────────────
  const handlePointerDown = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (readOnly) return;

      // **Sin esto el texto no se puede escribir.** La acción por defecto del
      // `pointerdown` sobre el canvas mueve el foco; React monta el `<input>` con
      // `autoFocus`, el navegador le quita el foco acto seguido y `onBlur` confirma un
      // texto vacío, así que el campo aparecia y desaparecía sin dejar escribir.
      // También evita la selección de texto y el arrastre fantasma del canvas.
      event.preventDefault();

      const point = normalizedPoint(event);

      // Símbolo de la paleta: se estampa como texto en el punto pulsado, sin abrir el
      // campo de escritura. Va antes que cualquier herramienta para que funcione con
      // el lápiz activo, que es como se está normalmente.
      if (armedSymbol) {
        onChunk({
          type: "stroke",
          strokeId: crypto.randomUUID(),
          kind: "text",
          color,
          width,
          opacity,
          points: [point],
          text: armedSymbol,
          fontSize: stampSize,
        });
        return;
      }

      if (tool === "eraser") {
        event.currentTarget.setPointerCapture(event.pointerId);
        drawing.current = true;
        erasedInDrag.current.clear();
        eraseAt(point);
        return;
      }

      if (tool === "text") {
        // Sin captura: el clic solo elige dónde va el texto.
        committed.current = false;
        setDraft({ x: point[0], y: point[1], value: "" });
        return;
      }

      event.currentTarget.setPointerCapture(event.pointerId);
      drawing.current = true;

      const isShape = SHAPE_TOOLS.includes(tool);
      live.current = {
        id: crypto.randomUUID(),
        kind: tool,
        color,
        width,
        opacity,
        // Una forma necesita los dos extremos desde el principio; el lápiz arranca con
        // un punto y va acumulando.
        points: isShape ? [point, point] : [point],
        hidden: false,
      };

      // El primer punto también entra en la cola: si solo se toca el lienzo, sin esto
      // no se enviaría nada y el punto se vería en local pero nunca llegaría al par.
      pendingPoints.current = isShape ? [] : [point];
      paint();
    },
    [armedSymbol, color, eraseAt, normalizedPoint, opacity, paint, readOnly, stampSize, tool, width],
  );

  const handlePointerMove = useCallback(
    (event: React.PointerEvent<HTMLCanvasElement>) => {
      if (!drawing.current) return;

      const point = normalizedPoint(event);

      if (tool === "eraser") {
        eraseAt(point);
        return;
      }

      const current = live.current;
      if (!current) return;

      if (current.kind === "freehand") {
        current.points.push(point);
        pendingPoints.current.push(point);
      } else {
        // La forma se define por sus dos extremos: el segundo punto se mueve con el
        // puntero en lugar de acumular.
        current.points[1] = point;
      }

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

    const current = live.current;
    live.current = null;
    if (!current) {
      paint();
      return;
    }

    if (current.kind === "freehand") {
      if (pendingPoints.current.length === 0) {
        paint();
        return;
      }

      onChunk({
        type: "stroke",
        strokeId: current.id,
        kind: "freehand",
        color: current.color,
        width: current.width,
        opacity: current.opacity,
        points: pendingPoints.current.splice(0),
      });
      paint();
      return;
    }

    // Forma: un único evento con los dos extremos. Un clic sin arrastre no dibuja
    // nada (sería un punto invisible), así que se descarta.
    const [start, end] = current.points;
    const moved =
      Math.abs(end[0] - start[0]) > 0.002 || Math.abs(end[1] - start[1]) > 0.002;

    if (moved) {
      onChunk({
        type: "stroke",
        strokeId: current.id,
        kind: current.kind,
        color: current.color,
        width: current.width,
        opacity: current.opacity,
        points: [start, end],
      });
    }

    paint();
  }, [onChunk, paint, tool]);

  return (
    <>
      <canvas
        ref={canvasRef}
        onPointerDown={handlePointerDown}
        onPointerMove={handlePointerMove}
        onPointerUp={finishStroke}
        onPointerCancel={finishStroke}
        onPointerLeave={finishStroke}
        aria-label="Lienzo colaborativo de la sesión"
        role="img"
        // `absolute inset-0` + `block`: el canvas se ciñe exactamente al contenedor
        // relativo del main stage. Como elemento inline, además, deja un hueco de
        // línea (~4 px) debajo que basta para provocar scroll en un marco ajustado.
        className={`absolute inset-0 block h-full w-full touch-none rounded-xl border border-outline-variant ${
          readOnly
            ? "cursor-not-allowed"
            : armedSymbol
              ? "cursor-copy"
              : tool === "eraser"
                ? "cursor-cell"
                : "cursor-crosshair"
        }`}
        // Fondo de puntos en CSS: no ensucia el bitmap (que se exporta a PNG para el
        // historial) y no hay que repintarlo en cada fotograma.
        style={{
          backgroundColor: "var(--color-surface-container-lowest)",
          backgroundImage:
            "radial-gradient(circle, var(--color-outline-variant) 1px, transparent 1px)",
          backgroundSize: "22px 22px",
        }}
      />

      {/*
        Entrada de texto superpuesta en el punto pulsado. Es la única opción viable:
        `prompt()` está bloqueado en iframes de terceros, como el de Meet.
        Se posiciona en porcentajes para no depender del tamaño en píxeles.
      */}
      {draft && (
        <input
          autoFocus
          value={draft.value}
          onChange={(event) => setDraft({ ...draft, value: event.target.value })}
          onBlur={commitDraft}
          onKeyDown={(event) => {
            if (event.key === "Enter") {
              event.preventDefault();
              commitDraft();
            }
            if (event.key === "Escape") {
              event.preventDefault();
              setDraft(null);
            }
          }}
          aria-label="Texto para el lienzo"
          placeholder="Escribe y pulsa Enter"
          // `-translate-y-full`: el texto se pinta con la **línea base** en `y`, así
          // que el campo debe terminar ahí, no empezar.
          className="absolute z-10 min-w-40 -translate-y-full rounded border border-primary bg-surface-container-lowest px-1.5 py-0.5 text-title-sm text-on-surface shadow-sm outline-none"
          style={{ left: `${draft.x * 100}%`, top: `${draft.y * 100}%` }}
        />
      )}
    </>
  );
}
