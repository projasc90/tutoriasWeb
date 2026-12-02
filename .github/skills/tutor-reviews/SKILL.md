# Skill — Reseñas de tutores y rating derivado

## Cuándo usarla

Al tocar el flujo de calificación post-sesión (`reviews`), el rating que se muestra en el
directorio / landing / perfil / checkout, o cuando se planee moderación, borrado, respuestas
del tutor, histogramas de estrellas o testimonios reales en la landing.

## Invariantes de negocio (ADR-015)

1. **Una reseña por reserva.** Garantizado por `ux_reviews_reservation_id` en BD **y**
   validado en `ReviewService` (nunca solo en uno de los dos).
2. **Ventana de calificación:**
   `status == Completed` **o** (`Confirmed` && `Slot.EndAt + 1 h <= now`). Nunca califican
   `PendingPayment`, `Rejected`, `Expired` ni `Cancelled`.
3. **Solo el estudiante dueño** de la reserva crea y edita (`403` si no).
4. **Editable 24 h** desde `CreatedAt`; después inmutable (`409 REVIEW_EDIT_WINDOW_EXPIRED`).
5. **Comentario opcional**, 10-1000 caracteres si viene (se normaliza con `Trim`; vacío → `null`).
6. **El rating del tutor es derivado**, no un dato propio: `tutors.rating`/`tutors.reviews` se
   recalculan desde `reviews` tras cada alta y edición. Sin reseñas → `0/0` y la UI muestra
   «Nuevo».
7. **Privacidad:** el contrato público solo expone `StudentDisplayName` («Mariana C.»),
   calculado en el servidor. El `FullName` nunca se serializa.

## Dónde vive cada cosa

| Capa | Archivo |
|------|---------|
| Entidad | `api/AuraLearn.Domain/Entities/Review.cs` |
| Esquema | `AuraLearn.Infrastructure/Persistence/AuraLearnDbContext.cs` (bloque `Entity<Review>` + `DbSet`) |
| Migración | `api/AuraLearn.Infrastructure/Migrations/*_AddReviews.cs` (con `// ROLLBACK MANUAL`) |
| Puerto / repo | `Application/Interfaces/IReviewRepository.cs`, `Infrastructure/Persistence/ReviewRepository.cs` |
| Caso de uso | `Application/Services/ReviewService.cs` |
| Contrato | `Application/Dto/ReviewDto.cs` (`ReviewErrors`, `ReviewResult<T>`) |
| Endpoints | `Api/Controllers/ReviewsController.cs` |
| Frontend datos | `web/lib/types/review.ts`, `web/lib/reviews.ts`, `web/lib/api.ts`, `hooks/use-tutor-reviews.ts`, `hooks/use-my-reviews.ts` |
| Frontend UI | `components/tutor/tutor-rating.tsx`, `components/reviews/*` |

## Patrones recomendados

### La regla temporal va en un método estático y puro
```csharp
// Testeable sin BD, sin relojes inyectados, sin mocks de servicio
public static bool CanReview(ReservationStatus status, DateTime slotEndAt, DateTime now) =>
    status == ReservationStatus.Completed
    || (status == ReservationStatus.Confirmed
        && slotEndAt.AddHours(ReviewWindowHours) <= now);
```
El frontend replica **solo** la visibilidad (`web/lib/reviews.ts`); el servidor es la autoridad
y responde `422 REVIEW_NOT_ELIGIBLE`.

### El rating se deriva, nunca se escribe a mano
```csharp
var (average, count) = await reviews.GetStatsAsync(tutorId, ct);
tutor.Rating = count == 0 ? 0m : average;
tutor.Reviews = count;
await tutors.UpdateAsync(tutor, ct);
```
Promedio calculado en SQL (`AverageAsync`) y redondeado a 2 decimales
(`MidpointRounding.AwayFromZero`) porque la columna es `numeric(3,2)`.

### Nombre abreviado: una sola función
```csharp
public static string DisplayName(string? fullName) // "Mariana Chacón Mora" → "Mariana C."
```
No duplicar el recorte en el frontend: lo que llega ya está abreviado.

### Modal: seguir el patrón del repo, no introducir librerías
`div role="dialog" aria-modal="true"` + `<textarea>` nativo + validación en español. Copiar de
`components/admin/reject-dialog.tsx` / `components/reviews/review-dialog.tsx`.

## Anti-patrones

- ❌ Escribir `tutors.rating` desde un formulario admin o un seed «de marketing».
- ❌ Mostrar `0.00 / 5.0` a un tutor sin reseñas: la insignia «Nuevo» existe para eso.
- ❌ Exigir `Completed` como única condición (el tutor puede no completar y no hay worker).
- ❌ Devolver `Student.FullName` en el DTO público «porque el frontend lo necesita».
- ❌ Duplicar la regla de elegibilidad en tres capas: dominio puro + espejo UX + servidor.
- ❌ Añadir un componente de estrellas de una librería externa: existe `StarRow`/`StarRatingInput`.

## Reglas del repo

- Errores de negocio como constantes UPPER_SNAKE (`ReviewErrors`) en el body `{ error }`.
- Resultados tipados con flags (`ReviewResult<T>`), nunca excepciones para flujos esperados.
- Tests con `NSubstitute` y constructor armado a mano: al cambiar el constructor de
  `ReviewService`, actualizar `ReviewServiceTests`.
- Nueva migración → bloque `// ROLLBACK MANUAL` al final del archivo.

## Deuda conocida (no «arreglar» sin plan)

1. Alta de la reseña + recomputo del tutor son **dos `SaveChanges`** sin transacción. El
   recomputo es idempotente: la siguiente reseña corrige el desfase. Añadir `IUnitOfWork` solo
   si se vuelve medible.
2. `reservations` no tiene `CompletedAt`; la ventana usa `Slot.EndAt`.
3. Sin moderación, sin borrado y sin respuestas del tutor.
4. Testimonios de la landing y pill del hero siguen hardcodeados.

## Checklist final

- [ ] 1 reseña por reserva (índice único **y** validación en servicio)
- [ ] Ventana `Completed` **o** `EndAt + 1h`; estados sin sesión nunca califican
- [ ] Solo el dueño crea/edita; edición acotada a 24 h
- [ ] `tutors.rating`/`reviews` recalculados desde `reviews` tras alta y edición
- [ ] Autor publicado como «Nombre I.» (servidor), `FullName` fuera del contrato
- [ ] UI de 0 reseñas → insignia «Nuevo»
- [ ] `cd api && dotnet build && dotnet test` · `cd web && npm run lint && npx tsc --noEmit`
