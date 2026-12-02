---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle completo; las anteriores resumen en tabla compacta.

## Sprint actual — Reseñas de tutores post-sesión (0.19.0)

**Periodo:** 2026-12-01
**Versión:** backend .NET 10 + migración `AddReviews` · frontend 0.19.0 · ADR-015

### Hecho
- **Entidad `Review`** (`api/AuraLearn.Domain/Entities/Review.cs`) con `ReservationId`,
  `TutorId` desnormalizado, `StudentId`, `Stars`, `Comment?`, `CreatedAt`, `UpdatedAt?`.
  Invariantes en BD: `ux_reviews_reservation_id` (1 reseña por sesión) y
  `ck_reviews_stars_range` (1..5). FKs `Restrict` a reserva, tutor y estudiante.
- **Regla temporal** en `ReviewService.CanReview` (pura y estática):
  `Completed` **o** `Confirmed && Slot.EndAt + 1 h <= now`. Estados sin sesión impartida
  (`PendingPayment`/`Rejected`/`Expired`/`Cancelled`) nunca califican.
- **Recomputo del rating:** `reviews.GetStatsAsync` (promedio en SQL, redondeo a 2
  decimales) → `tutor.Rating`/`tutor.Reviews` tras cada alta y edición. El seed de los 12
  tutores quedó en `0/0`.
- **Privacidad:** `ReviewService.DisplayName` abrevia a «Mariana C.» en el servidor; el
  `FullName` nunca se serializa.
- **Contrato:** `POST /api/reviews`, `PUT /api/reviews/{id}`, `GET /api/reviews/mine`,
  `GET /api/reviews/tutor/{id}` (público paginado). Errores `REVIEW_NOT_ELIGIBLE`,
  `REVIEW_ALREADY_EXISTS`, `REVIEW_EDIT_WINDOW_EXPIRED`, `REVIEW_NOT_FOUND`,
  `VALIDATION_FAILED`.
- **Frontend:** `TutorRating`/`StarRow` (insignia «Nuevo» con 0 reseñas), `StarRatingInput`
  (radios nativos), `ReviewDialog`, hooks con paginación incremental; modal en
  `/estudiante/reservas` y listado real en `/tutores/[id]`.
- **Verificado:** `dotnet test` **253/253**, lint 0 errores, `tsc` limpio, build OK,
  smoke E2E real (rating 5.0 → 4.0 tras editar una reseña).

### En curso
- Nada abierto.

### Siguientes pasos
- **Deuda declarada:** (a) alta de reseña + recomputo en 2 `SaveChanges` sin transacción;
  (b) `web/lib/reviews.ts` duplica la regla de 1 h (solo UX); (c) `reservations` no tiene
  `CompletedAt`, la ventana usa `Slot.EndAt`; (d) sin moderación ni borrado; (e) testimonios
  del landing y pill del hero siguen hardcodeados.

## Anterior — Mono-moneda (₡ CRC) con SINPE Móvil único (0.18.0)

`web/lib/payments.ts` como fuente única (`PLATFORM_CURRENCY`, `ENABLED_PAYMENT_METHODS = ["sinpe"]`,
`crcToUsdReference()`); fuera el toggle `CRC/USD` y los textos en dólares de 9 componentes;
checkout con una sola tarjeta SINPE. API conserva `PriceUsd` (deuda explícita). Ver
`docs/plans/2026-12-01-mono-moneda-sinpe/`.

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
