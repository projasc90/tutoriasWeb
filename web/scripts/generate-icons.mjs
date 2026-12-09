/**
 * Genera los iconos del sitio a partir del arte de marca TH.
 *
 * Fuente: `design/brand/tuthoras-icon.png` (1480×1480: tile azul sobre lienzo
 * claro). Produce:
 *   - app/favicon.ico          ICO multi-tamaño 16/32/48 (payload PNG)
 *   - app/icon.png             512×512 (favicon moderno, esquinas transparentes)
 *   - app/apple-icon.png       180×180 a sangre (iOS aplica su propia máscara)
 *   - public/icons/icon-*.png  URLs estables para el manifest (+ maskable)
 *
 * Uso: `npm run icons` (desde `web/`). Repetir solo si cambia el arte de marca.
 */
import { mkdir, writeFile } from "node:fs/promises";
import sharp from "sharp";

const ROOT = new URL("../", import.meta.url).pathname;
const SRC = `${ROOT}../design/brand/tuthoras-icon.png`;
const APP = `${ROOT}app/`;
const PUBLIC_ICONS = `${ROOT}public/icons/`;

/** Fondo del lienzo del arte original y azul del tile de marca. */
const CANVAS = [238, 237, 246];
const BLUE = [60, 90, 213];
const CANVAS_TOL = 12;

const { data, info } = await sharp(SRC).raw().toBuffer({ resolveWithObject: true });
const { width: W, height: H, channels: C } = info;

const rgbAt = (x, y) => {
  const i = (y * W + x) * C;
  return [data[i], data[i + 1], data[i + 2]];
};
const isTile = ([r, , b]) => b > 170 && b - r > 60;

// 1) Bounding box del tile azul, para descartar el lienzo claro alrededor.
let minX = W;
let maxX = -1;
let minY = H;
let maxY = -1;
for (let y = 0; y < H; y++) {
  for (let x = 0; x < W; x++) {
    if (!isTile(rgbAt(x, y))) continue;
    if (x < minX) minX = x;
    if (x > maxX) maxX = x;
    if (y < minY) minY = y;
    if (y > maxY) maxY = y;
  }
}
const side = Math.max(maxX - minX + 1, maxY - minY + 1);

// 2) Copia RGB del recorte, para clasificar lienzo sin volver a leer el original.
const tileRGB = Buffer.alloc(side * side * 3);
for (let y = 0; y < side; y++) {
  for (let x = 0; x < side; x++) {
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

// 3) Flood fill desde los bordes: solo el lienzo exterior se vuelve transparente.
//    El glifo blanco queda encerrado por el tile y se conserva intacto.
const outside = new Uint8Array(side * side);
const stack = [];
for (let x = 0; x < side; x++) stack.push(x, side - 1 - x);
for (let y = 0; y < side; y++) stack.push(y * side, y * side + side - 1);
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

// 4) Alpha: 0 fuera, 255 dentro y cobertura fraccional en el anillo del borde
//    (el contorno del squircle es azul mezclado con el lienzo claro).
const U = [BLUE[0] - CANVAS[0], BLUE[1] - CANVAS[1], BLUE[2] - CANVAS[2]];
const UU = U[0] ** 2 + U[1] ** 2 + U[2] ** 2;
const rgba = Buffer.alloc(side * side * 4);
for (let y = 0; y < side; y++) {
  for (let x = 0; x < side; x++) {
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
        // Des-premultiplicar: color propio del píxel del tile, sin halo claro.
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

const tile = sharp(rgba, { raw: { width: side, height: side, channels: 4 } });
const px = (size) => tile.clone().resize(size, size, { fit: "cover" }).png({ compressionLevel: 9 });

await mkdir(PUBLIC_ICONS, { recursive: true });

// 5) Favicon moderno (512) con esquinas transparentes.
await px(512).toFile(`${APP}icon.png`);

// 6) iOS: fondo a sangre porque el sistema aplica su propia máscara.
await px(180).flatten({ background: BLUE }).toFile(`${APP}apple-icon.png`);

// 7) Manifest: URLs estables + variante maskable (tile al 80% sobre azul plano,
//    así el recorte circular/squircle de Android nunca corta el monograma).
await px(192).toFile(`${PUBLIC_ICONS}icon-192.png`);
await px(512).toFile(`${PUBLIC_ICONS}icon-512.png`);
await px(410)
  .flatten({ background: BLUE })
  .extend({ top: 51, bottom: 51, left: 51, right: 51, background: BLUE })
  .toFile(`${PUBLIC_ICONS}maskable-512.png`);

// 8) favicon.ico multi-tamaño (16/32/48) con payload PNG dentro del ICO.
const icoSizes = [16, 32, 48];
const blobs = [];
for (const size of icoSizes) {
  blobs.push(await px(size).toBuffer());
}
const header = Buffer.alloc(6);
header.writeUInt16LE(0, 0); // reservado
header.writeUInt16LE(1, 2); // 1 = icono
header.writeUInt16LE(icoSizes.length, 4);
let offset = 6 + 16 * icoSizes.length;
const entries = icoSizes.map((size, index) => {
  const entry = Buffer.alloc(16);
  entry[0] = size === 256 ? 0 : size; // ancho
  entry[1] = size === 256 ? 0 : size; // alto
  entry.writeUInt16LE(1, 4); // planos
  entry.writeUInt16LE(32, 6); // bits por píxel
  entry.writeUInt32LE(blobs[index].length, 8);
  entry.writeUInt32LE(offset, 12);
  offset += blobs[index].length;
  return entry;
});
await writeFile(`${APP}favicon.ico`, Buffer.concat([header, ...entries, ...blobs]));

console.log("iconos generados", { tile: [minX, minY, side], icoSizes });
