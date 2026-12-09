#!/usr/bin/env node
/**
 * Compila `manual.md` en `manual.pdf`.
 *
 *   node scripts/build-pdf.mjs                 # A4 vertical, índice numerado
 *   node scripts/build-pdf.mjs --no-numbers    # índice sin números de página
 *   node scripts/build-pdf.mjs --html          # deja el HTML intermedio
 *   node scripts/build-pdf.mjs --keep-temp     # no borrar el PDF de la 1.ª pasada
 *
 * Decisiones de diseño:
 *  - **`marked` + `page.pdf()`**: control fino de paginación con el mismo Chrome
 *    que usa `capture.mjs`, sin añadir otro runtime.
 *  - **Imágenes en base64**: el HTML es autocontenido y el PDF no depende de
 *    rutas relativas.
 *  - **Dos pasadas para numerar el índice**: se imprime el PDF, se lee en qué
 *    página cayó cada título con `pdfjs-dist` y se vuelve a imprimir con los
 *    números reales. Con una sola pasada solo se podría estimar.
 *  - **Recorte de capturas altas** (`lib/slices.mjs`): una imagen más alta que la
 *    caja útil se empuja a la página siguiente y deja huecos enormes.
 *  - **Marca sin fondo** (`lib/brand.mjs`): el arte original trae lienzo claro.
 */

import { chromium } from "playwright";
import { marked } from "marked";
import sharp from "sharp";
import { readFile, writeFile, readdir, unlink } from "node:fs/promises";
import { existsSync } from "node:fs";
import path from "node:path";
import process from "node:process";

import { ensureMark } from "./lib/brand.mjs";
import { sliceIfTall } from "./lib/slices.mjs";

const ROOT = path.resolve(import.meta.dirname, "..");
const MANUAL_MD = path.join(ROOT, "manual.md");
const MANUAL_PDF = path.join(ROOT, "manual.pdf");
const TEMP_PDF = path.join(ROOT, "manual.pass1.pdf");
const PREVIEW_HTML = path.join(ROOT, "manual.preview.html");
const IMAGES_DIR = path.join(ROOT, "imagenes");
const BRAND_SOURCE = path.resolve(ROOT, "../../design/brand/tuthoras-icon.png");
const BRAND_MARK = path.join(ROOT, "assets/tuthoras-mark.png");

/** Ancho máximo de la imagen incrustada: 2× el ancho útil de una A4. */
const IMAGE_WIDTH = 1400;
const JPEG_QUALITY = 82;

function parseArgs(argv) {
  const args = { numbers: true, html: false, keepTemp: false };
  for (const arg of argv) {
    if (arg === "--no-numbers") args.numbers = false;
    else if (arg === "--html") args.html = true;
    else if (arg === "--keep-temp") args.keepTemp = true;
  }
  return args;
}

// ── Markdown → HTML ────────────────────────────────────────────────────────

