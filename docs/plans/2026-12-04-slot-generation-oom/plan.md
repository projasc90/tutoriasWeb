# Plan — OOM en generación de slots

## Enfoque

El arreglo es **por construcción**, no con una guarda. Un `if (slotStart == ultimo)`
sobre `TimeOnly` habría dejado viva la clase de bug en la purga y en cualquier
reutilización futura. Se pasa el recorrido a **minutos enteros del día**, donde el
tope es el propio día: máximo 23 iteraciones por franja.

## Fase 1 — Núcleo de generación

| # | Cambio | Archivo |
|---|--------|---------|
| 1.1 | Bucle de franjas por minutos (`minute + 60 <= endMinute`), construyendo `TimeOnly.FromTimeSpan` | `SlotGenerationService.cs` |
| 1.2 | `EndAt = StartAt.AddHours(1)` en UTC en lugar de convertir el fin desde la hora local (una duración de 1 h no tiene por qué ser 1 h de reloj local en un cambio de horario) | `SlotGenerationService.cs` |
| 1.3 | `TryConvertLocalToUtc` con `zone.IsInvalidTime` → omite el cupo en el hueco DST en vez de lanzar `ArgumentException` | `SlotGenerationService.cs` |
| 1.4 | `IsInsideAvailability(...)` público: criterio único de «¿este slot cae en el horario?» con aritmética de minutos | `SlotGenerationService.cs` |
| 1.5 | Constante `MaxWindowDays = 56` (espejo del validador de `booking_rules`) | `SlotGenerationService.cs` |

## Fase 2 — Purga y entrada

| # | Cambio | Archivo |
|---|--------|---------|
| 2.1 | La purga delega en `IsInsideAvailability` (deja de duplicar la comparación con `TimeOnly.AddHours`). El horario deshabilitado ya no necesita un caso aparte: ninguna franja `WeeklyEnabled` casa | `SlotRepository.cs` |
| 2.2 | `EnsureAheadAsync` acota `to` a `now + MaxWindowDays`. Es el punto único de los tres consumidores (catálogo, perfil y endpoint de slots) | `SlotAvailabilityService.cs` |
| 2.3 | 400 `INVALID_RANGE` cuando `from`/`to` vienen explícitos e incoherentes; metadatos OpenAPI del 200/400 | `SlotsController.cs` |

## Fase 3 — Tests

| # | Escenario | Archivo |
|---|-----------|---------|
| 3.1 | Franja 19:00–23:00 → 4 slots, todos con `EndAt > StartAt` (regresión del OOM; con timeout para que una regresión falle como test y no cuelgue la suite) | `SlotGenerationServiceTests.cs` |
| 3.2 | Jornada 00:00–23:00 → 23 slots | `SlotGenerationServiceTests.cs` |
| 3.3 | Madrid, salto de primavera, franja 02:00–04:00 → solo el cupo de 03:00, sin excepción | `SlotGenerationServiceTests.cs` |
| 3.4 | `IsInsideAvailability`: acepta 22:00 en 19:00–23:00, rechaza 23:00 | `SlotGenerationServiceTests.cs` |
| 3.5 | `IsInsideAvailability`: día de excepción y horario deshabilitado | `SlotGenerationServiceTests.cs` |
| 3.6 | Ventana absurda (`to` año 3000) → acotada a `MaxWindowDays` | `SlotAvailabilityServiceTests.cs` |
| 3.7 | Ventana de 7 días → no se estira | `SlotAvailabilityServiceTests.cs` |

## Fase 4 — Datos y documentación

| # | Entregable | Archivo |
|---|-----------|---------|
| 4.1 | Consulta SQL de verificación (solo lectura) | `api/scripts/verify-slot-oom.sql` |
| 4.2 | Catálogo de errores | `.github/errors/backend.md` (ERR-BE-014) |
| 4.3 | Cierre de contexto | `.ai/` + bump `0.26.1` |

## Decisiones

- **Sin ADR nuevo:** es un `fix` de un bug con causa conocida, no una decisión
  arquitectónica. El tope de ventana no introduce política nueva: replica el rango
  1..56 que ya valida `BookingRulesService`.
- **`IsInsideAvailability` vive en `Application`** (no en `Infrastructure`) para
  poder testear la purga sin un `DbContext`; el repo no tiene tests de repositorio
  con EF (no hay InMemory/SQLite configurado).
- **Las horas ambiguas de otoño** se dejan con el offset estándar del BCL: no se
  duplican cupos ni se elige hora de verano.

## Riesgos
- El bucle por minutos asume granularidad de 1 h. `AvailabilityService` ya la exige
  (minuto y segundo en 0), así que el supuesto está garantizado en la entrada. Si
  mañana se admite otra granularidad, `60` debe salir de `booking_rules`.
- El recorte de ventana podría devolver menos slots de los esperados si alguien
  configura `booking_horizon_days > 56`; hoy es imposible (validador 1..56).
