# Summary — CORS multi-origen (`tuthoras.study` + `www`)

**Fecha de cierre:** 2026-12-03 · **Versión:** 0.22.1
**Plan:** `plan.md` en esta misma carpeta.

## Resultado

El API acepta llamadas de `https://tuthoras.study`, `https://www.tuthoras.study`
y `https://tutorias-web.vercel.app`, tanto en el preflight que resuelve el edge
de Vercel como en el middleware de ASP.NET cuando el contenedor se expone
directamente.

| Antes | Después |
|---|---|
| `api/vercel.json` con un único ACAO hardcodeado | Una regla `headers` por origen con `has` → `origin`, ACAO exacto y `Vary: Origin` |
| Parseo inline de `Cors:Origins` (sin normalizar ni validar) | `CorsSettings` normaliza (trim, sin `/`, dedupe) y falla al arrancar con un origen inválido |
| Un origen con `/` final o espacio no coincidía y se detectaba en el navegador | Se corrige al arrancar y el log lista los orígenes efectivos |
| Sin variable en Production: lista vacía, sin aviso | Lista vacía **explícita** + `AVISO` en el arranque |
| `Allow-Credentials: true` sin cookies en juego | Retirado: la sesión viaja en `Authorization` |

## Archivos

- **Nuevo** `api/AuraLearn.Infrastructure/Configuration/CorsSettings.cs`
- **Nuevo** `api/tests/AuraLearn.Tests/CorsSettingsTests.cs` (14 tests)
- `api/AuraLearn.Api/Program.cs` — resolutor + logs `[auralearn] CORS …`
- `api/vercel.json` — 3 reglas por origen
- `docs/plans/2026-10-30-vercel-container/deploy-guide.md` — «un dominio nuevo
  se sincroniza en tres sitios» con tabla y explicación del edge
- `.github/instructions/infra.instructions.md` — regla de multi-origen
- `.github/errors/backend.md` (ERR-BE-010) y `.ai/TASK_PATTERNS.md` (GOTCHA-017)

## Regla operativa nueva

> Un dominio nuevo se sincroniza en **tres** sitios: `Cors__Origins`, su propia
> entrada en `api/vercel.json` y *Authorized domains* de Firebase. Los tres
> exigen redeploy (los dos primeros) o configuración en consola (el tercero).

## Verificación

- `dotnet build` → 0 warnings, 0 errores.
- `dotnet test` → **308/308** (294 previos + 14 nuevos).
- `jq . api/vercel.json` → válido.
- **Pendiente manual:** redeploy de la API con `Cors__Origins` y curl por origen
  (ver `verification.md`).
