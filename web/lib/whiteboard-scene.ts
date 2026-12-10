/**
 * Modelo de escena del lienzo colaborativo.
 *
 * **Por qué existe.** El canvas original pintaba de forma incremental: cada trozo se
 * dibujaba una vez y se anotaba en un `Set` para no repetirlo. Eso hacía imposibles
 * tres cosas básicas: la goma (no se puede «despintar» lo ya pintado), deshacer, y
 * repintar al cambiar el tamaño del contenedor (no había fuente de verdad de la que
 * repintar).
 *
 * La solución es separar **estado** de **proyección**:
 *
 * - `buildScene(chunks)` pliega el log (append-only) en objetos con flag `hidden`.
 *   Es una función pura: mismo log → misma escena, sin importar el orden de llegada.
 * - `renderScene(ctx, scene)` limpia y dibuja solo lo visible.
 *
 * El log es la única fuente de verdad, así que goma y deshacer son operaciones
 * **aditivas** (`hide`/`show`) que no reescriben nada: convergen entre participantes
 * sin necesidad de sincronizar estado mutable.
 */

/** Evento tal como vive en el nodo `events` (incluye `at`, que el API no guarda). */
export type Chunk = {
  seq: string;
  /** `hide`/`show` son operaciones sobre trazos ya existentes, no trazos nuevos. */
  type: "stroke" | "clear" | "hide" | "show";
  authorUid: string;
  at: number;
  strokeId?: string;
  color?: string;
  width?: number;
  opacity?: number;
  points?: [number, number][];
  /** Ids de trazo que la operación oculta o vuelve a mostrar. */
  targetIds?: string[];
};

/** Un trazo reconstruido. Los puntos van en coordenadas normalizadas (0-1). */
export type SceneStroke = {
  id: string;
  points: [number, number][];
  color: string;
  width: number;
  opacity: number;
  hidden: boolean;
};

export const DEFAULT_STROKE_COLOR = "#3c59d5";
export const DEFAULT_STROKE_WIDTH = 3;
export const DEFAULT_STROKE_OPACITY = 1;

/** Compara `seq` lexicográficamente: el formato `{millis:D13}-{n:D4}` lo garantiza. */
function bySeq(a: { seq: string }, b: { seq: string }): number {
  return a.seq < b.seq ? -1 : a.seq > b.seq ? 1 : 0;
}

/**
 * Pliega el log en la escena visible.
 *
 * Un `strokeId` sin `strokeId` no se puede borrar ni fusionar por id, así que se usa
 * el `seq` del primer chunk como identidad: es estable y único.
 */
export function buildScene(chunks: Chunk[]): SceneStroke[] {
  const order: string[] = [];
  const byId = new Map<string, SceneStroke>();

  for (const chunk of [...chunks].sort(bySeq)) {
    if (chunk.type === "stroke") {
      if (!chunk.points || chunk.points.length === 0) continue;

      const id = chunk.strokeId ?? `seq:${chunk.seq}`;
      const existing = byId.get(id);

      if (existing) {
        // Mismo trazo en varios chunks (~100 ms cada uno): se fusionan en una sola
        // polilínea. Sin esto, cada tramo tendría sus propios extremos redondeados y
        // el trazo se vería «a cuentas».
        existing.points.push(...chunk.points);
        continue;
      }

      byId.set(id, {
        id,
        points: [...chunk.points],
        color: chunk.color ?? DEFAULT_STROKE_COLOR,
        width: chunk.width ?? DEFAULT_STROKE_WIDTH,
        opacity: chunk.opacity ?? DEFAULT_STROKE_OPACITY,
        hidden: false,
      });
      order.push(id);
      continue;
    }

    if (chunk.type === "clear") {
      // Los logs antiguos solo tienen `stroke` y `clear`: se traduce a «oculta todo
      // lo anterior», así el historial ya guardado se reproduce igual.
      for (const stroke of byId.values()) stroke.hidden = true;
      continue;
    }

    if (chunk.type === "hide" || chunk.type === "show") {
      const hidden = chunk.type === "hide";
      for (const target of chunk.targetIds ?? []) {
        const stroke = byId.get(target);
        if (stroke) stroke.hidden = hidden;
      }
    }
  }

  return order.map((id) => byId.get(id)!);
}

