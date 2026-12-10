#!/usr/bin/env node
/**
 * Despliega `database.rules.json` en Realtime Database sin la Firebase CLI.
 *
 * ¿Por qué no `firebase deploy --only database`? Porque exige `firebase login`
 * (un refresh token de navegador) y este repo ya tiene la credencial que hace
 * falta: la misma service account que usa el API (`Firebase__ServiceAccountJson`).
 * Con ella se firma un JWT RS256, se canjea por un access token y se hace un
 * `PUT` a `/.settings/rules.json`, que es exactamente lo que hace la CLI por
 * dentro. Cero dependencias: solo `node:crypto`.
 *
 * Uso:
 *
 *   GOOGLE_APPLICATION_CREDENTIALS=~/Downloads/tuthoras-firebase-adminsdk-*.json \
 *     node firebase/deploy-rules.mjs [--dry-run]
 *
 * `--dry-run` canjea el token y **lee** las reglas activas, pero no las cambia:
 * sirve para comprobar credenciales y ver el diff antes de tocar producción.
 *
 * La URL de la base se puede sobreescribir con `FIREBASE_DATABASE_URL`.
 */

import { createSign } from "node:crypto";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";

const HERE = dirname(fileURLToPath(import.meta.url));
const RULES_FILE = join(HERE, "database.rules.json");
const DATABASE_URL = (
  process.env.FIREBASE_DATABASE_URL ?? "https://tuthoras-default-rtdb.firebaseio.com"
).replace(/\/$/, "");
const DRY_RUN = process.argv.includes("--dry-run");

/**
 * La REST de Realtime Database exige `firebase.database` **y** `userinfo.email`;
 * con solo el primero el canje devuelve un token que sirve para leer/escribir
 * datos pero no para tocar `.settings`. GOTCHA-075.
 */
const SCOPES = [
  "https://www.googleapis.com/auth/firebase.database",
  "https://www.googleapis.com/auth/firebase",
  "https://www.googleapis.com/auth/userinfo.email",
].join(" ");

function fail(message) {
  console.error(`✖ ${message}`);
  process.exit(1);
}

function base64url(input) {
  return Buffer.from(input)
    .toString("base64")
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
}

function loadServiceAccount() {
  const path =
    process.env.GOOGLE_APPLICATION_CREDENTIALS ?? process.env.FIREBASE_SERVICE_ACCOUNT;
  if (!path) {
    fail(
      "Falta GOOGLE_APPLICATION_CREDENTIALS. Ejemplo:\n" +
        "  GOOGLE_APPLICATION_CREDENTIALS=~/Downloads/tuthoras-firebase-adminsdk-xxxx.json \\\n" +
        "    node firebase/deploy-rules.mjs",
    );
  }

  let raw;
  try {
    raw = readFileSync(path.replace(/^~(?=\/)/, process.env.HOME), "utf8");
  } catch (error) {
    fail(`No se pudo leer ${path}: ${error.message}`);
  }

  let account;
  try {
    account = JSON.parse(raw);
  } catch {
    // Un JSON pegado como valor de entorno suele tener los \n escapados dos veces.
    fail(`${path} no es JSON válido. ¿Se copió desde una variable de entorno?`);
  }

  if (account.type !== "service_account") {
    fail(`${path} no es una service account (type = ${account.type ?? "?"}).`);
  }
  for (const field of ["client_email", "private_key"]) {
    if (!account[field]) fail(`${path} no contiene ${field}.`);
  }

  // El JSON descargado trae saltos reales; una copia desde Vercel trae "\n" literales.
  if (!account.private_key.includes("\n")) {
    account.private_key = account.private_key.replace(/\\n/g, "\n");
  }

  return account;
}

