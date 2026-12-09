#!/usr/bin/env node
/**
 * Compila `manual.md` en `manual.pdf`.
 *
 *   node scripts/build-pdf.mjs                # A4 vertical
 *   node scripts/build-pdf.mjs --landscape    # A4 horizontal (capturas más legibles)
 *   node scripts/build-pdf.mjs --html         # deja el HTML intermedio para depurar
 *
 * Por qué `marked` + `page.pdf()` y no una herramienta todo-en-uno: el manual
 * necesita control fino de paginación (una captura por página, sin cortes) y de
 * escala de las imágenes. `page.pdf()` da eso con el mismo Chromium que ya usa
 * `capture.mjs`, sin añadir otro runtime.
 *
 * Las imágenes se incrustan en base64 para que el HTML sea autocontenido: así el
 * PDF no depende de rutas relativas ni de que el archivo se abra desde esta
 * carpeta.
 */

import { chromium } from "playwright";
import { marked } from "marked";
import sharp from "sharp";
import { readFile, writeFile, readdir } from "node:fs/promises";
import { existsSync } from "node:fs";
import path from "node:path";
import process from "node:process";

const ROOT = path.resolve(import.meta.dirname, "..");
const MANUAL_MD = path.join(ROOT, "manual.md");
const MANUAL_PDF = path.join(ROOT, "manual.pdf");
const IMAGES_DIR = path.join(ROOT, "imagenes");
const BRAND_ICON = path.resolve(ROOT, "../../design/brand/tuthoras-icon.png");

/** Ancho máximo de la imagen incrustada: 2× el ancho útil de una A4. */
const IMAGE_WIDTH = 1400;
const JPEG_QUALITY = 82;