/** Trazos visibles. Es lo que se dibuja y lo que cuenta para el tutor. */
export function visibleStrokes(scene: SceneStroke[]): SceneStroke[] {
  return scene.filter((stroke) => !stroke.hidden && stroke.points.length > 0);
}

/**
 * Pinta los trazos indicados **sin** limpiar antes.
 *
 * Va separado de `renderScene` a propósito: el lienzo se pinta en dos capas (escena
 * confirmada + trazo en curso) y limpiar en la segunda borraría la primera.
 *
 * El contexto llega **ya escalado** por el DPR (`ctx.setTransform`), así que aquí se
 * trabaja en píxeles CSS.
 */
export function drawStrokes(
  context: CanvasRenderingContext2D,
  strokes: SceneStroke[],
  width: number,
  height: number,
): void {
  context.lineCap = "round";
  context.lineJoin = "round";

  for (const stroke of strokes) {
    if (stroke.hidden || stroke.points.length === 0) continue;

    context.globalAlpha = stroke.opacity;
    context.strokeStyle = stroke.color;
    context.lineWidth = stroke.width;
    context.beginPath();

    stroke.points.forEach(([x, y], index) => {
      if (index === 0) context.moveTo(x * width, y * height);
      else context.lineTo(x * width, y * height);
    });

    context.stroke();
  }

  context.globalAlpha = 1;
}

/**
 * Limpia y pinta la escena completa.
 *
 * Limpiar al principio es lo que permite que goma, deshacer y redimensionado
 * funcionen sin lógica especial: el lienzo es una proyección del estado, no un
 * acumulador de píxeles.
 */
export function renderScene(
  context: CanvasRenderingContext2D,
  scene: SceneStroke[],
  width: number,
  height: number,
): void {
  context.clearRect(0, 0, width, height);
  drawStrokes(context, scene, width, height);
}

/** Distancia de un punto a un segmento, en el mismo espacio que los puntos. */
function distanceToSegment(
  px: number,
  py: number,
  ax: number,
  ay: number,
  bx: number,
  by: number,
): number {
  const dx = bx - ax;
  const dy = by - ay;
  const lengthSquared = dx * dx + dy * dy;

  // Segmento degenerado (un solo punto): distancia al punto.
  if (lengthSquared === 0) return Math.hypot(px - ax, py - ay);

  // Proyección del punto sobre el segmento, acotada a [0,1].
  const t = Math.max(0, Math.min(1, ((px - ax) * dx + (py - ay) * dy) / lengthSquared));
  return Math.hypot(px - (ax + t * dx), py - (ay + t * dy));
}

/**
 * Trazos que toca el puntero.
 *
 * El cálculo se hace en **píxeles**, no en coordenadas normalizadas: como x se
 * normaliza por el ancho e y por el alto, una tolerancia circular en ese espacio sale
 * elíptica en pantalla y la goma «acertaría» distinto en horizontal y en vertical.
 *
 * `point` llega normalizado (0-1) porque es lo que da el canvas; `tolerancePx` es el
 * radio de la goma en píxeles CSS.
 */
export function hitTest(
  scene: SceneStroke[],
  point: [number, number],
  tolerancePx: number,
  width: number,
  height: number,
): string[] {
  if (width <= 0 || height <= 0) return [];

  const px = point[0] * width;
  const py = point[1] * height;
  const hits: string[] = [];

  for (const stroke of scene) {
    if (stroke.hidden || stroke.points.length === 0) continue;

    // El grosor del trazo también cuenta: uno de 20 px es más fácil de acertar.
    const reach = tolerancePx + stroke.width / 2;

    const toPx = ([x, y]: [number, number]): [number, number] => [x * width, y * height];

    if (stroke.points.length === 1) {
      const [ax, ay] = toPx(stroke.points[0]);
      if (Math.hypot(px - ax, py - ay) <= reach) hits.push(stroke.id);
      continue;
    }

    for (let index = 1; index < stroke.points.length; index += 1) {
      const [ax, ay] = toPx(stroke.points[index - 1]);
      const [bx, by] = toPx(stroke.points[index]);

      if (distanceToSegment(px, py, ax, ay, bx, by) <= reach) {
        hits.push(stroke.id);
        break; // un trazo se borra entero: no hace falta seguir recorriéndolo
      }
    }
  }

  return hits;
}
