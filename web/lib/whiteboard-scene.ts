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
 *
 * **Formas y texto sin tocar el backend.** Un objeto no libre (línea, rectángulo,
 * elipse, flecha, texto) viaja con el mismo `type: "stroke"` y un campo `kind`. El
 * `.validate` de RTDB solo exige `type`/`authorUid`/`at` —no restringe campos extra— y
 * `ValidateEvents` solo comprueba que esos tres no estén vacíos, así que el contrato
 * es aditivo: ni migración, ni reglas nuevas, ni cambio de API.
 */

/** Formas que puede dibujar el lienzo. `freehand` es el lápiz de siempre. */
export type ObjectKind =
  | "freehand"
  | "line"
  | "rect"
  | "ellipse"
  | "arrow"
  | "text"
  | "sqrt";

/** Evento tal como vive en el nodo `events` (incluye `at`, que el API no guarda). */
export type Chunk = {
  seq: string;
  /** `hide`/`show` son operaciones sobre objetos ya existentes, no dibujos nuevos. */
  type: "stroke" | "clear" | "hide" | "show";
  authorUid: string;
  at: number;
  strokeId?: string;
  /** Default `freehand` al reconstruir: los logs antiguos no traen este campo. */
  kind?: ObjectKind;
  color?: string;
  width?: number;
  opacity?: number;
  /**
   * `freehand`: la polilínea completa. Formas: `[inicio, fin]`. Texto: `[posición]`.
   * Siempre en coordenadas normalizadas (0-1).
   */
  points?: [number, number][];
  /** Solo `text`. */
  text?: string;
  /** Solo `text`: tamaño en fracción de la altura del lienzo. */
  fontSize?: number;
  /** Ids de objeto que la operación oculta o vuelve a mostrar. */
  targetIds?: string[];
};

/** Un objeto reconstruido, listo para pintar. Puntos normalizados (0-1). */
export type SceneObject = {
  id: string;
  kind: ObjectKind;
  points: [number, number][];
  color: string;
  width: number;
  opacity: number;
  hidden: boolean;
  text?: string;
  fontSize?: number;
};

export const DEFAULT_STROKE_COLOR = "#3c59d5";
export const DEFAULT_STROKE_WIDTH = 3;
export const DEFAULT_STROKE_OPACITY = 1;

/** Tamaño del texto como fracción de la altura del lienzo (≈ 28 px en 700 px). */
export const DEFAULT_FONT_SIZE = 0.04;

/** Compara `seq` lexicográficamente: el formato `{millis:D13}-{n:D4}` lo garantiza. */
function bySeq(a: { seq: string }, b: { seq: string }): number {
  return a.seq < b.seq ? -1 : a.seq > b.seq ? 1 : 0;
}

/**
 * Pliega el log en la escena visible.
 *
 * El `strokeId` es la identidad del objeto. Solo `freehand` se reparte en varios
 * chunks (~100 ms cada uno) y se fusiona; las formas y el texto llegan en un único
 * evento, porque no tiene sentido emitirlos a medias.
 */
export function buildScene(chunks: Chunk[]): SceneObject[] {
  const order: string[] = [];
  const byId = new Map<string, SceneObject>();

  for (const chunk of [...chunks].sort(bySeq)) {
    if (chunk.type === "stroke") {
      if (!chunk.points || chunk.points.length === 0) continue;

      const id = chunk.strokeId ?? `seq:${chunk.seq}`;
      const existing = byId.get(id);

      // Solo el lápiz acumula tramos; una forma repetida con el mismo id sería un
      // error del cliente y se ignora (la primera gana).
      if (existing) {
        if (existing.kind === "freehand") existing.points.push(...chunk.points);
        continue;
      }

      byId.set(id, {
        id,
        kind: chunk.kind ?? "freehand",
        points: [...chunk.points],
        color: chunk.color ?? DEFAULT_STROKE_COLOR,
        width: chunk.width ?? DEFAULT_STROKE_WIDTH,
        opacity: chunk.opacity ?? DEFAULT_STROKE_OPACITY,
        hidden: false,
        ...(chunk.text ? { text: chunk.text } : {}),
        ...(chunk.fontSize ? { fontSize: chunk.fontSize } : {}),
      });
      order.push(id);
      continue;
    }

    if (chunk.type === "clear") {
      // Los logs antiguos solo tienen `stroke` y `clear`: se traduce a «oculta todo
      // lo anterior», así el historial ya guardado se reproduce igual.
      for (const object of byId.values()) object.hidden = true;
      continue;
    }

    if (chunk.type === "hide" || chunk.type === "show") {
      const hidden = chunk.type === "hide";
      for (const target of chunk.targetIds ?? []) {
        const object = byId.get(target);
        if (object) object.hidden = hidden;
      }
    }
  }

  return order.map((id) => byId.get(id)!);
}

