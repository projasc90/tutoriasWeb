---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla compacta.

## Sprint actual — OOM en el catálogo por `TimeOnly.AddHours` (0.26.1)

**Periodo:** 2026-12-04 · **frontend 0.26.1** · **ERR-BE-014 / GOTCHA-039** · `docs/plans/2026-12-04-slot-generation-oom/`

### Qué motivó el cambio
- `GET /api/tutors` devolvía 500 y el contenedor moría con `OutOfMemoryException`. El stack
  apuntaba a `SlotGenerationService.GenerateSlots` línea 116 (`slots.Add`) dentro de
  `EnsureAheadAsync` ← `TutorService.SearchAsync`.
- No era un dato corrupto ni un pico de tráfico: la causa estaba en el propio bucle.

### Hecho
- **Causa:** `while (slotStart.AddHours(1) <= franja.EndLocal)` sobre `TimeOnly`. `AddHours`
  **envuelve** a las 24 h (`23:00.AddHours(1) == 00:00`), así que con fin 23:00 la condición
  nunca era falsa. `AvailabilityService` acepta 19:00–23:00 → un horario nocturno normal
  tumbaba el proceso con una petición anónima.
- **Generación** por minutos enteros del día (máx. 23/día; desbordamiento imposible) y fin
  `StartAt.AddHours(1)` en UTC. `zone.IsInvalidTime` omite los cupos del hueco DST (antes
  `ConvertTimeToUtc` lanzaba `ArgumentException` para tutores en Madrid/New York).
- **Purga** de `SlotRepository` delega en `IsInsideAvailability` (mismo `AddHours` defectuoso).
- **Entrada:** `EnsureAheadAsync` acota la ventana a `MaxWindowDays = 56`; `SlotsController`
  responde **400 `INVALID_RANGE`**. El endpoint es anónimo y aceptaba `?to=3000-01-01`.

### Pendiente
- Correr `api/scripts/verify-slot-oom.sql` contra Neon (aquí no había Postgres ni Docker):
  franjas con `end_local = '23:00'`, volumen por tutor y slots con `end_at <= start_at`.
- Deuda: franjas que crucen medianoche (22:00–02:00) no están soportadas por el modelo.

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.26.0 | Contenido de `/postular` en el CMS + editor en dos columnas | ADR-016 · `2026-12-04-content-editor-postular/` |
| 0.25.0 | Incidente del bloque, comprobante con archivo, materia y toasts | ADR-022 · `2026-12-04-booking-validation-toasts/` |
| 0.24.0 | Comprobantes del tutor, cards rellenas, slots libres y bloques continuos | ADR-021 · `2026-12-03-booking-blocks-tutor-proofs/` |
| 0.23.0 | Panel Admin: cuentas desactivables, comisión y liquidación al tutor | ADR-019/020 · `2026-12-03-admin-panel-payouts/` |

> Entradas ≤ v0.22.1 en `.ai/archive/active-memory-historico.md`.
