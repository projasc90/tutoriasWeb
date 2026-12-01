# Plan — JWT sin audiencia: el API rechazaba sus propios tokens (401 en todo lo autenticado)

**Fecha:** 2026-12-01 · **ADR:** 010 (configuración por variables del proveedor)

## Síntoma reportado

Con el usuario `admin` logueado, el panel de administración fallaba en varias
secciones:

```
/api/admin/users?page=1&pageSize=20 → 401 (Unauthorized)

www-authenticate: Bearer error="invalid_token",
  error_description="The audience 'empty' is invalid"
```

La respuesta HTTP no traía cuerpo, así que el frontend mostraba el mensaje
genérico de sesión expirada y el token seguía siendo válido (8 h de `exp`).

## Diagnóstico

### 1. El token emitido por el API desplegado no lleva `iss` ni `aud`

```bash
curl -X POST https://<api>/api/auth/register ... → 201 con token
# payload decodificado:
{ "sub": "...", "email": "...", "role": "Estudiante", "name": "...", "exp": ... }
# faltan iss y aud
```

```bash
curl -i https://<api>/api/auth/me -H "Authorization: Bearer <ese mismo token>"
→ 401  Bearer error="invalid_token", error_description="The audience 'empty' is invalid"
```

El API **se rechaza a sí mismo**: emite tokens sin audiencia y luego exige una.

### 2. Causa raíz: `??` no cubre la cadena vacía

`Program.cs` leía el issuer así:

```csharp
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api";
```

`appsettings.json` define `Jwt:Issuer = "AuraLearn.Api"`, pero **una variable de
entorno definida y vacía gana sobre el JSON** y no es `null`, así que `??` no la
atrapa. Verificado:

```text
issuer is null: False | is empty: True | length: 0
con ?? default -> ''
```

Y con `issuer = ""` el emisor produce un token sin `iss`/`aud` (verificado con
`JwtSecurityToken.Payload.ContainsKey`):

```text
issuer=''            -> payload has iss=False aud=False
  validation: SecurityTokenInvalidAudienceException: IDX10208 ...
issuer='AuraLearn.Api' -> payload has iss=True  aud=True
  validation: OK
```

La variable `Jwt__Issuer=""` en el proyecto de Vercel basta para romper **todas**
las rutas autenticadas, aunque `Jwt__Key` sea correcta. El login y el registro
siguen devolviendo `200/201`, lo que hace el fallo especialmente confuso: la
sesión "funciona" hasta que se llama un endpoint protegido.

### 3. Emisión y validación leían la configuración por separado

El emisor recibía `(jwtKey, jwtIssuer)` por constructor y el validador armaba su
propio `TokenValidationParameters`. Nada garantizaba que ambos vieran lo mismo.

## Arreglo

1. **Nuevo `Infrastructure/Configuration/JwtSettings.cs`** — resuelve y valida la
   configuración una sola vez:
   - `Jwt:Key`: obligatoria, recortada; falla al arrancar si falta, está en
     blanco o mide menos de 16 bytes (mínimo real de HS256, antes se descubría
     con un 500 en el primer login).
   - `Jwt:Issuer`: `IsNullOrWhiteSpace` en lugar de `??` → cae al default; nunca
     se acepta en blanco.
   - `CreateValidationParameters()`: los parámetros del middleware, en el mismo
     sitio que el emisor.

2. **`JwtTokenService`** recibe `JwtSettings` en lugar de dos strings: el issuer
   del token y el exigido por el validador son literalmente el mismo valor.

3. **`Program.cs`** registra `jwtSettings` como singleton, lo inyecta en el
   servicio y lo usa para `AddJwtBearer`. Se registra en el log
   `[auralearn] JWT issuer <valor>` (el issuer no es secreto) y se avisa si la
   variable existe pero está vacía.

## Verificación

- **Tests:** `JwtSettingsTests` (12 nuevos) cubren resolución, issuer vacío/en
  blanco, clave ausente/corta y el invariante emisión↔validación (token recién
  emitido validado con los parámetros del API; token sin `aud` rechazado; token
  con otra clave rechazado). Suite completa **201/201**.
- **E2E local** con `Jwt__Issuer=""` a propósito: `/api/auth/me` → `200` y el
  payload incluye `"iss": "AuraLearn.Api"`, `"aud": "AuraLearn.Api"`.
- **E2E local del caso reportado:** rol Admin en BD + re-login →
  `GET /api/admin/users?page=1&pageSize=20` → **200** (antes 401).

## Acción operativa pendiente (manual, en Vercel)

El fix hace que un issuer vacío deje de romper la autenticación, pero la variable
sigue mal configurada:

1. En el proyecto `api` de Vercel → *Settings → Environment Variables*:
   - **Borrar** `Jwt__Issuer` si está vacía (el default `AuraLearn.Api` aplica),
     o darle un valor no vacío.
   - Verificar que `Jwt__Key` exista y tenga ≥32 caracteres
     (`openssl rand -base64 48`).
2. **Redeploy** del proyecto `api` (las variables se leen al arrancar).
3. Tras el redeploy, **volver a iniciar sesión**: los tokens emitidos antes del
   arreglo no tienen `aud` y seguirán siendo rechazados hasta renovarlos.
