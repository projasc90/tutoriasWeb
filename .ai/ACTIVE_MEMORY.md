---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle completo; las anteriores resumen en tabla compacta.

## Sprint actual — Mono-moneda (₡ CRC) con SINPE Móvil como único método (0.18.0)

**Periodo:** 2026-12-01
**Versión:** backend .NET 10 (intacto) · frontend 0.18.0 · ADR-014

### Hecho
- **Una sola fuente de verdad:** `web/lib/payments.ts` con `PLATFORM_CURRENCY = "CRC"`,
  `ENABLED_PAYMENT_METHODS = ["sinpe"]`, `PAYMENT_METHOD_LABELS` y
  `crcToUsdReference()`. Sustituye las **4 copias** de `Math.round(priceCrc / 520)`.
- **Header sin toggle:** eliminado `CurrencyToggle` (era decorativo: `aria-pressed` fijo,
  sin estado ni conversión). `currency-toggle.tsx` → `site-header.tsx`; 13 imports
  migrados; fuera exports muertos (`IconBadge`, `MiniTrustBadge`, `StarGlyph`).
- **Checkout:** `PaymentMethodCard` sin tabs —desaparecen Tarjeta e IBAN, que solo
  decían «próximamente»— y una sola tarjeta SINPE con la marca «Único método».
- **UI sin dólares:** fuera props `priceUsd` y textos `~$X USD` en `tutores`, `mentors`,
  `application-card`, `subject-cards`, `booking-engine`, `order-summary` y las páginas
  que los pasaban. `booking-engine` ya no lista «Visa/Mastercard» ni «IBAN».
- **Copy:** `rigor`, `steps`, `footer`, `tutor-cta`, `/postular`, `save-action-bar` y
  `availability-chrome` solo prometen colones y SINPE Móvil.
- **Verificado:** `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit`
  limpio, `npm run build` OK (22 rutas).

### En curso
- Nada abierto.

### Siguientes pasos
- **Deuda explícita:** el API sigue exigiendo `PriceUsd` (`1..100`) y conserva la columna
  `tutors.price_usd`. Para retirarlo hay que tocar DTOs, servicios, entidad, tests y
  migración (fuera del alcance frontend-only de esta tarea).
- Habilitar tarjeta/IBAN en el futuro = añadir el valor a `ENABLED_PAYMENT_METHODS` y
  reintroducir el selector en `PaymentMethodCard`.


## Anterior — JWT sin audiencia: 401 en todo lo autenticado (0.14.2)

**Resumen:** `builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"` fallaba
porque una variable de entorno **definida y vacía** (`Jwt__Issuer=""`) gana sobre
`appsettings.json`, y `JwtSecurityToken` omite `iss`/`aud` cuando el valor está vacío
→ el API rechazaba sus propios tokens. Arreglo: `Infrastructure/Configuration/JwtSettings.cs`
resuelve con `IsNullOrWhiteSpace`, valida `Jwt:Key` al arrancar y comparte la instancia
entre emisión y validación. Tests **201/201**. ERR-BE-011 / GOTCHA-018.
**Pendiente manual:** borrar `Jwt__Issuer` vacía en Vercel, redeploy y re-login.

## Anterior — CORS del API en Vercel (0.14.1)

**Resumen:** el preflight lo responde el **edge** de Vercel con `api/vercel.json`, así
que `AllowAnyHeader()` de `Program.cs` no aplica en producción. Arreglo: `source`
`/api/(.*)` → `/(.*)` y `Authorization` en `Access-Control-Allow-Headers`. Si se añade
un dominio, actualizar **a la vez** `Cors__Origins` y `vercel.json`. ERR-BE-010 / GOTCHA-017.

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
| 2026-12-01 | Backend + UI | Login con Google como único proveedor (0.17.0, ADR-013): `POST /api/auth/google` valida `iss`/`aud`/RS256/`email_verified`, vincula por email o crea `Estudiante`, `password_hash` nullable + índice parcial. |
| 2026-12-01 | Frontend | Marca visible TutHoras (0.15.0, ADR-011): renombre solo visual en `web/`, sin tocar namespaces, `AUTH_STORAGE_KEY` ni `metadataBase` |
| 2026-12-01 | Backend | JWT sin audiencia (0.14.2): `JwtSettings` resuelve con `IsNullOrWhiteSpace` y valida `Jwt:Key` al arrancar. Tests 201/201 |
| 2026-12-01 | Infra | CORS del API en Vercel (0.14.1): el preflight lo responde el edge desde `vercel.json`, no `Program.cs` |
| 2026-10-30 | Infra | API en Vercel Container + Vercel Blob (0.13.0, ADR-009): `PORT=8080` obligatorio, `VercelBlobFileStorage` REST v13, subida directa desde el navegador (evita el límite de 4.5 MB). Tests 158/158 |
| 2026-10-16 | Full-stack | Panel estudiante + login en reserva + admin de estudiantes (0.12.0): reservas solo rol Estudiante, `?redirect=` con anti open-redirect, `/estudiante/{reservas,monedero}`, `/admin/estudiantes`. Tests 149/149 |
| 2026-10-12 | Backend + UI | Reglas de reserva del Admin (0.11.0): tabla `booking_rules` (fila única, 4 reglas nullable + auditoría), `GET` público + `PUT` `[Admin]`, `/admin/configuracion`; lógica gobernada desde BD con fallback `BookingRulesDefaults` |
| 2026-10-11 | Full-stack | Foto de perfil + X en franjas (0.10.0): `tutors.photo_path`, `TutorPhotoService`, `POST me/photo` + `GET {id}/photo` público. 121/121 |
| 2026-09-27 → 2026-10-01 | Full-stack | Cierre de reservas (0.6.0), slots/SINPE (0.5.0), panel admin (0.4.2), onboarding tutor (0.4.0), auth TDD (0.3.0), backend .NET (ADR-003) |
