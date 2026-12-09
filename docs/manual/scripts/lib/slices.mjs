/**
 * Recorta capturas demasiado altas para que quepan en una caja A4.
 *
 * El problema que resuelve: `figure img { width: 100% }` con
 * `page-break-inside: avoid` empuja a la página siguiente cualquier captura más
 * alta que la caja útil (182 × 245 mm con los márgenes del manual). El resultado
 * son páginas con un hueco enorme y, aun así, una imagen que desborda.
 *
 * En vez de reducir la captura hasta hacerla ilegible, se parte en tramos
 * verticales con un pequeño solape para que el lector no pierda continuidad.
 * Solo las capturas muy altas se parten; el resto pasa intacto.
 */

import sharp from "sharp";

/**
 * Relación alto/ancho máxima que cabe sin recortar.
 *
 * Caja útil 182 × 245 mm = 1.35, menos el alto del pie de figura y el margen
 * del propio bloque: 1.20 deja aire y evita que una imagen justo por debajo del
 * límite se empuje sola a la página siguiente.
 */
export const MAX_RATIO = 1.2;

/** Solape vertical entre tramos, en px: el lector no pierde el hilo. */
export const OVERLAP = 24;

/**
 * @typedef {object} Slice
 * @property {Buffer} buffer  PNG del tramo.
 * @property {number} index   0-based.
 * @property {number} total   número de tramos.
 */

/**
 * Parte un PNG si su relación alto/ancho supera `maxRatio`.
 *
 * @param {Buffer} buffer     PNG original.
 * @param {{maxRatio?: number, overlap?: number}} [options]
 * @returns {Promise<Slice[]>} uno o varios tramos (siempre al menos uno).
 */
export async function sliceIfTall(buffer, options = {}) {
  const maxRatio = options.maxRatio ?? MAX_RATIO;
  const overlap = options.overlap ?? OVERLAP;

  const meta = await sharp(buffer).metadata();
  const width = meta.width ?? 0;
  const height = meta.height ?? 0;
  if (width === 0 || height === 0) return [{ buffer, index: 0, total: 1 }];

  const ratio = height / width;
  if (ratio <= maxRatio) return [{ buffer, index: 0, total: 1 }];

  // Altura de tramo tal que cada uno cumpla `maxRatio`, más el solape.
  const sliceHeight = Math.floor(width * maxRatio);
  const step = Math.max(1, sliceHeight - overlap);
  const total = Math.max(2, Math.ceil((height - overlap) / step));

  const slices = [];
  for (let index = 0; index < total; index += 1) {
    const top = index * step;
    const available = height - top;
    const h = Math.min(sliceHeight, available);
    if (h <= 0) break;

    const chunk = await sharp(buffer)
      .extract({ left: 0, top, width, height: h })
      .png({ compressionLevel: 9 })
      .toBuffer();

    slices.push({ buffer: chunk, index, total });
  }

  return slices.length > 0 ? slices : [{ buffer, index: 0, total: 1 }];
}