async function getAccessToken(account) {
  const now = Math.floor(Date.now() / 1000);
  const header = base64url(JSON.stringify({ alg: "RS256", typ: "JWT" }));
  const claims = base64url(
    JSON.stringify({
      iss: account.client_email,
      scope: SCOPES,
      aud: "https://oauth2.googleapis.com/token",
      iat: now,
      exp: now + 3600,
    }),
  );

  const signer = createSign("RSA-SHA256");
  signer.update(`${header}.${claims}`);
  const assertion = `${header}.${claims}.${base64url(signer.sign(account.private_key))}`;

  const response = await fetch("https://oauth2.googleapis.com/token", {
    method: "POST",
    headers: { "Content-Type": "application/x-www-form-urlencoded" },
    body: new URLSearchParams({
      grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer",
      assertion,
    }),
  });

  if (!response.ok) {
    const detail = await response.text();
    fail(`El canje del JWT falló (${response.status}): ${detail.slice(0, 400)}`);
  }

  const { access_token } = await response.json();
  if (!access_token) fail("La respuesta de OAuth no trajo access_token.");
  return access_token;
}

async function readActiveRules(token) {
  const response = await fetch(
    `${DATABASE_URL}/.settings/rules.json?access_token=${encodeURIComponent(token)}`,
  );
  if (!response.ok) {
    const detail = await response.text();
    fail(`No se pudieron leer las reglas activas (${response.status}): ${detail.slice(0, 400)}`);
  }
  return response.json();
}

async function writeRules(token, rules) {
  const response = await fetch(
    `${DATABASE_URL}/.settings/rules.json?access_token=${encodeURIComponent(token)}`,
    {
      method: "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(rules),
    },
  );
  if (!response.ok) {
    const detail = await response.text();
    fail(`El PUT de las reglas falló (${response.status}): ${detail.slice(0, 400)}`);
  }
  return response.json();
}

/** Rutas que cambian, para no tener que comparar a ojo dos JSON de 40 líneas. */
function describeChange(active, wanted) {
  const paths = (node, prefix = []) => {
    if (!node || typeof node !== "object" || Array.isArray(node)) return [prefix.join("/")];
    return Object.entries(node).flatMap(([key, value]) => paths(value, [...prefix, key]));
  };

  const before = new Set(paths(active.rules ?? {}));
  const after = new Set(paths(wanted.rules ?? {}));

  const added = [...after].filter((path) => !before.has(path));
  const removed = [...before].filter((path) => !after.has(path));

  if (added.length === 0 && removed.length === 0) {
    return "Las reglas activas ya coinciden en estructura.";
  }
  return [
    added.length > 0 ? `añade: ${added.join(", ")}` : null,
    removed.length > 0 ? `elimina: ${removed.join(", ")}` : null,
  ]
    .filter(Boolean)
    .join("\n  ");
}

const account = loadServiceAccount();
const rules = JSON.parse(readFileSync(RULES_FILE, "utf8"));

console.log(`Proyecto:  ${account.project_id}`);
console.log(`Base:      ${DATABASE_URL}`);
console.log(`Reglas:    ${RULES_FILE}`);
console.log(`Modo:      ${DRY_RUN ? "dry-run (solo lectura)" : "aplicar"}\n`);

const token = await getAccessToken(account);
const active = await readActiveRules(token);

if (DRY_RUN) {
  console.log("Reglas activas:");
  console.log(JSON.stringify(active, null, 2));
  console.log(`\n↔ ${describeChange(active, rules)}`);
  process.exit(0);
}

await writeRules(token, rules);

// Se relee para confirmar que producción quedó con lo que hay en el archivo:
// un 200 del PUT no garantiza que el cuerpo se haya interpretado como se espera.
const applied = await readActiveRules(token);
const matches = JSON.stringify(applied) === JSON.stringify(rules);

console.log(matches ? "✔ Reglas desplegadas y verificadas." : "⚠ Desplegadas, pero la relectura no coincide con el archivo.");
console.log(`  ${describeChange(active, rules)}`);
process.exit(matches ? 0 : 1);
