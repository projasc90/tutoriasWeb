# Summary — JWT sin audiencia (401 en todo lo autenticado)

**Fecha de cierre:** 2026-12-01 · **Versión:** backend .NET 10 · frontend 0.14.2
**Plan:** `plan.md` en esta misma carpeta.

## Resultado

El API emite y valida con la misma configuración resuelta en un único punto, y
un `Jwt__Issuer` vacío ya no puede producir tokens sin `aud`.

| Antes | Después |
|---|---|
| `Jwt__Issuer=""` → token sin `iss`/`aud` → 401 en toda ruta autenticada | Valor en blanco normalizado a `AuraLearn.Api`; token con `iss`/`aud` |
| Emisor y validador leían la config por separado | Ambos usan el mismo `JwtSettings` |
| `Jwt:Key` corta → 500 en el primer login | Falla al arrancar con mensaje accionable |
| Fallo silencioso (solo visible en el 401) | Log de arranque con el issuer efectivo + aviso si la variable está vacía |

## Archivos

- **Nuevo** `api/AuraLearn.Infrastructure/Configuration/JwtSettings.cs` — resolución
  validada + `CreateValidationParameters()`.
- **Nuevo** `api/tests/AuraLearn.Tests/JwtSettingsTests.cs` — 12 tests.
- `api/AuraLearn.Infrastructure/Persistence/JwtTokenService.cs` — recibe
  `JwtSettings` (antes `secretKey`, `issuer`).
- `api/AuraLearn.Api/Program.cs` — resuelve una vez, registra el singleton, log de
  arranque y aviso de variable vacía.

## Causa raíz (para el catálogo)

`builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"` — `??` solo cubre `null`.
Una variable de entorno definida y **vacía** gana sobre `appsettings.json`, así
que el emisor recibía `""` y `JwtSecurityToken` omitía `iss`/`aud` cuando el
valor es nulo o vacío. ERR-BE-011 / GOTCHA-018.

## Verificación

- `dotnet build` → 0 warnings, 0 errores.
- `dotnet test` → **201/201** (189 previos + 12 nuevos).
- E2E local con `Jwt__Issuer=""`: `/api/auth/me` → 200; payload con
  `iss`/`aud` = `AuraLearn.Api`.
- E2E local del caso reportado: Admin + re-login →
  `GET /api/admin/users?page=1&pageSize=20` → **200**.

## Pendiente del usuario (Vercel)

1. Borrar (o dar valor a) `Jwt__Issuer` en el proyecto `api`.
2. Verificar `Jwt__Key` ≥ 32 caracteres.
3. Redeploy y **re-login**: los tokens anteriores al arreglo no tienen `aud`.
