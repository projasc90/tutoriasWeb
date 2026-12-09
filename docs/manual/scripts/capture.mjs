#!/usr/bin/env node
/**
 * Captura las pantallas del manual de usuario con Playwright.
 *
 *   node scripts/capture.mjs                      # todos los grupos
 *   node scripts/capture.mjs --group public        # solo público (sin sesión)
 *   node scripts/capture.mjs --group admin --base https://tuthoras.study
 *   node scripts/capture.mjs --only perfil-tutor  # una captura suelta
 *
 * Por qué un perfil persistente y no `storageState`: la web guarda la sesión en
 * `localStorage["auralearn.auth"]` (`web/lib/api.ts`) y **no** usa cookies. Con
 * `launchPersistentContext` el login manual con Google sobrevive entre corridas,
 * así que solo hay que iniciar sesión la primera vez de cada rol.
 *
 * Por qué Chrome real (`channel: "chrome"`): Google rechaza los navegadores
 * empaquetados de Playwright en el flujo de OAuth.
 *
 * El script **nunca** inicia sesión por ti: si el perfil no tiene sesión válida,
 * avisa, te deja actuar en la ventana abierta y espera a que pulses Enter.
 */

import { chromium } from "playwright";
import { mkdir, writeFile, appendFile } from "node:fs/promises";
import { existsSync } from "node:fs";
import path from "node:path";
import process from "node:process";

import {
  GROUPS,
  GROUP_AUTH,
  PROFILE_DIR,
  SESSION_EXPR,
  STEPS,
  VIEWPORT,
  fileName,
  stepsFor,
} from "./lib/steps.mjs";
import { runAction, discoverTutorId, discoverReservationId } from "./lib/actions.mjs";
import { redact } from "./lib/redact.mjs";

const ROOT = path.resolve(import.meta.dirname, "..");
const OUT_DIR = path.join(ROOT, "imagenes");
const MISSING_FILE = path.join(OUT_DIR, "MISSING.md");

const ROLE_LABEL = {
  Estudiante: "estudiante",
  Tutor: "tutor",
  Admin: "administrador",
};

// ── CLI ──────────────────────────────────────────────────────────────────────

function parseArgs(argv) {
  const args = { group: null, only: null, base: "https://tuthoras.study", keepOpen: false, cdp: null };
  for (let i = 0; i < argv.length; i += 1) {
    const arg = argv[i];
    if (arg === "--group") args.group = argv[++i];
    else if (arg === "--only") args.only = argv[++i];
    else if (arg === "--base") args.base = argv[++i];
    else if (arg === "--cdp") args.cdp = argv[++i];
    else if (arg === "--keep-open") args.keepOpen = true;
    else if (arg === "--help" || arg === "-h") {
      console.log(
        [
          "Uso: node scripts/capture.mjs [opciones]",
          "",
          "  --group <public|student|tutor|admin>  grupo a capturar (por defecto: todos)",
          "  --only <id>                           una sola captura, por su id",
          "  --base <url>                          sitio a capturar (defecto: https://tuthoras.study)",
          "  --cdp <url>                           reutiliza un Chrome abierto, p. ej. http://127.0.0.1:9222",
          "  --keep-open                           no cerrar el navegador al terminar",
          "",
          "Para reutilizar tu Chrome (la sesión que ya tienes iniciada):",
          '  /Applications/Google\\ Chrome.app/Contents/MacOS/Google\\ Chrome \\',
          "    --remote-debugging-port=9222 --user-data-dir=\"$HOME/.cache/tuthoras-manual\"",
          "  node scripts/capture.mjs --cdp http://127.0.0.1:9222 --group student",
        ].join("\n"),
      );
      process.exit(0);
    }
  }
  return args;
}

// ── Utilidades ──────────────────────────────────────────────────────────────

/** Ruta absoluta de un paso sustituyendo `{tutorId}` / `{reservationId}`. */
function resolvePath(step, ctx, baseUrl) {
  let href = step.path;
  if (href.includes("{tutorId}")) {
    if (!ctx.tutorId) return null;
    href = href.replace("{tutorId}", ctx.tutorId);
  }
  if (href.includes("{reservationId}")) {
    if (!ctx.reservationId) return null;
    href = href.replace("{reservationId}", ctx.reservationId);
  }
  return new URL(href, baseUrl).toString();
}

/**
 * Centra una sección en la ventana.
 *
 * `scrollIntoViewIfNeeded` no basta cuando la página se carga con hash: el
 * router de Next puede reponer la posición y las animaciones de entrada cambian
 * la altura del documento después del primer scroll. Se comprueba el `scrollY`
 * real y se reintenta una vez.
 *
 * `target` admite dos formas:
 *  - `#ancla`        → selector CSS
 *  - `texto:<parte>` → primer encabezado que contiene ese texto. Necesario
 *    porque varias secciones de la portada no tienen `id` y el CMS permite
 *    reordenarlas y ocultarlas.
 */
