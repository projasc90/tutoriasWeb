# Resumen — Reseñas de tutores post-sesión

**Fecha:** 2026-12-01 · **Versión:** 0.18.0 → **0.19.0** · **ADR:** ADR-015

## Qué se pidió

> «Se debe tener la posibilidad de calificar por estrellas y agregar comentarios de los tutores
> después de completar las sesiones o una hora después de la sesión; esos comentarios y estrellas
> son los mismos que se mostrarán en otras secciones de la página donde se muestran actualmente».

## Qué cambió

### Backend (`api/`)

| Archivo | Cambio |
|---------|--------|
| `AuraLearn.Domain/Entities/Review.cs` | **Nuevo.** `ReservationId`, `TutorId`, `StudentId`, `Stars`, `Comment?`, `CreatedAt`, `UpdatedAt?` + navegaciones |
| `AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` | `DbSet<Review> Reviews` + configuración inline (`reviews`, check 1..5, `ux_reviews_reservation_id`, 2 índices, 3 FKs `Restrict`); seed de los 12 tutores a `rating = 0, reviews = 0` |
| `AuraLearn.Infrastructure/Migrations/20261202032129_AddReviews.cs` | **Nueva.** `Up`/`Down` + bloque `// ROLLBACK MANUAL` |
| `AuraLearn.Application/Dto/ReviewDto.cs` | **Nuevo.** `ReviewDto`, `MyReviewDto`, requests, `ReviewErrors`, `ReviewResult<T>` |
| `AuraLearn.Application/Interfaces/IReviewRepository.cs` | **Nuevo** puerto |
| `AuraLearn.Infrastructure/Persistence/ReviewRepository.cs` | **Nueva** implementación EF (incluye `GetStatsAsync` con promedio en SQL) |
| `AuraLearn.Application/Services/ReviewService.cs` | **Nuevo.** `CanReview`, creación/edición, ventana de 24 h, `DisplayName`, recomputo idempotente del rating |
| `AuraLearn.Api/Controllers/ReviewsController.cs` | **Nuevo.** `POST`, `PUT /{id}`, `GET /mine`, `GET /tutor/{tutorId}` |
| `AuraLearn.Api/Program.cs` | Registro de `IReviewRepository` y `ReviewService` |
| `AuraLearn.Infrastructure/Persistence/TutorRepository.cs` | Orden: tutores con reseñas primero |
| `api/tests/AuraLearn.Tests/ReviewServiceTests.cs` | **Nuevo.** `ReviewEligibilityTests` + `ReviewServiceTests` |

### Frontend (`web/`)

| Archivo | Cambio |
|---------|--------|
| `lib/types/review.ts` | **Nuevo.** `Review`, `MyReview`, payloads |
| `lib/reviews.ts` | **Nuevo.** `canReview`, `canEditReview`, constantes de ventana (espejo del servidor, solo UX) |
| `lib/api.ts` | `fetchTutorReviews`, `fetchMyReviews`, `createReview`, `updateReview` con `ApiResult<T>` |
| `hooks/use-tutor-reviews.ts` | **Nuevo.** Paginación incremental (`loadMore`) |
| `hooks/use-my-reviews.ts` | **Nuevo.** Mapa `reservationId → reseña` |
| `components/tutor/tutor-rating.tsx` | **Nuevo.** `TutorRating` (insignia «Nuevo» con 0 reseñas) y `StarRow` |
| `components/reviews/star-rating-input.tsx` | **Nuevo.** Radios nativos 1-5, accesibles |
| `components/reviews/review-dialog.tsx` | **Nuevo.** Modal con estrellas + comentario opcional y validación en español |
| `app/estudiante/reservas/page.tsx` | Botón «Calificar sesión» / «Editar reseña», resumen de la reseña en la card, modal conectado |
| `app/tutores/[id]/page.tsx` | Reemplazado el bloque hardcodeado por el listado real paginado + estado vacío |
| `app/tutores/page.tsx`, `components/landing/mentors.tsx`, `components/tutor/tutor-profile-header.tsx`, `components/checkout/order-summary.tsx` | Usan `TutorRating` |

### Documentación

`docs/plans/2026-12-01-tutor-reviews/{context,plan,verification,summary}.md`, `.ai/ADR_LOG.md`
(ADR-015), `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`, `.ai/version-changes.md`.

## Qué **no** cambió (deliberado)

- `ReservationService`, `ReservationDto` y sus 3 suites de tests (evita romper los constructores
  armados a mano). La reserva **no** se auto-completa al reseñar: la liquidación sigue siendo
  del tutor.
- Testimonios del landing (`components/landing/testimonials.tsx`) y el pill del hero.
- Panel del tutor: ve el promedio recalculado pero no un listado de reseñas.
- No se añadieron librerías: las estrellas usan `MaterialIcon` y el modal sigue el patrón
  `div role="dialog"` de `components/admin/reject-dialog.tsx`.

## Reglas de negocio resultantes

1. **Elegibilidad:** `Status == Completed` **o** `Slot.EndAt + 1 h <= now`. Estados sin sesión
   impartida nunca califican.
2. **Unicidad:** 1 reseña por reserva (índice único + validación en servicio).
3. **Edición:** 24 h desde la creación; después es inmutable (409 `REVIEW_EDIT_WINDOW_EXPIRED`).
4. **Comentario:** opcional; si se envía, 10-1000 caracteres (se recorta con `Trim`).
5. **Privacidad:** el contrato público expone `StudentDisplayName` («Mariana C.»), calculado en
   el servidor; el nombre completo nunca se serializa.
6. **Rating:** `tutors.rating` y `tutors.reviews` se derivan **solo** de reseñas reales; sin
   reseñas valen `0 / 0` y la UI muestra «Nuevo».

## Deuda técnica declarada

1. **Dos `SaveChanges`** (reseña + recomputo del tutor) sin transacción explícita. Si el segundo
   falla, el promedio queda obsoleto hasta la siguiente reseña. Mitigación documentada; añadir
   `IUnitOfWork` si se vuelve un problema medible.
2. **Regla de 1 h duplicada** en `web/lib/reviews.ts`. Solo decide si se muestra el botón; el
   servidor responde `422 REVIEW_NOT_ELIGIBLE` si el cliente se equivoca.
3. **Sin `CompletedAt`** en `reservations`: la ventana se calcula con `Slot.EndAt`. Añadirlo
   permitiría distinguir «completada por el tutor» de «terminada por reloj» en auditoría.
4. **Sin moderación ni borrado**: cualquier reseña válida se publica al instante.

## Evidencia

`dotnet build` 0 warnings · `dotnet test` **253/253** · `npm run lint` 0 errores ·
`tsc --noEmit` limpio · `npm run build` OK · smoke E2E real con recomputo verificado
(5.0 → 4.0 tras editar). Detalle en [verification.md](./verification.md).
