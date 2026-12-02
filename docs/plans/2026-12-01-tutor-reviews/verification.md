# Verificación — Reseñas de tutores post-sesión

**Fecha:** 2026-12-01

## 1. Testing gate backend

```bash
cd api && dotnet build && dotnet test
```

- `dotnet build`: **0 advertencias, 0 errores**.
- `dotnet test`: **253 / 253 correctas** (149 previas + 104 escenarios nuevos de reseñas entre `ReviewEligibilityTests` y `ReviewServiceTests`).

Cobertura de los tests nuevos:

| Escenario | Test |
|-----------|------|
| `Completed` elegible aunque la sesión no terminó | `Completed_es_elegible_aunque_la_sesion_no_haya_terminado` |
| `Confirmed` sin la hora de gracia → no elegible | `Confirmed_sin_la_hora_de_gracia_tras_EndAt_no_es_elegible` |
| `Confirmed` exactamente a +1 h → elegible | `Confirmed_exactamente_una_hora_tras_EndAt_es_elegible` |
| `Confirmed` con días de retraso → elegible | `Confirmed_mas_de_una_hora_tras_EndAt_es_elegible` |
| 4 estados sin sesión impartida → nunca elegibles | `Estados_sin_sesion_impartida_nunca_son_elegibles` (Theory ×4) |
| Creación + recomputo del tutor | `Create_reserva_Completed_guarda_resena_y_recalcula_rating` |
| No elegible | `Create_reserva_no_elegible_devuelve_Invalid` |
| Fallback de 1 h | `Create_reserva_Confirmed_con_una_hora_cumplida_es_elegible` |
| Duplicado | `Create_segunda_resena_de_la_misma_reserva_devuelve_Conflict` |
| Reserva ajena / inexistente | `Create_reserva_de_otro_estudiante_devuelve_Forbidden`, `Create_reserva_inexistente_devuelve_NotFound` |
| Estrellas fuera de 1..5 | `Create_con_estrellas_fuera_de_rango_devuelve_Invalid` |
| Comentario corto / en blanco | `Create_con_comentario_demasiado_corto_devuelve_Invalid`, `Create_con_comentario_en_blanco_lo_normaliza_a_null` |
| Edición dentro / fuera de 24 h / ajena | `Update_dentro_de_la_ventana_de_24h_actualiza_y_recalcula`, `Update_pasadas_24h_devuelve_Conflict`, `Update_de_otro_estudiante_devuelve_Forbidden` |
| Nombre abreviado | `GetByTutor_devuelve_nombre_abreviado_del_autor`, `DisplayName_abrevia_el_nombre_completo` (×5) |
| Listado propio | `GetMine_devuelve_solo_resenas_del_estudiante` |

## 2. Migración

```bash
cd api && dotnet ef migrations add AddReviews --project AuraLearn.Infrastructure \
  --startup-project AuraLearn.Api --output-dir Migrations
cd api && dotnet ef database update --project AuraLearn.Infrastructure --startup-project AuraLearn.Api
```

Salida real: `Done.` · `20261202032129_AddReviews` aplicada en `auralearn_dev`.
Objetos creados: tabla `reviews`, `ck_reviews_stars_range`, 3 FKs `Restrict`,
`ux_reviews_reservation_id`, `ix_reviews_tutor_created`, `ix_reviews_student_created`.
`Down()` revierte la tabla y restaura el seed histórico; además el archivo cierra con el bloque
`// ROLLBACK MANUAL` (SQL equivalente + `UPDATE`s para restaurar los ratings ficticios).

## 3. Testing gate frontend

```bash
cd web && npm run lint && npx tsc --noEmit && npm run build
```

- `npm run lint`: **0 errores**, 9 warnings preexistentes (ninguno de los archivos nuevos).
- `npx tsc --noEmit`: limpio.
- `npm run build`: OK, 22 rutas (mismas que antes; no hay rutas nuevas).

## 4. Smoke E2E contra la API real (`localhost:5037` + PostgreSQL local)

| Paso | Comando | Resultado |
|------|---------|-----------|
| 1 | `GET /api/reviews/tutor/{id}` sin reseñas | `{"items":[],"page":1,"pageSize":5,"totalCount":0}` |
| 2 | `GET /api/tutors/{id}` tras el seed a 0 | `rating: 0.00, reviews: 0` |
| 3 | Registro de estudiante + reserva `Completed` sembrada en BD | `201`, JWT emitido |
| 4 | `POST /api/reviews` (`stars: 5`) | **`201`** con `studentDisplayName` y `comment` |
| 5 | `GET /api/reviews/tutor/{id}` | `totalCount: 1`, `studentDisplayName: "Mariana C."` |
| 6 | `GET /api/tutors/{id}` | **`rating: 5.0, reviews: 1`** |
| 7 | `POST` duplicado | **`409`** |
| 8 | `PUT` con `stars: 9` | **`400`** |
| 9 | `PUT` válido (`stars: 4`) | `200`, `updatedAt` poblado |
| 10 | `GET /api/tutors/{id}` | **`rating: 4.0, reviews: 1`** (recomputado) |
| 11 | `GET /api/reviews/mine` | lista con la reseña editada |
| 12 | Limpieza | reseña, reserva, slot y usuario de prueba eliminados; tutor devuelto a 0 |

## 5. Pendiente de verificación manual

- Recorrido visual en `/estudiante/reservas` con una sesión real terminada (modal, estrellas,
  error inline, «Editar reseña» dentro de 24 h).
- `/tutores/[id]` con más de 5 reseñas para ejercitar «Ver más reseñas».
- Confirmar que el filtro `4.5+` del directorio excluye a los tutores con «Nuevo».