async function scrollToSection(page, target) {
  const isText = target.startsWith("texto:");
  const needle = target.slice("texto:".length);

  for (let attempt = 0; attempt < 3; attempt += 1) {
    const moved = await page.evaluate(
      ({ isText, needle, selector }) => {
        let el = null;
        if (isText) {
          const normalize = (value) =>
            (value ?? "")
              .normalize("NFD")
              .replace(/[\u0300-\u036f]/g, "")
              .toLowerCase();
          const wanted = normalize(needle);
          el = [...document.querySelectorAll("h1, h2, h3")].find((heading) =>
            normalize(heading.textContent).includes(wanted),
          );
        } else {
          el = document.querySelector(selector);
        }
        if (!el) return false;

        const top = el.getBoundingClientRect().top + window.scrollY - 88; // header pegajoso
        window.scrollTo({ top: Math.max(0, top), behavior: "instant" });
        return window.scrollY > 8 || el.getBoundingClientRect().top > 0;
      },
      { isText, needle, selector: target },
    );

    await page.waitForTimeout(500);
    if (moved) return true;
  }
  return false;
}

/**
 * Espera a que la página esté "quieta": red resuelta, fuentes cargadas y
 * animaciones de entrada terminadas (`tw-animate-css` tarda ~500 ms).
 */
async function settle(page) {
  await page.waitForLoadState("networkidle").catch(() => {});
  await page.evaluate(() => document.fonts?.ready).catch(() => {});
  await page.waitForTimeout(700);
}

/** Captura la ventana visible o la página completa, acotada si hace falta. */
async function takeScreenshot(page, step, target) {
  if (step.kind === "viewport") {
    if (step.scrollTo) {
      const ok = await scrollToSection(page, step.scrollTo);
      if (!ok) throw new Error(`No se pudo centrar ${step.scrollTo}`);
    }
    await page.screenshot({ path: target });
    return;
  }

  if (!step.maxHeight) {
    await page.screenshot({ path: target, fullPage: true });
    return;
  }

  // Vista muy alta (editor de contenido): se acota la altura para que la imagen
  // siga siendo legible en un PDF A4.
  const { height } = await page.evaluate(() => ({
    height: document.documentElement.scrollHeight,
  }));
  await page.screenshot({
    path: target,
    clip: { x: 0, y: 0, width: VIEWPORT.width, height: Math.min(height, step.maxHeight) },
  });
}

/** Registra un paso que no se pudo capturar, para que el manual lo documento. */
async function noteMissing({ step, group, reason }) {
  const line = `| \`${step.id}\` | ${group} | ${step.path} | ${reason} |\n`;
  if (!existsSync(MISSING_FILE)) {
    await writeFile(
      MISSING_FILE,
      "# Capturas no generadas\n\nRutas que el manual documenta con texto porque no había datos reales al capturar.\n\n| Paso | Grupo | Ruta | Motivo |\n|------|-------|-------|--------|\n",
      "utf8",
    );
  }
  await appendFile(MISSING_FILE, line, "utf8");
}

/**
 * Espera a que el perfil tenga sesión del rol pedido.
 *
 * No pide pulsar Enter en la terminal: sondea `localStorage` cada segundo. Así
 * el login se hace en el navegador y el script arranca solo en cuanto detecta la
 * sesión, sin depender de que la ventana de la terminal tenga foco.
 *
 * Importante: el perfil de Chrome solo persiste al cerrarse limpiamente. Si la
 * ventana se cierra antes de terminar, la sesión se pierde y hay que repetir.
 */
