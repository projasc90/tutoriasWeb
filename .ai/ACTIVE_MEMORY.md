---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — AuraLearn

> Máximo 5 entradas. La más reciente arriba con detalle completo; las anteriores resumen en tabla compacta.

## Sprint actual — JWT sin audiencia: 401 en todo lo autenticado (0.14.2)

**Periodo:** 2026-12-01
**Versión:** backend .NET 10 (ADR-003) · frontend 0.14.2

### Hecho
- **Síntoma:** con el usuario `admin` logueado, `/api/admin/users` (y toda ruta
  con `[Authorize]`) devolvía `401 Bearer error="invalid_token",
  error_description="The audience 'empty' is invalid"`. El login respondía 200,
  así que parecía sesión expirada.
- **Causa raíz:** `builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"`. `??`
  **solo** cubre `null`; una variable de entorno **definida y vacía**
  (`Jwt__Issuer=""`) gana sobre `appsettings.json` y devuelve `""`. El emisor
  recibía `""` y `JwtSecurityToken` **omite** `iss`/`aud` cuando el valor es nulo
  o vacío → el API rechazaba sus propios tokens. Verificado con curl contra el
  deploy (payload sin `iss`/`aud` y el mismo token rechazado en `/api/auth/me`)
  y en aislado (`issuer='' -> has iss=False aud=False`).
- **Arreglo:** `Infrastructure/Configuration/JwtSettings.cs` resuelve una sola
  vez con `IsNullOrWhiteSpace` (issuer vacío → default), valida `Jwt:Key` (≥16 B,
  recomendado 32) al arrancar y expone `CreateValidationParameters()`. El emisor
  (`JwtTokenService`) y el validador (`AddJwtBearer`) usan **la misma** instancia.
  El arranque loguea `[auralearn] JWT issuer <valor>` y avisa si la var está vacía.
- **Verificado:** tests `JwtSettingsTests` (12) → **201/201**; E2E local con
  `Jwt__Issuer=""`: `/api/auth/me` 200 y `/api/admin/users` **200** con rol Admin.

### En curso
- Nada abierto en código. **Pendiente manual del usuario en Vercel:** borrar (o
  dar valor a) `Jwt__Issuer`, verificar `Jwt__Key` ≥32 chars, **redeploy** y
  **volver a iniciar sesión** (los tokens previos siguen sin `aud`).

### Siguientes pasos
1. Al cambiar variables de entorno del contenedor, recordar que se leen **al
   arrancar**: sin redeploy el fix no aplica.
2. Usar `string.IsNullOrWhiteSpace` en cualquier resolutor de configuración
   nuevo (patrón `JwtSettings`/`DatabaseConnectionString`/`VercelBlobConfiguration`).

## Anterior inmediato — CORS del API en Vercel (0.14.1)

**Resumen:** el preflight lo responde el **edge** de Vercel con las cabeceras de
`api/vercel.json`, así que el `AllowAnyHeader()` de `Program.cs` no aplica en
producción. Arreglo: `source` `/api/(.*)` → `/(.*)` y `Authorization` en
`Access-Control-Allow-Headers`, con `Max-Age: 86400`; `ACAO` con origen exacto.
Si se añade un dominio (preview/propio) hay que actualizar **a la vez**
`Cors__Origins` y `vercel.json`, y redeployar. ERR-BE-010 / GOTCHA-017.

## Anterior — Cambio de rol desde el panel Admin (0.14.0)

**Resumen:** `PATCH /api/admin/users/{id}/role` gestiona permisos sin `psql`.
Invariante: no quitar Admin al **último** administrador (`USER_ROLE_LAST_ADMIN_REQUIRED`,
422). El rol va en el JWT (8 h) → re-login tras un cambio. Sin migración. Tests
189/189. Bootstrap del primer Admin: registro → `UPDATE users SET role = 3` → re-login.

## Anterior — Configuración por variables del proveedor (0.13.1)

**Resumen:** `DatabaseConnectionString` (`ConnectionStrings__Default` → `DATABASE_URL`
→ `POSTGRES_URL` → `PG*`, normaliza URIs de Neon) y `VercelBlobConfiguration`
(`BLOB_READ_WRITE_TOKEN` + `BLOB_STORE_ID`, falla al arrancar si discrepan). Arreglos
del primer deploy: 42P01 por `dotnet run` cargando `appsettings.Development.json`
(ERR-BE-007), GSS desactivado (ERR-BE-008), `next build --webpack` (ERR-FE-005).

---

## Entradas anteriores (resumen)

| Fecha | Ámbito | Resumen |
|-------|--------|---------|
| 2026-10-30 | Infra | API en Vercel Container + Vercel Blob (0.13.0, ADR-009): `PORT=8080` obligatorio, `VercelBlobFileStorage` REST v13, subida directa desde el navegador (evita el límite de 4.5 MB). Tests 158/158 |
| 2026-10-16 | Full-stack | Panel estudiante + login en reserva + admin de estudiantes (0.12.0): reservas solo rol Estudiante, `?redirect=` con anti open-redirect, `/estudiante/{reservas,monedero}`, `/admin/estudiantes`. Tests 149/149 |
| 2026-10-12 | Backend + UI | Reglas de reserva del Admin (0.11.0): tabla `booking_rules` (fila única, 4 reglas nullable + auditoría), `GET` público + `PUT` `[Admin]`, `/admin/configuracion`; lógica gobernada desde BD con fallback `BookingRulesDefaults` |
| 2026-10-11 | Full-stack | Foto de perfil + X en franjas (0.10.0): `tutors.photo_path`, `TutorPhotoService`, `POST me/photo` + `GET {id}/photo` público. 121/121 |
| 2026-09-27 → 2026-10-01 | Full-stack | Cierre de reservas (0.6.0), slots/SINPE (0.5.0), panel admin (0.4.2), onboarding tutor (0.4.0), auth TDD (0.3.0), backend .NET (ADR-003) |