/** Objetos visibles. Es lo que se dibuja y lo que cuenta para el tutor. */
export function visibleObjects(scene: SceneObject[]): SceneObject[] {
  return scene.filter((object) => !object.hidden && object.points.length > 0);
}

/** Muestras del contorno de una elipse. Suficiente para borrar, barato de calcular. */
const ELLIPSE_STEPS = 32;

/**
 * Contorno del objeto como polilínea normalizada.
 *
 * Es lo que permite tener **un solo** hit-test para todo: la goma mide distancia
 * punto-segmento contra este contorno, en vez de necesitar una ecuación por forma.
 * Para el texto devuelve el rectángulo de su caja, así se borra tocando cualquier
 * parte de la palabra.
 */
export function outlinePoints(object: SceneObject): [number, number][] {
  const [a, b] = object.points;
  if (!b) return object.points;

  switch (object.kind) {
    case "rect":
      return [a, [b[0], a[1]], b, [a[0], b[1]], a];

    case "ellipse": {
      const cx = (a[0] + b[0]) / 2;
      const cy = (a[1] + b[1]) / 2;
      const rx = Math.abs(b[0] - a[0]) / 2;
      const ry = Math.abs(b[1] - a[1]) / 2;

      return Array.from({ length: ELLIPSE_STEPS + 1 }, (_, index) => {
        const angle = (index / ELLIPSE_STEPS) * Math.PI * 2;
        return [cx + rx * Math.cos(angle), cy + ry * Math.sin(angle)] as [number, number];
      });
    }

    case "text":
      return textBox(object);

    case "sqrt":
      // El rectángulo de su caja: la goma la borra tocando el gancho o la barra.
      return [a, [b[0], a[1]], b, [a[0], b[1]], a];

    // `line`, `arrow` y `freehand` ya son polilíneas.
    default:
      return object.points;
  }
}

/**
 * Caja del texto: la esquina es la línea base, así que sube una altura de fuente y
 * se extiende a lo ancho por una estimación por carácter (el canvas no mide sin
 * contexto y aquí no lo hay).
 */
function textBox(object: SceneObject): [number, number][] {
  const [x, y] = object.points[0];
  const size = (object.fontSize ?? DEFAULT_FONT_SIZE) * 1.15;
  const width = (object.text?.length ?? 1) * size * 0.55;

  return [
    [x, y - size],
    [x + width, y - size],
    [x + width, y],
    [x, y],
    [x, y - size],
  ];
}

/** Punta de la flecha: dos trazos desde el extremo hacia atrás. */
function drawArrowHead(
  context: CanvasRenderingContext2D,
  from: [number, number],
  to: [number, number],
  width: number,
): void {
  const dx = to[0] - from[0];
  const dy = to[1] - from[1];
  const angle = Math.atan2(dy, dx);
  const length = Math.max(10, width * 3.5);
  const spread = Math.PI / 7;

  context.beginPath();
  context.moveTo(to[0], to[1]);
  context.lineTo(
    to[0] - length * Math.cos(angle - spread),
    to[1] - length * Math.sin(angle - spread),
  );
  context.moveTo(to[0], to[1]);
  context.lineTo(
    to[0] - length * Math.cos(angle + spread),
    to[1] - length * Math.sin(angle + spread),
  );
  context.stroke();
}

/**
 * Pinta los objetos indicados **sin** limpiar antes.
 *
 * Va separado de `renderScene` a propósito: el lienzo se pinta en dos capas (escena
 * confirmada + objeto en curso) y limpiar en la segunda borraría la primera.
 *
 * El contexto llega **ya escalado** por el DPR (`ctx.setTransform`), así que aquí se
 * trabaja en píxeles CSS.
 */