async function waitForSession(page, baseUrl, role, timeoutMs = 10 * 60 * 1000) {
  const deadline = Date.now() + timeoutMs;
  let announced = false;
  let lastReason = "";

  while (Date.now() < deadline) {
    let session;
    try {
      session = await page.evaluate(SESSION_EXPR);
    } catch (error) {
      // Durante el login la página navega (Google → /panel) y se destruye el
      // contexto de ejecución. Eso NO es un cierre de ventana: se reintenta en
      // el siguiente ciclo. Solo se aborta si el navegador ya no responde.
      if (/Execution context was destroyed|navigating|detached/i.test(error?.message ?? "")) {
        await page.waitForTimeout(1000).catch(() => {});
        continue;
      }
      throw new Error(
        "La ventana de Chrome se cerró antes de detectar la sesión. " +
          "Vuelve a ejecutar el comando y no cierres la ventana hasta que el script termine.",
        { cause: error },
      );
    }

    if (session.ok && session.role === role) {
      if (!announced) console.log(`\n  ✓ Sesión detectada: ${session.name} (${session.role})`);
      return session;
    }

    if (!announced) {
      console.log("");
      console.log("  ┌─────────────────────────────────────────────────────────────────┐");
      console.log(`  │ Inicia sesión como ${ROLE_LABEL[role].padEnd(47)}│`);
      console.log("  │ en la ventana de Chrome que acaba de abrirse.                    │");
      console.log("  │ El script continúa solo al detectar la sesión (máx. 10 min).     │");
      console.log("  │ No cierres esa ventana: el perfil se guarda al terminar.         │");
      console.log("  └─────────────────────────────────────────────────────────────────┘");
      announced = true;
    }

    if (session.reason && session.reason !== lastReason) {
      lastReason = session.reason;
      console.log(`    … esperando (${session.reason})`);
    }

    // Google bloquea el flujo de OAuth en navegadores que considera no
    // confiables («No puedes acceder»). Sin este aviso el script parecería
    // colgado durante 10 minutos.
    const blocked = await page
      .evaluate(() => {
        const text = document.body?.innerText ?? "";
        return (
          location.hostname === "accounts.google.com" &&
          /no puedes acceder|couldn't sign you in|could not sign you in/i.test(text)
        );
      })
      .catch(() => false);

    if (blocked) {
      console.log("");
      console.log("  ✗ Google rechazó este navegador («No puedes acceder»).");
      console.log("    Cierra esa ventana y usa el modo CDP con tu Chrome de siempre:");
      console.log("");
      console.log('    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" \\');
      console.log('      --remote-debugging-port=9222 --user-data-dir="$HOME/.cache/tuthoras-manual"');
      console.log("    node scripts/capture.mjs --cdp http://127.0.0.1:9222 --group student");
      throw new Error("Google bloqueó el login en este navegador.");
    }

    await page.waitForTimeout(1000);
  }

  throw new Error(`Tiempo de espera agotado sin sesión de "${role}".`);
}

/**
 * Si el grupo exige sesión y el perfil no la tiene, espera el login manual.
 * La sesión de otro rol se conserva: sirve para `--login`.
 */
async function ensureSession(page, baseUrl, role) {
  if (!role) return { ok: true };

  await page.goto(new URL("/login", baseUrl).toString(), { waitUntil: "domcontentloaded" });
  const session = await page.evaluate(SESSION_EXPR);

  if (session.ok && session.role === role) {
    console.log(`  ✓ Sesión reutilizada: ${session.name} (${session.role})`);
    return { ok: true };
  }

  if (session.ok) {
    console.log(
      `  ⚠ El perfil tiene una sesión de "${session.role}" y este grupo exige "${ROLE_LABEL[role]}".`,
    );
  }

  const detected = await waitForSession(page, baseUrl, role);
  return { ok: true, session: detected };
}

/**
 * Elige la pestaña de trabajo.
 *
 * Con un perfil propio siempre hay una sola pestaña. Con CDP el Chrome del
 * usuario puede tener muchas: se prefiere una del sitio capturado y, si no hay,
 * se abre una.
 */
async function pickPage(context, baseUrl) {
  const origin = new URL(baseUrl).origin;
  const matching = context.pages().find((page) => page.url().startsWith(origin));
  if (matching) return matching;

  const blank = context.pages().find((page) => page.url() === "about:blank");
  if (blank && context.pages().length === 1) return blank;

  return context.newPage();
}

// ── Orquestación ───────────────────────────────────────────────────────────

