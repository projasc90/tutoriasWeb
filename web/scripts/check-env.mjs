#!/usr/bin/env node
/**
 * Verificación de variables de entorno antes del build (`npm run prebuild`).
 *
 * Replica las reglas de `web/lib/env.ts` para fallar en CI/Vercel en lugar de
 * desplegar un bundle que apunta a localhost. Se ejecuta con `npm run build`
 * (via `prebuild`) y también en `web-ci.yml`.
 *
 * Uso:
 *   npm run env:check                 # valida el entorno actual
 *   npm run env:check -- --allow-local # CI: permite localhost (sin API real)
 */

const allowLocal = process.argv.includes("--allow-local");

const REQUIRED = ["NEXT_PUBLIC_API_URL"];
const OPTIONAL = [
  {
    name: "NEXT_PUBLIC_SITE_URL",
    consequence: "se usará el dominio por defecto",
  },
  {
    // Add-on de Google Meet. Opcional a propósito: sin él el sitio entero
    // compila y funciona; solo `/meet/*` muestra un aviso. Si fuera REQUIRED,
    // el gate de `web-ci.yml` fallaría en cada PR.
    name: "NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER",
    consequence: "el add-on de Meet no arrancará hasta definirla",
  },
];

const errors = [];

for (const name of REQUIRED) {
  const value = process.env[name];

  if (!value || value.trim().length === 0) {
    if (allowLocal) {
      console.warn(`[env:check] ${name} ausente (permitido con --allow-local).`);
      continue;
    }
    errors.push(`Falta ${name}.`);
    continue;
  }

  if (!allowLocal && /localhost|127\.0\.0\.1/.test(value)) {
    errors.push(
      `${name}="${value}" apunta a localhost. En producción debe ser la URL pública del API.`,
    );
  }
}

for (const { name, consequence } of OPTIONAL) {
  if (!process.env[name]) {
    console.warn(`[env:check] ${name} no definida; ${consequence}.`);
  }
}

if (errors.length > 0) {
  for (const message of errors) console.error(`[env:check] ${message}`);
  console.error(
    "[env:check] Corrige las variables (web/.env.example) o ejecuta con --allow-local solo en CI.",
  );
  process.exit(1);
}

console.log("[env:check] Variables de entorno OK.");
