/**
 * Deriva el monograma de TutHoras **sin fondo** para el PDF.
 *
 * El arte de marca (`design/brand/tuthoras-icon.png`) es un tile azul con el
 * monograma TH sobre un lienzo claro (`#eeedf6`). Imprimirlo tal cual en un PDF
 * deja un cuadrado claro visible alrededor del squircle, porque el papel es
 * blanco y el lienzo no.
 *
 * Esta es la misma técnica que usa `web/scripts/generate-icons.mjs` (GOTCHA-056),
 * portada aquí para que el manual no dependa de `web/`:
 *  1. bounding box del tile azul (descarta el lienzo exterior),
 *  2. flood fill desde los bordes: solo el lienzo conectado al borde es fondo,
 *  3. alpha fraccional **solo** en el anillo del borde (el contorno del squircle
 *     es azul mezclado con el lienzo), con des-premultiplicado del color para que
 *     no quede halo claro.
 *
 * Resultado cacheado en `assets/tuthoras-mark.png`; se regenera solo si el arte
 * de marca es más nuevo (comparación de `mtime`).
 */

import sharp from "sharp";
import { mkdir, stat } from "node:fs/promises";
import { existsSync } from "node:fs";
import path from "node:path";

/** Fondo del lienzo del arte original y azul del tile de marca. */
const CANVAS = [238, 237, 246];
const BLUE = [60, 90, 213];
const CANVAS_TOL = 12;

/** Lado de salida del monograma. */
const SIZE = 512;

/**
 * @param {string} source  Ruta al PNG original de marca.
 * @param {string} target  Ruta del PNG derivado (RGBA).
 * @param {number} [size]  Lado en px del derivado.
 * @returns {Promise<Buffer>} PNG con transparencia.
 */
export async function buildMark(source, target, size = SIZE) {
  const { data, info } = await sharp(source).raw().toBuffer({ resolveWithObject: true });
  const { width: W, height: H, channels: C } = info;

  const rgbAt = (x, y) => {
    const i = (y * W + x) * C;
    return [data[i], data[i + 1], data[i + 2]];
  };
  const isTile = ([r, , b]) => b > 170 && b - r > 60;

  // 1) Bounding box del tile azul.
  let minX = W;
  let maxX = -1;
  let minY = H;
  let maxY = -1;
  for (let y = 0; y < H; y += 1) {
    for (let x = 0; x < W; x += 1) {
      if (!isTile(rgbAt(x, y))) continue;
      if (x < minX) minX = x;
      if (x > maxX) maxX = x;
      if (y < minY) minY = y;
      if (y > maxY) maxY = y;
    }
  }
  if (maxX < 0) throw new Error(`No se encontró el tile azul en ${source}`);
  const side = Math.max(maxX - minX + 1, maxY - minY + 1);

  // 2) Copia RGB del recorte para clasificar el lienzo sin releer el original.
  const tileRGB = Buffer.alloc(side * side * 3);
  for (let y = 0; y < side; y += 1) {
    for (let x = 0; x < side; x += 1) {
      const [r, g, b] = rgbAt(minX + x, minY + y);
      const i = (y * side + x) * 3;
      tileRGB[i] = r;
      tileRGB[i + 1] = g;
      tileRGB[i + 2] = b;
    }
  }

  const looksCanvas = (x, y) => {
    const i = (y * side + x) * 3;
    return (
      Math.abs(tileRGB[i] - CANVAS[0]) +
        Math.abs(tileRGB[i + 1] - CANVAS[1]) +
        Math.abs(tileRGB[i + 2] - CANVAS[2]) <=
      CANVAS_TOL
    );
  };

  // 3) Flood fill desde los bordes: solo el lienzo exterior es fondo. El
  //    monograma queda encerrado por el tile y se conserva intacto.
  const outside = new Uint8Array(side * side);
  const stack = [];
  for (let x = 0; x < side; x += 1) stack.push(x, side - 1 - x);
  for (let y = 0; y < side; y += 1) stack.push(y * side, y * side + side - 1);
  while (stack.length) {
    const idx = stack.pop();
    const x = idx % side;
    const y = (idx - x) / side;
    if (outside[idx] || !looksCanvas(x, y)) continue;
    outside[idx] = 1;
    if (x > 0) stack.push(idx - 1);
    if (x < side - 1) stack.push(idx + 1);
    if (y > 0) stack.push(idx - side);
    if (y < side - 1) stack.push(idx + side);
  }

  // 4) Alpha 0 fuera, 255 dentro y cobertura fraccional en el anillo del borde.
  const U = [BLUE[0] - CANVAS[0], BLUE[1] - CANVAS[1], BLUE[2] - CANVAS[2]];
  const UU = U[0] ** 2 + U[1] ** 2 + U[2] ** 2;
  const rgba = Buffer.alloc(side * side * 4);

  for (let y = 0; y < side; y += 1) {
    for (let x = 0; x < side; x += 1) {
      const idx = y * side + x;
      if (outside[idx]) continue;

      const isEdge =
        (x > 0 && outside[idx - 1]) ||
        (x < side - 1 && outside[idx + 1]) ||
        (y > 0 && outside[idx - side]) ||
        (y < side - 1 && outside[idx + side]);

      const i = idx * 3;
      const r = tileRGB[i];
      const g = tileRGB[i + 1];
      const b = tileRGB[i + 2];

      let alpha = 255;
      let cr = r;
      let cg = g;
      let cb = b;

      if (isEdge) {
        const a = Math.max(
          0,
          Math.min(
            1,
            ((r - CANVAS[0]) * U[0] + (g - CANVAS[1]) * U[1] + (b - CANVAS[2]) * U[2]) / UU,
          ),
        );
        alpha = Math.round(a * 255);
        if (a > 0.02) {
          // Des-premultiplicar: color propio del tile, sin halo claro.
          cr = Math.max(0, Math.min(255, Math.round((r - (1 - a) * CANVAS[0]) / a)));
          cg = Math.max(0, Math.min(255, Math.round((g - (1 - a) * CANVAS[1]) / a)));
          cb = Math.max(0, Math.min(255, Math.round((b - (1 - a) * CANVAS[2]) / a)));
        }
      }

      const di = idx * 4;
      rgba[di] = cr;
      rgba[di + 1] = cg;
      rgba[di + 2] = cb;
      rgba[di + 3] = alpha;
    }
  }

  await mkdir(path.dirname(target), { recursive: true });
  await sharp(rgba, { raw: { width: side, height: side, channels: 4 } })
    .resize(size, size, { fit: "cover", kernel: "lanczos3" })
    .png({ compressionLevel: 9 })
    .toFile(target);

  return target;
}

/**
 * Devuelve el monograma derivado, generándolo solo si falta o si el arte de
 * marca cambió después.
 *
 * @param {string} source   PNG original de marca.
 * @param {string} target   PNG derivado con alpha.
 * @param {number} [size]
 * @returns {Promise<string>} ruta del derivado.
 */
export async function ensureMark(source, target, size = SIZE) {
  if (!existsSync(source)) throw new Error(`No existe el arte de marca: ${source}`);

  if (existsSync(target)) {
    const [src, dest] = await Promise.all([stat(source), stat(target)]);
    if (dest.mtimeMs >= src.mtimeMs) return target;
  }

  return buildMark(source, target, size);
}