/** Slug ASCII: quita acentos para que los anclajes del PDF no se rompan. */
function slugify(text) {
  return text
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

/** Texto plano de un fragmento HTML (para el índice y los pies). */
function plainText(html) {
  return html
    .replace(/<[^>]+>/g, "")
    .replace(/&amp;/g, "&")
    .replace(/&lt;/g, "<")
    .replace(/&gt;/g, ">")
    .replace(/&quot;/g, '"')
    .replace(/&#39;/g, "'")
    .trim();
}

/**
 * Añade `id` a cada `h2`/`h3` y construye el índice.
 *
 * El índice es una rejilla `a` + `span.toc-page` con cifras tabulares: el ancho
 * de la columna de números no cambia, así que las páginas medidas en la primera
 * pasada siguen siendo válidas en la segunda.
 */
function addHeadingIdsAndToc(html, pageNumbers) {
  const entries = [];
  const used = new Map();
  let anchorIndex = 0;

  const withIds = html.replace(/<h([23])>([\s\S]*?)<\/h\1>/g, (_match, level, inner) => {
    const text = plainText(inner);
    let id = slugify(text) || `seccion-${used.size + 1}`;
    const seen = used.get(id) ?? 0;
    used.set(id, seen + 1);
    if (seen > 0) id = `${id}-${seen + 1}`;

    entries.push({ id, text, level: Number(level), anchor: `[[${anchorIndex}]]` });

    // Marcador ASCII invisible junto al título.
    //
    // Localizar un encabezado por su texto en el PDF es frágil: el extractor de
    // pdfjs parte ligaduras («per fi l», «califi car») y algunos títulos quedan
    // sin página. Un token ASCII de 5 pt en blanco se extrae siempre igual y no
    // se ve en el papel.
    const anchor = `<span class="anchor" aria-hidden="true">[[${anchorIndex}]]</span>`;
    anchorIndex += 1;

    return `<h${level} id="${id}">${inner}${anchor}</h${level}>`;
  });

  const items = entries
    .map((entry) => {
      const page = pageNumbers?.[entry.id];
      const number = page === undefined ? "" : String(page);
      return (
        `<li class="toc-h${entry.level}">` +
        `<a href="#${entry.id}">${entry.text}</a>` +
        // Los puntos guía son un elemento real (no `li::after`) para que el
        // número quede siempre al final de la línea, pegado a los puntos.
        `<span class="toc-leader" aria-hidden="true"></span>` +
        `<span class="toc-page" aria-hidden="true">${number}</span>` +
        `</li>`
      );
    })
    .join("\n");

  const toc =
    `<nav class="toc"><h2 class="toc-title" id="__toc">Índice</h2>` +
    `<ul class="toc-list">${items}</ul></nav>`;

  return { html: withIds, toc, entries };
}

/**
 * Convierte cada `![alt](src)` en una figura con pie de foto.
 *
 * `marked` emite `<p><img alt="…"></p>` suelto; en un PDF eso deja una captura
 * sin contexto. El `alt` pasa a ser el pie.
 */
function wrapImagesInFigures(html) {
  return html.replace(/<p>\s*(<img\b[^>]*>)\s*<\/p>/g, (_match, img) => {
    const alt = /alt="([^"]*)"/.exec(img)?.[1] ?? "";
    const caption = alt ? `<figcaption>${alt}</figcaption>` : "";
    return `<figure>${img}${caption}</figure>`;
  });
}

/** Rutas de imagen referenciadas en el Markdown. */
function referencedImages(markdown) {
  const matches = markdown.matchAll(/!\[[^\]]*\]\(([^)\s]+)\)/g);
  return [...matches].map((match) => match[1]).filter((src) => !/^https?:/.test(src));
}

/** PNG → data URI JPEG recomprimido. */
async function encodeImage(buffer, width = IMAGE_WIDTH) {
  const jpeg = await sharp(buffer)
    .resize({ width, withoutEnlargement: true })
    .flatten({ background: "#ffffff" })
    .jpeg({ quality: JPEG_QUALITY, chromaSubsampling: "4:2:0" })
    .toBuffer();
  return `data:image/jpeg;base64,${jpeg.toString("base64")}`;
}

/**
 * Incrusta cada `img` local como data URI.
 *
 * Las capturas que no caben en una página se parten en tramos con
 * `sliceIfTall`: cada tramo es su propia `<figure>` con el pie numerado
 * («Directorio de tutores · 1/2»), así el PDF nunca deja media página vacía.
 */
