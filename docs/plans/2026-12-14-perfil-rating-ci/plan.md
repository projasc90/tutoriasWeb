---
plan: 2026-12-14-perfil-rating-ci
status: completed
---

# Plan de ejecución

1. **CI**: script `type-check` = `next typegen && tsc --noEmit` en `web/package.json`; el
   workflow `web-ci` llama `npm run type-check`.
2. **Icono `%`**: `text-[14px]` → `text-[11px]` en `web/components/checkout/order-summary.tsx`
   y `web/components/tutor/booking-engine.tsx`.
3. **Perfil del estudiante**:
   - `User.Phone` (nullable, `varchar(20)`) + migración `AddUserPhone`.
   - `UserProfileService` (Get/Update) con `UpdateMyProfileValidator`; teléfono opcional
     normalizado con `TutorPhone`; errores `PROFILE_FULL_NAME_INVALID`,
     `PROFILE_PHONE_INVALID`, `PROFILE_UPDATE_EMPTY`.
   - `GET /api/auth/me` (mismo contrato + `phone`) y `PATCH /api/auth/me` (semántica PATCH:
     `null` = no tocar, `""` = borrar teléfono). `AuthResponse.Phone` al final, opcional.
   - Web: `updateMyProfile` en `lib/api.ts`, `useAuth.updateProfile`/`refreshProfile`,
     `useMyProfile`, `/estudiante/perfil` + formulario, entradas en subnav y menú.
4. **Calificación real**:
   - `IReviewRepository.GetPlatformStatsAsync` (AVG 2 decimales + COUNT).
   - `GET /api/landing/rating` anónimo, `ResponseCache(60)`.
   - Se quitan `RatingValue`/`RatingCaption` de `LandingHeroShowcaseDto` y del JSON;
     se añade `ShowRating` (opcional, `WithBlanks` → `true`).
   - El hero pide `getPlatformRating()` (ISR 60 s), muestra `X.XX / 5.0` + `N evaluaciones`
     solo si el toggle está activo y `count > 0`.
   - Editor de `/admin/landing`: `ToggleField` «Calificación real»; fuera los dos `TextField`.
5. **Tests**: `UserProfileServiceTests` (14 casos) + caso `ShowRating` en
   `LandingContentServiceTests`.
