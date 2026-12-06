/**
 * Configuración de moneda y métodos de pago de la plataforma (ADR-014).
 *
 * TutHoras opera en una sola moneda —colones costarricenses— y con un solo
 * método de pago activo: SINPE Móvil. Cualquier superficie que necesite
 * mostrar moneda o métodos debe leer de aquí en lugar de asumir valores.
 *
 * Nota sobre `CRC_PER_USD`: el API todavía exige `priceUsd` (1..100) en la
 * postulación y en el perfil del tutor. Ese valor **no se muestra** en ninguna
 * parte de la UI; solo existe para satisfacer el contrato del backend.
 */

/** Moneda única de la plataforma (ISO 4217). */
export const PLATFORM_CURRENCY = "CRC" as const;

/** Símbolo de la moneda única. */
export const PLATFORM_CURRENCY_SYMBOL = "₡" as const;

/** Métodos de pago habilitados. Solo SINPE Móvil por el momento (ADR-014). */
export const ENABLED_PAYMENT_METHODS = ["sinpe"] as const;

export type PaymentMethod = (typeof ENABLED_PAYMENT_METHODS)[number];

/** Etiqueta visible de cada método habilitado. */
export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  sinpe: "SINPE Móvil",
};

/**
 * Valor por defecto de la tasa CRC/USD.
 *
 * ⚠️ Es solo fallback: la fuente de verdad es `crcPerUsd` de `/api/catalogs`
 * (ADR-023). Los formularios pasan la tasa del catálogo a `crcToUsdReference`;
 * esta constante existe para que una llamada sin catálogo no explote.
 */
export const CRC_PER_USD = 520;

/**
 * Deriva el `priceUsd` requerido por `SubmitTutorApplicationRequest` y
 * `UpdateTutorProfileRequest` (validado con `InclusiveBetween(1, 100)`).
 *
 * @param priceCrc Tarifa en colones.
 * @param crcPerUsd Tasa de referencia de `/api/catalogs` (ver `useCatalogs`).
 * @returns Entero en el rango 1..100 exigido por el API; `0` si la tarifa no
 *   es válida todavía (el formulario valida antes de enviar).
 */
export function crcToUsdReference(priceCrc: number, crcPerUsd: number = CRC_PER_USD): number {
  if (!Number.isFinite(priceCrc) || priceCrc <= 0) return 0;
  const rate = Number.isFinite(crcPerUsd) && crcPerUsd > 0 ? crcPerUsd : CRC_PER_USD;
  return Math.min(100, Math.max(1, Math.round(priceCrc / rate)));
}