async function inlineImages(html) {
  const tags = [...html.matchAll(/<img\b[^>]*>/g)].map((match) => match[0]);
  const missing = [];
  const split = [];
  let out = html;

  for (const tag of tags) {
    const srcMatch = /src="([^"]+)"/.exec(tag);
    if (!srcMatch) continue;
    const src = srcMatch[1];
    if (/^(https?:|data:)/.test(src)) continue;

    const file = path.resolve(ROOT, src);
    if (!existsSync(file)) {
      missing.push(src);
      out = out.replace(tag, `<p class="missing">Captura no disponible: <code>${src}</code></p>`);
      continue;
    }

    const original = await readFile(file);
    const slices = await sliceIfTall(original);

    if (slices.length === 1) {
      const uri = await encodeImage(slices[0].buffer);
      out = out.replace(tag, tag.replace(srcMatch[0], `src="${uri}"`));
      continue;
    }

    // Figura partida: el pie de cada tramo lleva la descripción y el índice.
    const alt = /alt="([^"]*)"/.exec(tag)?.[1] ?? "";
    const base = alt.split(" · ")[0];
    const figures = [];
    for (const slice of slices) {
      const uri = await encodeImage(slice.buffer);
      const label = `${base} · ${slice.index + 1}/${slice.total}`;
      figures.push(
        `<figure class="slice">` +
          `<img src="${uri}" alt="${label}" />` +
          `<figcaption>${label}</figcaption>` +
          `</figure>`,
      );
    }
    split.push({ src, total: slices.length });

    // Sustituye la figura entera que envolvía este `img`.
    const escaped = tag.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    const pattern = new RegExp(
      `<figure>\\s*${escaped}\\s*(?:<figcaption>[\\s\\S]*?</figcaption>)?\\s*</figure>`,
    );
    out = out.replace(pattern, figures.join("\n"));
  }

  return { html: out, missing, split };
}

/** Portada con la marca sin fondo. */
async function coverHtml(markUri) {
  const today = new Intl.DateTimeFormat("es-CR", { dateStyle: "long" }).format(new Date());

  return `
  <section class="cover">
    ${markUri ? `<img class="cover-logo" src="${markUri}" alt="TutHoras" />` : ""}
    <h1 class="cover-title">Manual de usuario</h1>
    <p class="cover-sub">Tutorías verificadas para colegio y universidad</p>
    <p class="cover-meta">tuthoras.study · ${today}</p>
    <p class="cover-note">
      Capturas tomadas del sitio publicado. Los datos personales de las pantallas de
      administración aparecen difuminados o no había registros cargados.
    </p>
  </section>`;
}

/**
 * La marca del capítulo va como `::before` del `h2`, no como un párrafo aparte.
 *
 * Con un `<p class="chapter-mark">` delante del `h2`, el párrafo podía quedar
 * solo al final de una página y el `h2` (que rompe página) generaba otra: salía
 * una página en blanco con únicamente la marca. Dentro del encabezado, la marca
 * es parte de su caja y viaja siempre con el título.
 */
function chapterMarkCss(markUri) {
  if (!markUri) return "";
  return `
  /*
   * Marca y título en la misma línea: el h2 pasa a flex y la marca (generada
   * con ::before) queda a la izquierda del texto. Con display:block la marca
   * ocupaba una línea propia y el título caía debajo.
   */
  h2 {
    display: flex; align-items: baseline; gap: 3.5mm;
  }
  h2::before {
    content: ""; flex: 0 0 auto; width: 9mm; height: 9mm;
    align-self: center;
    background: url("${markUri}") center / contain no-repeat;
  }`;
}

