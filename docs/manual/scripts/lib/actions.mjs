/**
 * Acciones interactivas opcionales de una captura.
 *
 * Cada paso de `steps.mjs` puede declarar `action: "<nombre>"`. Aquí viven las
 * implementaciones: nada de lógica de navegación en `capture.mjs`, que solo
 * orquesta. Todas deben ser **idempotentes** y fallar de forma controlada
 * (lanzan y el orquestador anota el paso como fallido y continúa).
 */

/** Escribe en el buscador del directorio para ilustrar el filtrado. */
async function searchDirectory(page, step, ctx) {
  const input = page.getByPlaceholder("Buscar por materia, nombre o tema...");
  await input.waitFor({ state: "visible", timeout: 15_000 });
  await input.fill(ctx.search);
  // El directorio filtra en cliente con un pequeño debounce.
  await page.waitForTimeout(900);
}

/**
 * Abre el diálogo de calificación desde "Mis reservas".
 * Solo funciona si el estudiante tiene una sesión elegible; si no, el paso se
 * marca como omitido y queda registrado en `imagenes/MISSING.md`.
 */
async function openReviewDialog(page, _step, _ctx) {
  const button = page.getByRole("button", { name: /calificar sesión/i }).first();
  await button.waitFor({ state: "visible", timeout: 10_000 });
  await button.click();
  await page.waitForSelector('[role="dialog"]', { state: "visible", timeout: 10_000 });
  await page.waitForTimeout(400);
}

/**
 * Descubre el primer tutor del directorio para capturar su perfil público.
 * Devuelve `null` si el directorio no tiene resultados (nunca inventamos una URL).
 */
export async function discoverTutorId(page, baseUrl) {
  await page.goto(new URL("/tutores", baseUrl).toString(), { waitUntil: "networkidle" });
  const link = page.locator('a[href^="/tutores/"]').first();
  if ((await link.count()) === 0) return null;
  const href = await link.getAttribute("href");
  const match = /^\/tutores\/([^/?#]+)/.exec(href ?? "");
  return match?.[1] ?? null;
}

/**
 * Descubre la primera reserva del estudiante para capturar el checkout.
 * Devuelve `null` si no hay reservas activas.
 */
export async function discoverReservationId(page) {
  const link = page.locator('a[href^="/checkout/"]').first();
  if ((await link.count()) === 0) return null;
  const href = await link.getAttribute("href");
  const match = /^\/checkout\/([^/?#]+)/.exec(href ?? "");
  return match?.[1] ?? null;
}

/** Nombre de acción → implementación. */
export const ACTIONS = {
  searchDirectory,
  openReviewDialog,
};

/** Ejecuta la acción declarada por el paso (si tiene). */
export async function runAction(page, step, ctx) {
  if (!step.action) return;
  const action = ACTIONS[step.action];
  if (!action) throw new Error(`Acción desconocida: ${step.action}`);
  await action(page, step, ctx);
}
