# Summary — OOM en generación de slots

## Qué se corrigió

`GET /api/tutors` tumbaba el proceso con `OutOfMemoryException`. La causa no era
un dato corrupto sino un bucle que nunca terminaba: `TimeOnly.AddHours` da la
vuelta a las 24 h, así que `while (slotStart.AddHours(1) <= franja.EndLocal)` con
`EndLocal = 23:00` sumaba slots indefinidamente. `AvailabilityService` acepta
franjas que terminan a las 23:00, de modo que un horario nocturno normal —expresado
por un tutor desde su panel— bastaba para replicar el fallo con una petición
anónima.

## Cambios

**`SlotGenerationService`**
- El recorrido de cada franja pasa a minutos enteros del día
  (`minute + 60 <= endMinute`): máximo 23 iteraciones, desbordamiento imposible
  por construcción.
- `EndAt = StartAt.AddHours(1)` en UTC. Antes el fin se convertía por separado
  desde la hora local, lo que además producía un slot inválido (`end < start`) al
  llegar a 23:00 y duraciones de 0/2 h en los cambios de horario.
- `TryConvertLocalToUtc` omite los cupos cuya hora local no existe (salto de
  primavera). Antes `ConvertTimeToUtc` lanzaba `ArgumentException` y tumbaba el
  catálogo público de cualquier tutor en `America/New_York` o `Europe/Madrid`.
- `IsInsideAvailability` nuevo: criterio único de «¿este slot cae en el horario?».
- `MaxWindowDays = 56`, espejo del rango que ya valida `booking_rules`.

**`SlotRepository`** — la purga delega en `IsInsideAvailability` en vez de repetir
`localTime.AddHours(1) <= f.EndLocal`, que tenía el mismo defecto en el borde del
día. El caso «horario deshabilitado» desaparece: ninguna franja `WeeklyEnabled`
casa.

**`SlotAvailabilityService`** — `EnsureAheadAsync` acota la ventana a
`now + MaxWindowDays`. Es el punto único por el que pasan el catálogo, el perfil y
el endpoint de slots, así que un solo recorte los cubre.

**`SlotsController`** — 400 `INVALID_RANGE` si `from`/`to` vienen explícitos e
incoherentes, en lugar de una lista vacía silenciosa.

## Resultado

- `dotnet build`: 0 advertencias, 0 errores.
- `dotnet test`: **378/378** (7 nuevos).
- Un tutor con franja 19:00–23:00 genera ahora 4 slots por día.
- `GET /api/tutors/{id}/slots?to=3000-01-01` queda acotado a 56 días.

## Deuda abierta

- **Sin soporte de horario que cruce medianoche** (p. ej. 22:00–02:00): el modelo
  guarda horas locales en `TimeOnly` y el día vive en el `DateTime`. Si el negocio
  lo pide, hay que rediseñar el modelo con un desplazamiento de día.
- **Verificación SQL pendiente de ejecución** contra Neon: queda en
  `api/scripts/verify-slot-oom.sql` (en esta máquina no había Postgres ni Docker).
- Si aparecen slots residuos de ejecuciones que murieron a mitad del bucle, la
  consulta 2 los muestra; no se borró nada automáticamente.
