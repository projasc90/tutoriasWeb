# Plan — Header con sesión + rejilla de sesiones

**Fecha:** 2026-12-03 · **Versión:** 0.22.0 · **ADR:** ADR-018

## Fase A — Foto de Google en backend

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| A1 | Propiedad `PhotoUrl` con doc XML | `api/AuraLearn.Domain/Entities/User.cs` | ✅ |
| A2 | Mapear `photo_url` `varchar(500)` nullable | `api/AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` | ✅ |
| A3 | Migración `AddUserPhotoUrl` (solo columna + rollback manual, descartando 24 `UpdateData` del scaffolder) | `api/AuraLearn.Infrastructure/Migrations/20261204021950_AddUserPhotoUrl.cs` | ✅ |
| A4 | `ExternalIdentity` gana `PhotoUrl` opcional | `api/AuraLearn.Application/Interfaces/IExternalIdentityVerifier.cs` | ✅ |
| A5 | Leer y sanear el claim `picture` (solo http/https, ≤500) | `api/AuraLearn.Infrastructure/Security/FirebaseIdTokenValidator.cs` | ✅ |
| A6 | Persistir/refrescar la foto en los tres caminos del login | `api/AuraLearn.Application/Services/AuthService.cs` | ✅ |
| A7 | `AuthResponse.PhotoUrl` + `ToResponse` | `api/AuraLearn.Application/Dto/AuthDto.cs` | ✅ |
| A8 | `GET /api/auth/me` lee de BD (email, nombre y foto reales) | `api/AuraLearn.Api/Controllers/AuthController.cs` | ✅ |

**Criterios de aceptación**
- Un token sin `picture` no borra una foto ya guardada ni escribe de más.
- Un `picture` con esquema no http/https o >500 caracteres se descarta sin invalidar el login.
- El alta con Google y la vinculación por email guardan la foto.

## Fase B — Retirar `ctaLabel`

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| B1 | Quitar `ctaLabel` del JSON canónico y regenerar el seed | `web/lib/landing/landing-defaults.json` → `web/scripts/export-landing-defaults.mjs` | ✅ |
| B2 | Quitar `CtaLabel` de `LandingNavDto` | `api/AuraLearn.Application/Dto/LandingContentDto.cs` | ✅ |
| B3 | Quitar su regla de validación | `api/AuraLearn.Application/Services/LandingContentValidator.cs` | ✅ |
| B4 | Quitar del tipo TS y del editor | `web/lib/types/landing.ts`, `web/components/admin/landing/chrome-editor.tsx` | ✅ |

**Criterios de aceptación**
- `LandingContentDefaults.generated.cs` no contiene `ctaLabel`.
- Una fila guardada con `ctaLabel` sigue deserializando (se ignora) y se guarda sin él.

## Fase C — Header con sesión

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| C1 | `photoUrl` en `AuthResponse`/`MeResponse` | `web/lib/api.ts` | ✅ |
| C2 | Hook del avatar (tutor > Google > iniciales) | `web/hooks/use-user-avatar.ts` (nuevo) | ✅ |
| C3 | `UserMenu`: avatar + nombre + rutas por rol + «Cerrar sesión» | `web/components/auth/user-menu.tsx` (nuevo) | ✅ |
| C4 | Login primario, sin CTA, `PanelMenu` eliminado | `web/components/landing/site-header.tsx` | ✅ |
| C5 | Renderizar `ProfilePhotoCard` (estaba importado sin usar) | `web/app/tutor/perfil/page.tsx` | ✅ |

**Criterios de aceptación**
- Sin sesión: un único botón primario «Iniciar sesión» (visible también en móvil).
- Con sesión: avatar + nombre, y el desplegable muestra nombre, correo, rol, rutas del portal y «Cerrar sesión» al final.
- El menú cierra con Escape, clic fuera y al navegar.

## Fase D — Rejilla de sesiones

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| D1 | Rejilla `1 / 2 / 3`, `h-full` + acciones al pie, `max-w-7xl` | `web/app/estudiante/reservas/page.tsx` | ✅ |
| D2 | Ídem en el panel del tutor | `web/app/tutor/sesiones/page.tsx` | ✅ |
| D3 | Ídem en la cola de pagos, con la tarjeta adaptada a columna | `web/app/admin/pagos/page.tsx` | ✅ |

**Criterios de aceptación**
- 1 columna en móvil, 2 desde `md`, 3 desde `xl`; tarjetas de la misma fila con la misma altura.
- Anchos alineados con `StudentSubnav`/`TutorPageHeader` (`max-w-7xl`).

## Fase E — Gates y cierre

- `dotnet build` (0 warnings) + `dotnet test` → **294/294**.
- `npm run lint` (0 errores, 8 warnings preexistentes) + `npx tsc --noEmit` limpio + `npm run build` (23 rutas).
- ADR-018, bump `0.22.0`, `.ai/` en el orden del protocolo.
