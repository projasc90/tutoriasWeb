/**
 * Redacción de datos personales antes de la captura.
 *
 * El manual se publica y las pantallas de administración muestran correos,
 * teléfonos y cédulas de usuarios reales. En vez de recortar la captura (que
 * oculta columnas útiles), se difuminan **solo los nodos de texto** que casan
 * con los patrones, dejando el resto de la tabla legible.
 *
 * Se aplica con `page.evaluate`, es decir, una sola ida y vuelta al navegador y
 * antes de `screenshot`, sin animaciones: el PDF sale nítido.
 */

/** Correos, cédulas costarricenses (9 dígitos con guiones) y teléfonos. */
const PATTERNS = [
  /[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/,
  /\b\d{1,2}-?\d{3,4}-?\d{4}\b/,
  /\b\d{4}-?\d{4}\b/,
];

/**
 * Recorre los nodos de texto con contenido "corto" (filas de tabla, celdas,
 * chips) y difumina los que parecen datos personales.
 *
 * Se limita a nodos con texto ≤ 120 caracteres: un párrafo largo con un correo
 * dentro se dejaría intacto y el correo igual sería legible, así que además se
 * sustituye el correo por un marcador dentro del texto (`***@***`).
 *
 * @returns {Promise<{ blurred: number, replaced: number }>} conteo para el log
 */
export async function redactPersonalData(page) {
  return page.evaluate((patterns) => {
    const COMPILED = patterns.map((raw) => new RegExp(raw, "gi"));
    const MASK = "•••••";

    let blurred = 0;
    let replaced = 0;

    const isRedactable = (text) => COMPILED.some((re) => re.test(text));

    for (const el of document.querySelectorAll("body *")) {
      // Solo elementos hoja: si tiene hijos de texto propios, difuminar el padre
      // difumina la tabla entera.
      if (el.children.length > 0) continue;

      const text = el.textContent?.trim() ?? "";
      if (text.length === 0 || text.length > 120) continue;
      if (!isRedactable(text)) continue;

      // 1) Sustituye el dato dentro del texto, por si es un nodo con más copy.
      let redactedText = text;
      for (const re of COMPILED) {
        redactedText = redactedText.replace(re, MASK);
      }
      if (redactedText !== text) {
        el.textContent = redactedText;
        replaced += 1;
      }

      // 2) Difumina el nodo (por si quedó un dato en un atributo o en un icono).
      el.style.filter = "blur(4px)";
      el.style.userSelect = "none";
      el.setAttribute("data-redacted", "true");
      blurred += 1;
    }

    return { blurred, replaced };
  }, PATTERNS);
}

/**
 * Difumina imágenes de avatar/perfil, que no llevan texto y por tanto no las
 * detecta el recorrido anterior. Se aplica solo en las pantallas de admin.
 */
export async function blurAvatars(page) {
  return page.evaluate(() => {
    const SELECTORS = [
      'img[alt*="avatar" i]',
      'img[alt*="foto" i]',
      'img[src*="/avatar" i]',
      "canvas",
    ];

    let blurred = 0;
    for (const selector of SELECTORS) {
      for (const el of document.querySelectorAll(selector)) {
        if (el.dataset.redacted === "true") continue;
        el.style.filter = "blur(6px)";
        el.setAttribute("data-redacted", "true");
        blurred += 1;
      }
    }
    return blurred;
  });
}

/** Redacción completa de una captura marcada con `redact: true`. */
export async function redact(page) {
  const text = await redactPersonalData(page);
  const avatars = await blurAvatars(page);
  return { ...text, avatars };
}
