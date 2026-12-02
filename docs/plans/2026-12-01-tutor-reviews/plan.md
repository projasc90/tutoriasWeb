# Plan — Reseñas de tutores post-sesión

**Fecha:** 2026-12-01 · **Alcance:** `api/` (entidad, migración, servicio, endpoints) + `web/` (tipos, hooks, componentes, 5 vistas)

## Fases

### Fase 1 — Dominio y datos

1. `api/AuraLearn.Domain/Entities/Review.cs`: `Id`, `ReservationId`, `TutorId` (desnormalizado desde `Slot.TutorId`), `StudentId`, `Stars`, `Comment?`, `CreatedAt`, `UpdatedAt?`, navegaciones `Reservation`/`Tutor`/`Student`.
2. `AuraLearnDbContext`: `DbSet<Review> Reviews` + bloque `modelBuilder.Entity<Review>` inline (tabla `reviews`, snake_case, FKs `Restrict`, check `ck_reviews_stars_range`, `ux_reviews_reservation_id` único, `ix_reviews_tutor_created`, `ix_reviews_student_created`).
3. En el `HasData` de tutores: `Rating = 0m, Reviews = 0`.
4. Migración `AddReviews` con `Down()` + bloque `// ROLLBACK MANUAL` al final.

### Fase 2 — Aplicación y API

5. `AuraLearn.Application/Dto/ReviewDto.cs`: `ReviewDto`, `MyReviewDto`, `CreateReviewRequest`, `UpdateReviewRequest`, `ReviewErrors`, `ReviewResult<T>`.
6. `AuraLearn.Application/Interfaces/IReviewRepository.cs` + `AuraLearn.Infrastructure/Persistence/ReviewRepository.cs`.
7. `AuraLearn.Application/Services/ReviewService.cs`: `CanReview` estático, `CreateAsync`, `UpdateAsync`, `GetMineAsync`, `GetByTutorAsync`, `DisplayName`, `RecalculateTutorRatingAsync`.
8. `AuraLearn.Api/Controllers/ReviewsController.cs` (`POST`, `PUT /{id}`, `GET /mine`, `GET /tutor/{tutorId}`).
9. `TutorRepository.SearchAsync`: `OrderByDescending(t => t.Reviews > 0)` antes del rating.
10. `Program.cs`: `IReviewRepository`, `ReviewService`.

### Fase 3 — Tests backend

11. `api/tests/AuraLearn.Tests/ReviewServiceTests.cs` (incluye `ReviewEligibilityTests`).

### Fase 4 — Frontend datos

12. `web/lib/types/review.ts`, `web/lib/reviews.ts` (espejo de la regla de 1 h/24 h), funciones en `web/lib/api.ts`, hooks `use-tutor-reviews.ts` y `use-my-reviews.ts`.

### Fase 5 — Frontend UI

13. `web/components/tutor/tutor-rating.tsx` (`TutorRating`, `StarRow`).
14. `web/components/reviews/{star-rating-input,review-dialog}.tsx`.
15. `/estudiante/reservas`: botón «Calificar sesión» / «Editar reseña», resumen de la reseña y modal.
16. `/tutores/[id]`: listado real paginado con «Ver más» y estado vacío.
17. Aplicar `TutorRating` en `tutores/page.tsx`, `landing/mentors.tsx`, `tutor-profile-header.tsx`, `checkout/order-summary.tsx`.

### Fase 6 — Cierre

18. `docs/plans/2026-12-01-tutor-reviews/*`, `.ai/` en orden, bump SEMVER.

## Diseño de la regla temporal

```
                    Slot.EndAt            Slot.EndAt + 1h
                        │                       │
  Confirmed ────────────┼───────────────────────┼────► calificable
                        │                       │
  Completed (tutor lo marcó antes o después) ───┼────► calificable desde que se marca
```

`CanReview(status, slotEndAt, now)`:

```csharp
status == Completed
|| (status == Confirmed && slotEndAt.AddHours(1) <= now)
```

Estados `PendingPayment` / `Rejected` / `Expired` / `Cancelled` **nunca** son elegibles: no hubo sesión impartida.

## Recomputo del rating

`reviews.GetStatsAsync(tutorId)` → `(average, count)`; `tutor.Rating = count == 0 ? 0 : average`,
`tutor.Reviews = count`. Se ejecuta tras `CreateAsync` y tras `UpdateAsync`, de modo que editar
una estrella corrige el promedio. Si el tutor no existe, no hace nada (idempotente).

## Contrato HTTP

| Método | Ruta | Rol | Respuestas |
|--------|------|-----|------------|
| `POST` | `/api/reviews` | Estudiante | `201` reseña · `400 VALIDATION_FAILED` · `403` no es el dueño · `404` reserva inexistente · `409 REVIEW_ALREADY_EXISTS` · `422 REVIEW_NOT_ELIGIBLE` |
| `PUT` | `/api/reviews/{id}` | Estudiante | `200` reseña · `400` · `403` · `404` · `409 REVIEW_EDIT_WINDOW_EXPIRED` |
| `GET` | `/api/reviews/mine` | Estudiante | `200 MyReviewDto[]` |
| `GET` | `/api/reviews/tutor/{tutorId}` | público | `200 PagedResult<ReviewDto>` |

## Riesgos y mitigaciones

| Riesgo | Mitigación |
|--------|-----------|
| Inserción de reseña y recomputo del tutor son 2 `SaveChanges`. | Recomputo idempotente: la siguiente reseña corrige cualquier desfase. Documentado como deuda. |
| Regla de 1 h duplicada en el frontend. | Solo decide si se **muestra** el botón; la autoridad es el servidor (`422 REVIEW_NOT_ELIGIBLE`). |
| Seed a 0 deja el catálogo sin ratings. | Insignia «Nuevo» + orden que prioriza tutores con reseñas. |
| `tutors.rating` es `decimal(3,2)`. | Promedio redondeado con `MidpointRounding.AwayFromZero` a 2 decimales en el repositorio. |
| Ruptura de los tests de reservas. | No se toca `ReservationService` ni `ReservationDto`; los 3 tests que construyen ese servicio siguen intactos. |