export function drawObjects(
  context: CanvasRenderingContext2D,
  objects: SceneObject[],
  width: number,
  height: number,
): void {
  context.lineCap = "round";
  context.lineJoin = "round";

  for (const object of objects) {
    if (object.hidden || object.points.length === 0) continue;

    context.globalAlpha = object.opacity;
    context.strokeStyle = object.color;
    context.fillStyle = object.color;
    context.lineWidth = object.width;

    const [a, b] = object.points;

    switch (object.kind) {
      case "rect": {
        if (!b) break;
        // `strokeRect` con coordenadas normalizadas a píxeles, sin signo: el arrastre
        // puede ir en cualquier dirección.
        context.strokeRect(
          Math.min(a[0], b[0]) * width,
          Math.min(a[1], b[1]) * height,
          Math.abs(b[0] - a[0]) * width,
          Math.abs(b[1] - a[1]) * height,
        );
        break;
      }

      case "ellipse": {
        if (!b) break;
        const cx = ((a[0] + b[0]) / 2) * width;
        const cy = ((a[1] + b[1]) / 2) * height;
        const rx = (Math.abs(b[0] - a[0]) / 2) * width;
        const ry = (Math.abs(b[1] - a[1]) / 2) * height;

        if (rx < 0.5 || ry < 0.5) break;
        context.beginPath();
        context.ellipse(cx, cy, rx, ry, 0, 0, Math.PI * 2);
        context.stroke();
        break;
      }

      case "text": {
        const size = (object.fontSize ?? DEFAULT_FONT_SIZE) * height;
        // `ctx.font` exige nombres de familia reales: **no** acepta variables CSS. Con
        // `var(--font-sans, …)` la asignación se ignora en silencio y el texto sale a
        // 10 px (el tamaño inicial del contexto), sin ningún error.
        context.font = `${size}px sans-serif`;
        // La línea base es el punto pulsado; `alphabetic` es el default y coincide con
        // la caja que calcula `textBox`, así que la goma acierta donde se ve.
        context.textBaseline = "alphabetic";
        context.fillText(object.text ?? "", a[0] * width, a[1] * height);
        break;
      }

      case "sqrt": {
        if (!b) break;

        // Gancho de la raíz + barra superior. Se dibuja con trazos, no con el carácter
        // `√`, para que la barra cubra exactamente lo que el tutor quiera encerrar bajo
        // la raíz.
        const x1 = a[0] * width;
        const y1 = a[1] * height;
        const x2 = b[0] * width;
        const y2 = b[1] * height;

        const top = Math.min(y1, y2);
        const bottom = Math.max(y1, y2);
        const left = Math.min(x1, x2);
        const right = Math.max(x1, x2);

        const height_ = bottom - top;
        if (height_ < 2 || right - left < 2) break;

        // Proporciones del gancho, relativas a la altura de la caja.
        const hookEnd = left + Math.min((right - left) * 0.18, height_ * 0.35);
        const notchY = bottom - height_ * 0.18;
        const apexY = top + height_ * 0.12;

        context.beginPath();
        context.moveTo(left, notchY);
        context.lineTo(left + (hookEnd - left) * 0.45, bottom);
        context.lineTo(hookEnd, apexY);
        context.lineTo(right, apexY);
        context.stroke();
        break;
      }

      case "line":
      case "arrow": {
        if (!b) break;
        context.beginPath();
        context.moveTo(a[0] * width, a[1] * height);
        context.lineTo(b[0] * width, b[1] * height);
        context.stroke();

        if (object.kind === "arrow") {
          drawArrowHead(
            context,
            [a[0] * width, a[1] * height],
            [b[0] * width, b[1] * height],
            object.width,
          );
        }
        break;
      }

      default: {
        // `freehand`: polilínea. Un solo punto (un toque) no dibuja nada con
        // `stroke()`, así que se pinta un punto relleno.
        if (object.points.length === 1) {
          context.beginPath();
          context.arc(a[0] * width, a[1] * height, object.width / 2, 0, Math.PI * 2);
          context.fill();
          break;
        }

        context.beginPath();
        object.points.forEach(([x, y], index) => {
          if (index === 0) context.moveTo(x * width, y * height);
          else context.lineTo(x * width, y * height);
        });
        context.stroke();
      }
    }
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
  scene: SceneObject[],
  width: number,
  height: number,
): void {
  context.clearRect(0, 0, width, height);
  drawObjects(context, scene, width, height);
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
 * Objetos que toca el puntero.
 *
 * El cálculo se hace en **píxeles**, no en coordenadas normalizadas: como x se
 * normaliza por el ancho e y por el alto, una tolerancia circular en ese espacio sale
 * elíptica en pantalla y la goma «acertaría» distinto en horizontal y en vertical.
 *
 * `point` llega normalizado (0-1) porque es lo que da el canvas; `tolerancePx` es el
 * radio de la goma en píxeles CSS.
 */
export function hitTest(
  scene: SceneObject[],
  point: [number, number],
  tolerancePx: number,
  width: number,
  height: number,
): string[] {
  if (width <= 0 || height <= 0) return [];

  const px = point[0] * width;
  const py = point[1] * height;
  const hits: string[] = [];

  for (const object of scene) {
    if (object.hidden || object.points.length === 0) continue;

    // El grosor también cuenta: uno de 20 px es más fácil de acertar.
    const reach = tolerancePx + object.width / 2;
    const outline = outlinePoints(object).map(
      ([x, y]) => [x * width, y * height] as [number, number],
    );

    if (outline.length === 1) {
      const [ax, ay] = outline[0];
      if (Math.hypot(px - ax, py - ay) <= reach) hits.push(object.id);
      continue;
    }

    for (let index = 1; index < outline.length; index += 1) {
      const [ax, ay] = outline[index - 1];
      const [bx, by] = outline[index];

      if (distanceToSegment(px, py, ax, ay, bx, by) <= reach) {
        hits.push(object.id);
        break; // un objeto se borra entero: no hace falta seguir recorriéndolo
      }
    }
  }

  return hits;
}