function parseArgs(argv) {
  const args = { landscape: false, html: false };
  for (const arg of argv) {
    if (arg === "--landscape") args.landscape = true;
    else if (arg === "--html") args.html = true;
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

/** Texto plano de un fragmento HTML (para el índice). */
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
 * Añade `id` a los `h2`/`h3` y construye el índice con los `h2` y `h3`.
 * Se hace por post-proceso del HTML en vez de con un renderer propio de `marked`
 * para no depender de la firma interna de `Renderer.heading`, que cambió entre
 * versiones mayores.
 */
function addHeadingIdsAndToc(html) {
  const toc = [];
  const used = new Map();

  const withIds = html.replace(/<h([23])>([\s\S]*?)<\/h\1>/g, (_match, level, inner) => {
    const text = plainText(inner);
    let id = slugify(text) || `seccion-${used.size + 1}`;
    const seen = used.get(id) ?? 0;
    used.set(id, seen + 1);
    if (seen > 0) id = `${id}-${seen + 1}`;

    if (level === "2") toc.push({ id, text, level: 2 });
    else toc.push({ id, text, level: 3 });

    return `<h${level} id="${id}">${inner}</h${level}>`;
  });

  const items = toc
    .map(
      (entry) =>
        `<li class="toc-${entry.level === 2 ? "h2" : "h3"}"><a href="#${entry.id}">${entry.text}</a></li>`,
    )
    .join("\n");

  return { html: withIds, toc: `<nav class="toc"><h2>Índice</h2><ul>${items}</ul></nav>` };
}

/**
 * Convierte `![alt](src)` en una figura con pie de foto.
 *
 * `marked` emite un `<p><img alt="…"></p>` suelto. En un PDF eso deja una
 * captura sin contexto: no se sabe qué se está mirando. Se envuelve en
 * `<figure>` y el texto alternativo pasa a ser el pie.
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

/** Incrusta cada `img` local como data URI recomprimido. */
async function inlineImages(html) {
  const tags = [...html.matchAll(/<img\b[^>]*>/g)].map((match) => match[0]);
  const missing = [];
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

    const buffer = await sharp(file)
      .resize({ width: IMAGE_WIDTH, withoutEnlargement: true })
      .flatten({ background: "#ffffff" })
      .jpeg({ quality: JPEG_QUALITY, chromaSubsampling: "4:2:0" })
      .toBuffer();

    out = out.replace(tag, tag.replace(srcMatch[0], `src="data:image/jpeg;base64,${buffer.toString("base64")}"`));
  }

  return { html: out, missing };
}

/** Portada con la marca del sitio. */
async function coverHtml() {
  let logo = "";
  if (existsSync(BRAND_ICON)) {
    const buffer = await sharp(BRAND_ICON).resize({ width: 320 }).png().toBuffer();
    logo = `<img class="cover-logo" src="data:image/png;base64,${buffer.toString("base64")}" alt="TutHoras" />`;
  }

  const today = new Intl.DateTimeFormat("es-CR", { dateStyle: "long" }).format(new Date());

  return `
  <section class="cover">
    ${logo}
    <h1>Manual de usuario</h1>
    <p class="cover-sub">Tutorías verificadas para colegio y universidad</p>
    <p class="cover-meta">tuthoras.study · ${today}</p>
    <p class="cover-note">
      Capturas tomadas del sitio publicado. Los datos personales de las pantallas de
      administración aparecen difuminados.
    </p>
  </section>`;
}

const CSS = `
  :root { color-scheme: light; }
  html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
  body {
    font-family: -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
    font-size: 10.5pt; line-height: 1.55; color: #1c1b1f; margin: 0;
  }
  .cover { text-align: center; padding-top: 60mm; page-break-after: always; }
  .cover-logo { width: 88mm; height: auto; margin: 0 auto 10mm; display: block; }
  .cover h1 { font-size: 30pt; margin: 0 0 4mm; letter-spacing: -0.02em; color: #3c59d5; }
  .cover-sub { font-size: 13pt; color: #4a4a52; margin: 0 0 2mm; }
  .cover-meta { font-size: 10pt; color: #6b6b74; margin: 0 0 26mm; }
  .cover-note { font-size: 9pt; color: #6b6b74; max-width: 110mm; margin: 0 auto; }

  .toc { page-break-after: always; }
  .toc h2 { font-size: 18pt; margin: 0 0 6mm; color: #3c59d5; }
  .toc ul { list-style: none; padding: 0; margin: 0; }
  .toc li { margin: 0 0 2.2mm; }
  .toc li a { color: #1c1b1f; text-decoration: none; }
  .toc-h2 { font-weight: 700; font-size: 11.5pt; margin-top: 4mm; }
  .toc-h3 { margin-left: 8mm; font-size: 10pt; color: #4a4a52; }

  h2 {
    font-size: 17pt; margin: 0 0 5mm; padding-bottom: 2mm; color: #3c59d5;
    border-bottom: 1.5pt solid #dcdcf0; page-break-before: always; page-break-after: avoid;
  }
  h3 { font-size: 12.5pt; margin: 7mm 0 3mm; color: #1c1b1f; page-break-after: avoid; }
  h4 { font-size: 11pt; margin: 5mm 0 2mm; page-break-after: avoid; }
  p { margin: 0 0 3mm; }
  ul, ol { margin: 0 0 3.5mm; padding-left: 6mm; }
  li { margin-bottom: 1.2mm; }
  code { font-family: ui-monospace, "SF Mono", Menlo, monospace; font-size: 9pt;
    background: #f2f2f7; padding: 0.3mm 1mm; border-radius: 2pt; }
  strong { color: #1c1b1f; }

  figure { margin: 5mm 0 8mm; page-break-inside: avoid; }
  figure img { width: 100%; border: 0.5pt solid #dcdce4; border-radius: 3pt; display: block; }
  figcaption { font-size: 8.5pt; color: #6b6b74; margin-top: 1.5mm; text-align: center; }

  table { width: 100%; border-collapse: collapse; font-size: 9pt; margin: 0 0 5mm; }
  th, td { border: 0.5pt solid #dcdce4; padding: 1.6mm 2mm; text-align: left; vertical-align: top; }
  th { background: #f6f6fb; font-weight: 700; }

  blockquote {
    margin: 0 0 4mm; padding: 3mm 4mm; background: #f6f6fb;
    border-left: 2.5pt solid #3c59d5; border-radius: 2pt;
  }
  .missing { font-size: 9pt; color: #9a3412; background: #fef3c7; padding: 3mm; border-radius: 2pt; }
  a { color: #3c59d5; }
`;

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
  const available = existsSync(IMAGES_DIR) ? (await readdir(IMAGES_DIR)).filter((f) => f.endsWith(".png")) : [];
  const missingBefore = referenced.filter((src) => !available.includes(path.basename(src)));
  if (missingBefore.length > 0) {
    console.warn(`⚠ ${missingBefore.length} captura(s) referenciadas sin archivo: ${missingBefore.join(", ")}`);
  }

  const body = await marked.parse(markdown, { gfm: true });
  const { html: withIds, toc } = addHeadingIdsAndToc(wrapImagesInFigures(body));
  const { html: inlined, missing } = await inlineImages(withIds);

  const documentHtml = `<!doctype html>
<html lang="es">
<head>
  <meta charset="utf-8" />
  <title>Manual de usuario · TutHoras</title>
  <style>${CSS}</style>
</head>
<body>
${await coverHtml()}
${toc}
${inlined}
</body>
</html>`;

  const debugFile = path.join(ROOT, "manual.preview.html");
  if (args.html) {
    await writeFile(debugFile, documentHtml, "utf8");
    console.log(`HTML intermedio: ${debugFile}`);
  }

  // Se usa el Chrome instalado (`channel`): el Chromium que descarga Playwright
  // no siempre está presente y aquí solo hace falta imprimir HTML a PDF.
  const browser = await chromium.launch({ channel: "chrome" });
  const page = await browser.newPage();
  await page.setContent(documentHtml, { waitUntil: "load" });
  await page.evaluate(() => document.fonts?.ready);

  await page.pdf({
    path: MANUAL_PDF,
    format: "A4",
    landscape: args.landscape,
    printBackground: true,
    displayHeaderFooter: true,
    margin: { top: "18mm", right: "14mm", bottom: "16mm", left: "14mm" },
    headerTemplate: `<div style="width:100%;font-size:7.5pt;color:#9a9aa4;padding:0 14mm;font-family:-apple-system,Segoe UI,Roboto,sans-serif;">
      Manual de usuario · TutHoras</div>`,
    footerTemplate: `<div style="width:100%;font-size:7.5pt;color:#9a9aa4;text-align:center;font-family:-apple-system,Segoe UI,Roboto,sans-serif;">
      <span class="pageNumber"></span> / <span class="totalPages"></span></div>`,
  });

  await browser.close();

  if (missing.length > 0) {
    console.warn(`⚠ Sin archivo (se marcan en el PDF): ${missing.join(", ")}`);
  }

  const { size } = await import("node:fs/promises").then((fs) => fs.stat(MANUAL_PDF));
  console.log(`✓ ${path.relative(process.cwd(), MANUAL_PDF)} (${(size / 1024 / 1024).toFixed(1)} MB)`);
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