async function captureGroup({ group, baseUrl, keepOpen, only, cdp }) {
  let steps = stepsFor(group);
  if (only) steps = STEPS.filter((step) => step.id === only);

  if (steps.length === 0) {
    console.log(`Sin pasos para ${only ? `"${only}"` : `el grupo "${group}"`}.`);
    return { captured: 0, skipped: 0 };
  }

  await mkdir(OUT_DIR, { recursive: true });

  console.log(`\n▶ Grupo ${group} → ${baseUrl} (${steps.length} capturas)`);

  let context;
  let browser = null;
  if (cdp) {
    // Reutiliza el Chrome que el usuario ya tiene abierto (con su sesión real).
    browser = await chromium.connectOverCDP(cdp);
    context = browser.contexts()[0];
    if (!context) throw new Error(`El Chrome en ${cdp} no expone ninguna pestaña.`);
    console.log("  ✓ Conectado al Chrome abierto vía CDP");
  } else {
    const profilePath = path.join(ROOT, PROFILE_DIR(group));
    await mkdir(profilePath, { recursive: true });
    context = await chromium.launchPersistentContext(profilePath, {
      channel: "chrome",
      headless: false,
      viewport: VIEWPORT,
      deviceScaleFactor: 1,
      locale: "es-CR",
      timezoneId: "America/Costa_Rica",
      reducedMotion: "reduce",
      colorScheme: "light",
      // Google OAuth responde «No puedes acceder» a cualquier navegador que se
      // anuncie como automatizado. Playwright añade `--enable-automation` y
      // `--disable-blink-features=AutomationControlled` deja `navigator.webdriver`.
      // Se neutralizan ambos: el flujo de login es manual, no scraping.
      ignoreDefaultArgs: ["--enable-automation"],
      args: ["--disable-blink-features=AutomationControlled", "--excludeSwitches=enable-automation"],
    });
  }

  const page = await pickPage(context, baseUrl);
  if (cdp) await page.setViewportSize(VIEWPORT);
  const ctx = { search: "Cálculo", tutorId: null, reservationId: null };

  let captured = 0;
  let skipped = 0;

  try {
    await ensureSession(page, baseUrl, GROUP_AUTH[group] ?? null);

    // Descubrimiento de ids dinámicos una sola vez por grupo.
    const needsTutor = steps.some((step) => step.path.includes("{tutorId}"));
    if (needsTutor) {
      ctx.tutorId = await discoverTutorId(page, baseUrl);
      if (!ctx.tutorId) console.log("  ⚠ No hay tutores en el directorio: se omitirá el perfil.");
    }

    const needsReservation = steps.some((step) => step.path.includes("{reservationId}"));
    if (needsReservation) {
      await page.goto(new URL("/estudiante/reservas", baseUrl).toString(), {
        waitUntil: "networkidle",
      });
      ctx.reservationId = await discoverReservationId(page);
      if (!ctx.reservationId) {
        console.log("  ⚠ No hay reservas con checkout: se omitirá la captura del pago.");
      }
    }

    for (const step of steps) {
      const target = path.join(OUT_DIR, fileName(step));
      const url = resolvePath(step, ctx, baseUrl);

      if (!url) {
        skipped += 1;
        console.log(`  – ${step.id}: sin datos reales`);
        await noteMissing({ step, group, reason: "Sin datos reales al capturar" });
        continue;
      }

      try {
        await page.goto(url, { waitUntil: "networkidle", timeout: 45_000 });
        await settle(page);
        await runAction(page, step, ctx);

        if (step.redact) {
          const info = await redact(page);
          await page.waitForTimeout(250);
          console.log(`    · redactado: ${info.blurred} nodos, ${info.avatars} avatares`);
        }

        await takeScreenshot(page, step, target);
        captured += 1;
        console.log(`  ✓ ${path.basename(target)}`);
      } catch (error) {
        skipped += 1;
        const reason = error instanceof Error ? error.message.split("\n")[0] : String(error);
        console.log(`  ✗ ${step.id}: ${reason}`);
        if (!step.optional) {
          await noteMissing({ step, group, reason: `Error: ${reason}` });
        } else {
          await noteMissing({ step, group, reason: `Omitido: ${reason}` });
        }
      }
    }
  } finally {
    if (cdp) {
      // Nunca cerrar el Chrome del usuario: se desconecta y él sigue trabajando.
      await browser?.close();
    } else if (!keepOpen) {
      await context.close();
    }
  }

  return { captured, skipped };
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const groups = args.group ? [args.group] : args.only ? ["public"] : GROUPS;

  for (const group of groups) {
    if (!GROUPS.includes(group)) {
      console.error(`Grupo desconocido: ${group}. Usa: ${GROUPS.join(", ")}`);
      process.exit(1);
    }
  }

  // Falla temprano si la base no es una URL absoluta: un `--base localhost:3000`
  // sin esquema produciría capturas de una ruta relativa inexistente.
  try {
    new URL(args.base);
  } catch {
    console.error(`--base debe ser una URL absoluta, por ejemplo https://tuthoras.study`);
    process.exit(1);
  }

  const totals = { captured: 0, skipped: 0 };
  for (const group of groups) {
    const result = await captureGroup({
      baseUrl: args.base,
      keepOpen: args.keepOpen,
      only: args.only,
      cdp: args.cdp,
      group,
    });
    totals.captured += result.captured;
    totals.skipped += result.skipped;
  }

  console.log(`\nTotal: ${totals.captured} capturas, ${totals.skipped} omitidas.`);
  if (totals.skipped > 0) console.log(`Revisa ${MISSING_FILE}`);
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