const CSS = `
  :root { color-scheme: light; }
  html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
  body {
    font-family: -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
    font-size: 10.5pt; line-height: 1.55; color: #1c1b1f; margin: 0;
  }

  /* ── Portada ──────────────────────────────────────────────────────────── */
  .cover { text-align: center; padding-top: 52mm; page-break-after: always; }
  .cover-logo { width: 84mm; height: auto; margin: 0 auto 10mm; display: block; }
  .cover-title { font-size: 30pt; margin: 0 0 4mm; letter-spacing: -0.02em; color: #3c59d5; }
  .cover-sub { font-size: 13pt; color: #4a4a52; margin: 0 0 2mm; }
  .cover-meta { font-size: 10pt; color: #6b6b74; margin: 0 0 22mm; }
  .cover-note { font-size: 9pt; color: #6b6b74; max-width: 110mm; margin: 0 auto; }

  /* ── Índice ───────────────────────────────────────────────────────────── */
  .toc { page-break-after: always; }
  .toc-title { font-size: 18pt; margin: 0 0 6mm; color: #3c59d5; page-break-before: avoid; }
  .toc-list { list-style: none; padding: 0; margin: 0; }
  .toc-list li {
    display: flex; align-items: baseline; gap: 0; margin: 0 0 2.4mm;
  }
  .toc-list a {
    color: #1c1b1f; text-decoration: none; flex: 0 1 auto; max-width: 78%;
    white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
  }
  /*
   * Puntos guía del índice: una cadena larga recortada por overflow:hidden.
   * No se usa border-bottom:dotted (dibuja una línea fina, no puntos) ni
   * leader() de CSS Generated Content, que Chrome no implementa.
   */
  .toc-leader {
    flex: 1 1 auto; overflow: hidden; min-width: 4mm;
    margin: 0 2mm 0 1.5mm; align-self: center;
    color: #b8b8c4; font-size: 9pt; line-height: 1; letter-spacing: 0.2mm;
  }
  .toc-leader::before {
    content: "....................................................................................................";
  }
  .toc-list .toc-page {
    font-variant-numeric: tabular-nums; font-size: 9.5pt; color: #6b6b74;
    flex: 0 0 auto; min-width: 6mm; text-align: right;
  }
  .toc-h2 { font-weight: 700; font-size: 11.5pt; margin-top: 4mm; }
  /*
   * Indentado de subsecciones. El selector debe incluir .toc-list para ganarle
   * en especificidad a la regla .toc-list li, que fija margin: 0 0 2.4mm; con
   * solo .toc-h3 el margen quedaba anulado y todo salía a la misma altura.
   */
  .toc-list .toc-h3 { margin-left: 14mm; font-size: 10pt; }
  .toc-list .toc-h2 { margin-left: 0; }
  .toc-h3 a { color: #4a4a52; }

  /* ── Capítulos ────────────────────────────────────────────────────────── */
  .toc-title::before { content: none; }

  h2 {
    font-size: 17pt; margin: 0 0 5mm; padding-bottom: 2mm; color: #3c59d5;
    border-bottom: 1.5pt solid #dcdcf0;
    page-break-before: always; page-break-after: avoid; break-after: avoid;
  }
  .toc-title { page-break-before: avoid; }
  h3 {
    font-size: 12.5pt; margin: 7mm 0 3mm; color: #1c1b1f;
    page-break-after: avoid; break-after: avoid;
  }
  h4 { font-size: 11pt; margin: 5mm 0 2mm; page-break-after: avoid; break-after: avoid; }

  p { margin: 0 0 3mm; orphans: 2; widows: 2; }

  /*
   * El separador --- del Markdown se convierte en un hr. Si cae al final de una
   * página, ocupa una página propia y el h2 (que rompe página) genera otra: sale
   * una página en blanco. Los capítulos ya llevan su línea superior, así que el
   * separador no aporta nada en el PDF.
   */
  hr { display: none; }
  ul, ol { margin: 0 0 3.5mm; padding-left: 6mm; }
  li { margin-bottom: 1.2mm; }
  code {
    font-family: ui-monospace, "SF Mono", Menlo, monospace; font-size: 9pt;
    background: #f2f2f7; padding: 0.3mm 1mm; border-radius: 2pt;
  }
  strong { color: #1c1b1f; }
  a { color: #3c59d5; }

  /* ── Figuras ──────────────────────────────────────────────────────────── */
  figure {
    margin: 4mm 0 6mm; page-break-inside: avoid; break-inside: avoid; text-align: center;
  }
  figure img {
    /* Alto máximo = caja útil menos pie y márgenes: nunca se empuja sola. */
    max-height: 200mm; max-width: 100%; width: auto; height: auto;
    border: 0.5pt solid #dcdce4; border-radius: 3pt; display: inline-block;
  }
  figure.slice img { max-height: 190mm; }
  figcaption {
    font-size: 8.5pt; color: #6b6b74; margin-top: 1.5mm; text-align: center;
    page-break-before: avoid; break-before: avoid;
  }

  /*
   * Marcador invisible para localizar el título en el PDF impreso.
   *
   * NO usar opacity:0 ni display:none: Chrome deja de pintar el texto y pdfjs
   * no lo encuentra. Blanco sobre papel blanco se imprime invisible pero sí
   * existe en la capa de texto.
   */
  .anchor { font-size: 5pt; line-height: 0; color: #ffffff; }

  /* ── Tablas ──────────────────────────────────────────────────────────── */
  table {
    width: 100%; border-collapse: collapse; font-size: 9pt; margin: 0 0 5mm;
    page-break-inside: avoid; break-inside: avoid;
  }
  thead { page-break-after: avoid; break-after: avoid; }
  tr { page-break-inside: avoid; break-inside: avoid; }
  th, td {
    border: 0.5pt solid #dcdce4; padding: 1.6mm 2mm;
    text-align: left; vertical-align: top;
  }
  th { background: #f6f6fb; font-weight: 700; }

  blockquote {
    margin: 0 0 4mm; padding: 3mm 4mm; background: #f6f6fb;
    border-left: 2.5pt solid #3c59d5; border-radius: 2pt;
    page-break-inside: avoid; break-inside: avoid;
  }
  .missing {
    font-size: 9pt; color: #9a3412; background: #fef3c7; padding: 3mm;
    border-radius: 2pt; page-break-inside: avoid;
  }
`;

