# Plan — CORS multi-origen para `tuthoras.study`

**Fecha:** 2026-12-03 · **Versión:** 0.22.1
**ADR:** 009 (API .NET en Vercel Container) — se extiende la sección de CORS.

## Síntoma / objetivo

El frontend pasa a servirse en `https://tuthoras.study` y
`https://www.tuthoras.study` además de `https://tutorias-web.vercel.app`, y las
llamadas al API desde los dos dominios nuevos son bloqueadas por el navegador.
El prefijo `www` **no** es un origen equivalente para CORS: `https://tuthoras.study`
y `https://www.tuthoras.study` son dos orígenes distintos.

## Diagnóstico

1. El bloque CORS de `Program.cs` ya leía `Cors:Origins` separado por `;`, pero el
   parseo era inline: sin normalizar (barra final, espacios, duplicados) y sin
   validar. Un origen con `/` final no coincide **nunca** con el header `Origin`.
2. **El preflight en Vercel no llega al contenedor** (ERR-BE-010 / GOTCHA-017):
   lo responde el edge con las cabeceras de `api/vercel.json`, que declaraba un
   único `Access-Control-Allow-Origin` (`https://tutorias-web.vercel.app`).
   Definir `Cors__Origins` con los tres orígenes **no** habría cambiado nada en
   producción.
3. `Access-Control-Allow-Origin` admite un solo valor por respuesta y Vercel no
   interpola variables de entorno en `headers`, así que no hay forma de declarar
   una lista: la solución es **una regla condicional por origen**.
4. `Access-Control-Allow-Credentials: true` no aporta nada aquí: el frontend
   guarda el JWT en `localStorage` y lo envía en `Authorization`; no hay cookies
   ni `credentials: "include"` en `web/lib/api.ts`. Se retira para no exigir
   ACAO exacto ni arriesgar la restricción de `*` si alguna vez se abre la API.

## Decisión

- **Runtime:** nueva `CorsSettings` (`Infrastructure/Configuration/`) que
  normaliza (trim, sin `/` final, dedupe `OrdinalIgnoreCase`, descarta vacíos) y
  **falla al arrancar** si una entrada no es un origen `http`/`https` sin ruta ni
  credenciales. En Development, sin variable: `http://localhost:3000`. Fuera de
  Development, sin variable: **ningún origen** (no se inventa un permiso).
- **Edge:** `api/vercel.json` con una entrada `headers` por origen
  (`has` → `origin` con `eq`), cada una con su ACAO exacto, la lista de métodos,
  `Access-Control-Allow-Headers` con `Authorization` y `Vary: Origin`.
- **Diagnóstico:** el arranque registra `[auralearn] CORS N origen(es): …` y, si
  queda vacío fuera de Development, un `AVISO` explícito (mismo patrón que
  `JWT issuer` y host/base de la BD).
- Sin `Access-Control-Allow-Credentials`.

## Archivos

| Archivo | Cambio |
|---|---|
| `api/AuraLearn.Infrastructure/Configuration/CorsSettings.cs` | **Nuevo** resolutor validado |
| `api/tests/AuraLearn.Tests/CorsSettingsTests.cs` | **Nuevo** 14 tests |
| `api/AuraLearn.Api/Program.cs` | Usa `CorsSettings` + logs de arranque y aviso |
| `api/vercel.json` | 3 reglas condicionales por `origin`; sale `Allow-Credentials` |
| `docs/plans/2026-10-30-vercel-container/deploy-guide.md` | Dominio nuevo = 3 sitios (variable, `vercel.json`, Firebase) |
| `.github/instructions/infra.instructions.md` | Regla de multi-origen |
| `.github/errors/backend.md`, `.ai/TASK_PATTERNS.md` | ERR-BE-010 / GOTCHA-017 con la variante multi-dominio |

## Pasos manuales (fuera del repo)

1. Proyecto Vercel `api` (Production **y** Preview):
   `Cors__Origins=https://tuthoras.study;https://www.tuthoras.study;https://tutorias-web.vercel.app`
   → **redeploy** (los `headers` de `vercel.json` se evalúan por despliegue).
2. Proyecto Vercel `web`: añadir ambos dominios al proyecto.
3. Firebase Console → *Authorized domains*: `tuthoras.study` y `www.tuthoras.study`
   (sin esto el login con Google falla con `auth/unauthorized-domain`).

## Riesgos

- `has` no se evalúa en `vercel dev` (sí desplegado) → validar con `curl` tras el
  redeploy.
- Posible ACAO duplicado (edge + middleware): ya ocurría antes y el navegador
  acepta valores repetidos idénticos; si apareciera, desactivar `UseCors()` en
  Production.
- Si el edge no aplicara las reglas condicionales, el fallback es redirigir
  apex→www para quedarse con un único origen (o `ACAO: *` sin credenciales, que
  exigiría ADR).
- ~1 KB de JSON repetido por origen: aceptable; el archivo se lee una vez por
  despliegue.
