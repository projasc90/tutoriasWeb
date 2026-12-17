---
plan: 2026-12-14-perfil-rating-ci
status: completed
version: 0.48.0
---

# Resumen — Perfil del estudiante, calificación real y arreglo del CI

## Entregado

1. **Icono `%` del cargo de servicio** a `text-[11px]` (el tamaño real de `text-label-sm`) en
   checkout y motor de reserva.
2. **Perfil del estudiante en `/estudiante/perfil`**: nombre editable y teléfono opcional
   (8 dígitos CR, normalizado con `TutorPhone`), con `GET/PATCH /api/auth/me` y migración
   `AddUserPhone`. El nombre nuevo llega al menú del header sin re-login.
3. **`web-ci` Type-check arreglado**: `npm run type-check` = `next typegen && tsc --noEmit`.
4. **Badge de calificación real en la portada**: `GET /api/landing/rating` (AVG + COUNT de
   `reviews`), visible solo si `hero.showcase.showRating` y hay reseñas; toggle en
   `/admin/landing`. Se eliminaron `ratingValue`/`ratingCaption` del CMS.

## Archivos tocados

- **Domain/Infra**: `User.Phone`, `AuraLearnDbContext` (`users.phone`), migración
  `20261214222933_AddUserPhone` (+ ROLLBACK MANUAL), `ReviewRepository.GetPlatformStatsAsync`.
- **Application**: `UserProfileService` + `UpdateMyProfileValidator` (nuevos), `AuthDto`
  (`MyProfileResponse`, `UpdateMyProfileRequest`, `UserProfileErrors`), `AuthService.ToResponse`,
  `LandingContentDto` (`PlatformRatingDto`, `ShowRating`, fuera `RatingValue/RatingCaption`),
  `LandingContentService.NormalizeHero`, `LandingContentValidator`, `IReviewRepository`.
- **Api**: `AuthController` (`GET/PATCH /api/auth/me`), `LandingController`
  (`GET /api/landing/rating`), `Program.cs` (DI de `UserProfileService` + validador).
- **Web**: `lib/api.ts` (`updateMyProfile`, `phone` en `AuthResponse`/`MeResponse`),
  `lib/types/user-profile.ts`, `hooks/use-auth.tsx`, `hooks/use-my-profile.ts`,
  `app/estudiante/perfil/page.tsx`, `components/estudiante/profile/student-profile-form.tsx`,
  subnav y `user-menu.tsx`, `lib/types/landing.ts`, `lib/landing/defaults.ts`,
  `lib/landing/server.ts` (`getPlatformRating`), `lib/types/review.ts`, `app/page.tsx`,
  `components/landing/hero.tsx`, `components/admin/landing/section-editors-top.tsx`,
  `lib/landing/landing-defaults.json` (+ seed C# regenerado).
- **CI**: `web/package.json` (script `type-check`), `.github/workflows/web-ci.yml`.
- **Tests**: `UserProfileServiceTests.cs` (nuevo), `LandingContentServiceTests`.

## Decisiones clave

- `users.phone` es el teléfono **de contacto del usuario**; `tutors.phone` sigue siendo el del
  cobro SINPE. No se exponen ni en catálogo ni en contratos públicos.
- `PATCH /api/auth/me` con `null` = no tocar, `""` = borrar; sin campos ⇒ 422.
- La calificación del hero es un dato derivado fuera del documento editable: el Admin solo
  controla la visibilidad. 0 reseñas ⇒ no se muestra nada.

## Deuda asumida

- Perfil en la **app Flutter** no incluido (decisión del usuario).
- La portada refleja el toggle en la ventana ISR de 60 s (no hay revalidación bajo demanda).
- El nombre del usuario no se sincroniza con `tutors.name` si la cuenta tiene perfil de tutor.