// ── Render ────────────────────────────────────────────────────────────────

/** Construye el documento HTML completo con los números de página indicados. */
async function buildHtml({ markdown, markUri, pageNumbers }) {
  const body = await marked.parse(markdown, { gfm: true });
  const withFigures = wrapImagesInFigures(body);
  const { html: inlined, missing, split } = await inlineImages(withFigures);
  const { html: withIds, toc, entries } = addHeadingIdsAndToc(inlined, pageNumbers);
  const html = withIds;

  const documentHtml = `<!doctype html>
<html lang="es">
<head>
  <meta charset="utf-8" />
  <title>Manual de usuario · TutHoras</title>
  <style>${CSS}${chapterMarkCss(markUri)}</style>
</head>
<body>
${await coverHtml(markUri)}
${toc}
${html}
</body>
</html>`;

  return { documentHtml, missing, split, entries };
}

/** Imprime el HTML a PDF con el Chrome instalado. */
async function printPdf(page, outputPath) {
  await page.pdf({
    path: outputPath,
    format: "A4",
    printBackground: true,
    displayHeaderFooter: true,
    margin: { top: "18mm", right: "14mm", bottom: "16mm", left: "14mm" },
    headerTemplate: `<div style="width:100%;font-size:7.5pt;color:#9a9aa4;padding:0 14mm;font-family:-apple-system,Segoe UI,Roboto,sans-serif;">
      Manual de usuario · TutHoras</div>`,
    footerTemplate: `<div style="width:100%;font-size:7.5pt;color:#9a9aa4;text-align:center;font-family:-apple-system,Segoe UI,Roboto,sans-serif;">
      <span class="pageNumber"></span> / <span class="totalPages"></span></div>`,
  });
}

/**
 * Lee en qué página cae cada entrada del índice.
 *
 * Se busca el **marcador ASCII** que se inyecta junto a cada encabezado, no su
 * texto: el extractor de pdfjs parte ligaduras («per fi l», «califi car») y por
 * texto algunos títulos quedaban sin página. El marcador se dibuja en blanco y a
 * 5 pt, así que no se ve en el papel.
 */
async function measurePageNumbers(pdfPath, entries) {
  const pdfjs = await import("pdfjs-dist/legacy/build/pdf.mjs");
  const data = new Uint8Array(await readFile(pdfPath));
  // `getDocument` devuelve la tarea de carga; `doc.destroy()` no existe en todas
  // las versiones, así que se libera por la tarea (`loadingTask.destroy()`).
  const loadingTask = pdfjs.getDocument({ data, useSystemFonts: true });
  const doc = await loadingTask.promise;

  /** Sin espacios: los marcadores llegan partidos por el extractor. */
  const compact = (value) => value.replace(/\s+/g, "");

  const pageTexts = [];
  for (let pageNumber = 1; pageNumber <= doc.numPages; pageNumber += 1) {
    const pdfPage = await doc.getPage(pageNumber);
    const content = await pdfPage.getTextContent();
    const text = content.items.map((item) => ("str" in item ? item.str : "")).join("");
    pageTexts.push(compact(text));
  }

  const pageNumbers = {};
  for (const entry of entries) {
    const needle = compact(entry.anchor);
    const index = pageTexts.findIndex((text) => text.includes(needle));
    if (index >= 0) pageNumbers[entry.id] = index + 1;
  }

  const total = pageTexts.length;
  await loadingTask.destroy();
  return { pageNumbers, total };
}

