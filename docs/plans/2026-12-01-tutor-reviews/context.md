# Contexto — Reseñas de tutores post-sesión

**Fecha:** 2026-12-01 · **Versión de partida:** 0.18.0 · **Riesgo:** medio-alto (nueva entidad + contrato público + regla temporal)

## Solicitud

> «Se debe tener la posibilidad de calificar por estrellas y agregar comentarios de los tutores
> después de completar las sesiones o una hora después de la sesión; esos comentarios y
> estrellas son los mismos que se mostrarán en otras secciones de la página donde se muestran
> actualmente».

## Estado encontrado (investigado antes de escribir código)

| Área | Hallazgo |
|------|----------|
| Backend | **No existía nada de reseñas**: sin entidad, DTO, servicio, repositorio ni endpoint. |
| `tutors.rating` / `tutors.reviews` | `decimal(3,2)` e `int` denormalizados, alimentados **solo** por `HasData` (12 tutores seed, p. ej. 4.98 / 184). Ya documentado como gap P2 en `docs/plans/2026-10-11-tutor-portal-phase2/gaps-analysis.md`. |
| «Sesión» | No existe entidad `Session`: es `Reservation` + `Slot` (la fecha/hora vive en `Slot`). |
| `Reservation` | Sin FK a `Tutor` (se deriva de `Slot.TutorId`) y **sin** `CompletedAt`. |
| `CompleteAsync` | Manual del tutor (`PATCH /api/reservations/{id}/complete`); exige `Status == Confirmed` y `Slot.EndAt <= UtcNow`. **No hay hosted service ni auto-completado.** |
| Frontend | Las estrellas salían de `Tutor.rating` + `Tutor.reviews` (**contador**, no array). El bloque de reseñas de `/tutores/[id]` era **una sola reseña literal** en JSX («Mariana Chacón M.»). |
| Landing | `components/landing/testimonials.tsx` y el pill del hero («4.98 / 5.0 · 1,200+») siguen hardcodeados. |
| Primitivas UI | No hay `dialog.tsx`, `textarea.tsx` ni componente de rating; el patrón del repo es `div role="dialog"` (ver `components/admin/reject-dialog.tsx`). |
| Tests frontend | No hay infraestructura (`web/__tests__` inexistente, sin script de test). |

## Decisiones acordadas con el usuario

| # | Decisión |
|---|----------|
| 1 | **Ventana de calificación:** `Status == Completed` **o** `Slot.EndAt + 1 h`, lo que ocurra primero (el tutor puede no completar la sesión, y hoy nada la auto-completa). Sin caducidad posterior. |
| 2 | **Rating:** recalcular **solo** desde reseñas reales. El seed de los 12 tutores pasa a `rating = 0, reviews = 0`. |
| 3 | **Autor:** nombre abreviado «Mariana C.» calculado en el servidor; el nombre completo nunca sale en el contrato público. |
| 4 | **Testimonios del landing y hero:** fuera de alcance. |
| 5 | **Edición y moderación:** 1 reseña por reserva, editable 24 h, sin moderación. |
| 6 | **UI:** modal en la card de `/estudiante/reservas` (sin rutas nuevas). |
| 7 | **Tutor sin reseñas:** insignia «Nuevo»; el orden del catálogo pone primero a los que tienen reseñas; el filtro `4.5+` los excluye naturalmente. |
| 8 | **Panel del tutor:** fuera de alcance (solo ve el promedio). |

## Skills e instrucciones aplicadas

- `.github/instructions/backend.instructions.md` — capas, TDD, migración con `// ROLLBACK MANUAL`.
- `.github/instructions/frontend.instructions.md` — tokens MD3, `MaterialIcon`, modales accesibles, estados de carga.
- `.ai/AI_CONTEXT.md`, `.ai/PROJECT_MAP.md`, `.ai/CONVENTIONS.md` (patrón `XxxResult<T>` y constantes de error).
