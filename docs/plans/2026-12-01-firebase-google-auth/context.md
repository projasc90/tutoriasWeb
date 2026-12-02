# Contexto — Autenticación con Google (Firebase) como único proveedor

**Fecha:** 2026-12-01 · **Versión:** 0.17.0 · **ADR:** ADR-013

## Solicitud

> «Integrar Firebase para auth con Google, usar siempre solo Google.»

Con la configuración del proyecto web de Firebase (`tuthoras`) y la petición explícita
de que Google sea el **único** proveedor de identidad de la UI.

## Estado encontrado

| Capa | Situación previa |
|------|------------------|
| Backend | `AuthController` con `POST /api/auth/register` y `POST /api/auth/login`; `AuthService` con `IPasswordHasher<User>`; `User.PasswordHash` **requerido** (`IsRequired`, `NOT NULL`); JWT propio HS256 emitido por `JwtTokenService` |
| Frontend | `web/hooks/use-auth.tsx` con `login`/`register`; `/login` y `/registro` con formularios de email+contraseña; wizard `/postular` creaba la cuenta con `registerUser` antes de postular |
| Sesión | JWT del backend en `localStorage` (`lib/auth.ts`), validación de expiración client-side |
| Migraciones | Última `20261012071303_AddBookingRules`; tabla `users` con `password_hash NOT NULL` |

## Restricciones detectadas

1. **El navegador no puede ser fuente de verdad.** Un ID token de Firebase llega desde
   el cliente; si el backend no valida firma/emisor/audiencia, cualquiera podría forjar
   sesiones. La validación **tiene** que ser server-side.
2. **`User.PasswordHash` era NOT NULL y `required`.** Dar de alta cuentas solo-Google
   obliga a hacerlo nullable y a endurecer `LoginAsync`, que hoy llamaría a
   `VerifyHashedPassword` con `null`.
3. **Vincular por email es una superficie de ataque** si el email no está verificado:
   Firebase expone `email_verified`; solo un `true` explícito permite enlazar una
   cuenta existente (si no, alguien podría tomar la cuenta de otro).
4. **Drift de seed preexistente** (`HasData` con collection expressions vs. snapshot
   `new List<string>`): la migración nueva arrastra 12 `UpdateData` de `tutors`. Es
   ruido conocido, no un cambio de datos real.
5. **Build del frontend ejecuta componentes cliente en prerender**; inicializar Firebase
   a nivel de módulo rompería el build si faltan las variables. Se usa init perezoso.

## Decisiones confirmadas con el usuario

| Tema | Decisión |
|------|----------|
| Alcance | **Completo**: backend valida el ID token de Firebase y emite el JWT propio |
| Ala de usuarios nuevos | **Automática** (rol Estudiante) en el primer login con Google |
| Email/contraseña | **Se conserva** como opción secundaria para cuentas existentes |
| Proveedor de la UI | **Solo Google** en `/login`, `/registro` y el wizard `/postular` |

## Diseño

```
Navegador                         API .NET
─────────                         ────────
signInWithPopup(Google)
   └─ ID token (RS256, iss=securetoken.google.com/tuthoras)
        └── POST /api/auth/google { idToken }
                └─ FirebaseTokenVerifier
                     ├─ OIDC metadata + JWKS de Google (caché + refresh por kid)
                     ├─ FirebaseIdTokenValidator (iss, aud, exp, RS256, email_verified)
                     └─ AuthService.LoginWithGoogleAsync
                          ├─ por (provider, subject)  → usuario existente
                          ├─ por email               → vincula y conserva rol/contraseña
                          └─ ninguno                 → alta automática (Estudiante)
                └─ AuthResponse { ..., token }  ← JWT propio HS256 (sin cambios)
```

Claves de seguridad de la implementación:

- La audiencia esperada es el `ProjectId` (`tuthoras`): un token válido de **otro**
  proyecto Firebase se rechaza (test dedicado).
- `ValidAlgorithms = [RsaSha256]` evita confusión de algoritmos.
- `email_verified` debe ser `true` para vincular cuentas por email.
- Rotación de llaves: un `kid` desconocido se clasifica aparte y dispara un refresco
  único del JWKS antes de reintentar (no rechaza el login durante una rotación).
- `LoginAsync` con `PasswordHash` nulo responde 401 (no 500) y no revela qué cuentas
  son de Google.

## Fuera de alcance

- Verificación de `auth_time`/revocación de tokens por usuario.
- Migrar cuentas existentes a Google (se vinculan solas al primer login con el mismo email).
- Otros proveedores (Apple, Microsoft) — el diseño deja el punto de extensión en
  `IExternalIdentityVerifier` y la columna `external_provider`.
