# Plan — Autenticación con Google (Firebase) como único proveedor

**Fecha:** 2026-12-01 · **Versión:** 0.17.0 · **ADR:** ADR-013
**Contexto:** [context](./context.md)

## Tareas atómicas

| # | Tarea | Archivos | Estado |
|---|-------|----------|--------|
| 1 | `User.PasswordHash` nullable + `ExternalProvider`/`ExternalSubject` | `api/AuraLearn.Domain/Entities/User.cs` | ✅ |
| 2 | Configuración EF + índice único parcial de identidad externa | `api/AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` | ✅ |
| 3 | Puerto `IExternalIdentityVerifier` + `GoogleLoginRequest` | `api/AuraLearn.Application/Interfaces/IExternalIdentityVerifier.cs`, `Dto/AuthDto.cs` | ✅ |
| 4 | `AuthService.LoginWithGoogleAsync` (vincular/alta) + guard de hash nulo | `api/AuraLearn.Application/Services/AuthService.cs` | ✅ |
| 5 | Lookup por identidad externa | `IUserRepository`, `UserRepository` | ✅ |
| 6 | `FirebaseSettings` (ProjectId → iss/aud) | `api/AuraLearn.Infrastructure/Configuration/FirebaseSettings.cs` | ✅ |
| 7 | Validador de ID token (testeable) + verifier OIDC con refresh de JWKS | `api/AuraLearn.Infrastructure/Security/` | ✅ |
| 8 | `POST /api/auth/google` + DI + `Firebase:ProjectId` | `AuthController.cs`, `Program.cs`, `appsettings.json` | ✅ |
| 9 | Migración `AddExternalIdentityToUsers` con rollback manual | `api/AuraLearn.Infrastructure/Migrations/` | ✅ |
| 10 | Tests: Google login, settings, validación de token | `api/tests/AuraLearn.Tests/*` | ✅ |
| 11 | SDK de Firebase + init perezoso desde env | `web/lib/firebase.ts`, `.env.example` | ✅ |
| 12 | Cliente HTTP `googleLoginUser` + `loginWithGoogle` en el contexto | `web/lib/api.ts`, `web/hooks/use-auth.tsx` | ✅ |
| 13 | Botón reutilizable «Continuar con Google» | `web/components/auth/google-sign-in-button.tsx` | ✅ |
| 14 | `/login` Google-first + fallback contraseña; `/registro` Google-only | `web/app/login/page.tsx`, `web/app/registro/page.tsx` | ✅ |
| 15 | Wizard `/postular` con identificación por Google | `web/components/onboarding/{onboarding-wizard,step-account}.tsx` | ✅ |
| 16 | Gate: build+test backend, lint+tsc+build frontend | — | ✅ |
| 17 | Migración aplicada en local + smoke del endpoint | — | ✅ |
| 18 | Cierre: verification, summary, `.ai/`, ADR | — | ✅ |

## Archivos esperados (resultado final)

**Nuevos (backend):** `IExternalIdentityVerifier.cs`, `FirebaseSettings.cs`,
`Security/FirebaseTokenVerifier.cs`, `Security/FirebaseIdTokenValidator.cs`,
`Migrations/20261202002134_AddExternalIdentityToUsers*.cs`,
`Tests/FirebaseSettingsTests.cs`, `Tests/FirebaseIdTokenValidatorTests.cs`

**Nuevos (frontend):** `web/lib/firebase.ts`, `web/components/auth/google-sign-in-button.tsx`

**Modificados:** `User.cs`, `AuraLearnDbContext.cs`, `AuthDto.cs`, `AuthService.cs`,
`IUserRepository.cs`, `UserRepository.cs`, `AuthController.cs`, `Program.cs`,
`appsettings.json`, `AuraLearn.Infrastructure.csproj`, `AuthServiceTests.cs`,
`web/.env.example`, `web/.env.local` (ignorado), `web/package.json`,
`web/lib/api.ts`, `web/hooks/use-auth.tsx`, `web/app/login/page.tsx`,
`web/app/registro/page.tsx`, `web/components/onboarding/*`

## Criterios de aceptación

1. `/login` ofrece «Continuar con Google» como acción principal; un usuario nuevo queda
   autenticado y la cuenta se crea sola como `Estudiante`.
2. Una cuenta existente (email+contraseña) que entra con Google se **vincula** sin
   duplicarse y conserva su rol y su contraseña.
3. Un ID token inválido, expirado, de otro proyecto o con `email_verified=false` recibe
   401 (nunca crea ni vincula cuenta).
4. `POST /api/auth/login` sigue funcionando y responde 401 (no 500) para cuentas
   solo-Google.
5. Los roles (`Estudiante`/`Tutor`/`Admin`) y el JWT propio no cambian: los guards
   existentes siguen operando igual.
6. Gate verde: `dotnet build && dotnet test`, `npm run lint && npx tsc --noEmit`,
   `npm run build`.
7. Migración con `Down()` + sección `// ROLLBACK MANUAL`; aplicada en local.

## Riesgos y mitigación

| Riesgo | Mitigación |
|--------|-----------|
| Un token de otro proyecto Firebase entra | Audiencia = `ProjectId` + test dedicado |
| Vinculación por email toma cuentas ajenas | Exigir `email_verified = true` |
| Rotación de llaves rompe el login | Clasificar `kid` desconocido y refrescar JWKS una vez |
| Build falla sin variables de Firebase | Init perezoso; la config se lee al hacer clic |
| Cuentas solo-Google rompen el login clásico | `PasswordHash` nullable + guard de 401 |