// ── Principal ─────────────────────────────────────────────────────────────

async function main() {
  const args = parseArgs(process.argv.slice(2));

  if (!existsSync(MANUAL_MD)) {
    console.error(`No existe ${MANUAL_MD}. Escribe el manual antes de generar el PDF.`);
    process.exit(1);
  }

  const markdown = await readFile(MANUAL_MD, "utf8");

  // Aviso temprano: imágenes referenciadas que no existen.
  const referenced = referencedImages(markdown);
  const available = existsSync(IMAGES_DIR)
    ? (await readdir(IMAGES_DIR)).filter((file) => file.endsWith(".png"))
    : [];
  const missingRefs = referenced.filter((src) => !available.includes(path.basename(src)));
  if (missingRefs.length > 0) {
    console.warn(`⚠ ${missingRefs.length} captura(s) referenciadas sin archivo: ${missingRefs.join(", ")}`);
  }

  // Marca sin fondo (se regenera solo si el arte de marca es más nuevo).
  const markPath = await ensureMark(BRAND_SOURCE, BRAND_MARK);
  const markUri = await encodeImage(await readFile(markPath), 320);

  // Se usa el Chrome instalado (`channel`): el Chromium de Playwright no siempre
  // está descargado y aquí solo hace falta imprimir HTML a PDF.
  const browser = await chromium.launch({ channel: "chrome" });
  const page = await browser.newPage();

  let pageNumbers = null;
  const notes = [];

  try {
    if (args.numbers) {
      // Pasada 1: índice sin números (mismo ancho, así las medidas sirven).
      const first = await buildHtml({ markdown, markUri, pageNumbers: null });
      if (args.html) await writeFile(PREVIEW_HTML, first.documentHtml, "utf8");

      await page.setContent(first.documentHtml, { waitUntil: "load" });
      await page.evaluate(() => document.fonts?.ready);
      await printPdf(page, TEMP_PDF);

      try {
        const { pageNumbers: measured, total } = await measurePageNumbers(TEMP_PDF, first.entries);
        pageNumbers = measured;
        const found = Object.keys(measured).length;
        console.log(`  · índice: ${found}/${first.entries.length} títulos en ${total} páginas`);
        if (found < first.entries.length) {
          notes.push(`${first.entries.length - found} título(s) sin página detectada (salen como «—»).`);
        }
      } catch (error) {
        notes.push(`No se pudo medir el índice: ${error.message}`);
        pageNumbers = null;
      }
    }

    // Pasada 2 (o única): con los números reales.
    const final = await buildHtml({ markdown, markUri, pageNumbers });
    if (args.html) await writeFile(PREVIEW_HTML, final.documentHtml, "utf8");

    await page.setContent(final.documentHtml, { waitUntil: "load" });
    await page.evaluate(() => document.fonts?.ready);
    await printPdf(page, MANUAL_PDF);

    if (final.missing.length > 0) {
      console.warn(`⚠ Sin archivo (se marcan en el PDF): ${final.missing.join(", ")}`);
    }
    if (final.split.length > 0) {
      console.log(
        `  · capturas partidas: ${final.split.map((item) => `${path.basename(item.src)} (${item.total})`).join(", ")}`,
      );
    }
    for (const note of notes) console.warn(`⚠ ${note}`);
  } finally {
    await browser.close();
    if (existsSync(TEMP_PDF) && !args.keepTemp) await unlink(TEMP_PDF);
  }

  const { size } = await import("node:fs/promises").then((fs) => fs.stat(MANUAL_PDF));
  console.log(`✓ ${path.relative(process.cwd(), MANUAL_PDF)} (${(size / 1024 / 1024).toFixed(1)} MB)`);
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
