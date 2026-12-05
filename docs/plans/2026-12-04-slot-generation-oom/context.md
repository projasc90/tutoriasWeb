# Contexto — OOM en generación de slots

## Fecha
2026-12-04

## Síntoma
`GET /api/tutors` (catálogo público, anónimo) devuelve 500 y el proceso de la API
muere por falta de memoria. En el log de producción (Vercel Container, 2026-12-04
21:37) aparecen dos peticiones seguidas con el mismo stack:

```
System.OutOfMemoryException
  at System.Collections.Generic.List`1.AddWithResize(T item)
  at AuraLearn.Application.Services.SlotGenerationService.GenerateSlots(...) in /src/AuraLearn.Application/Services/SlotGenerationService.cs:line 116
  at AuraLearn.Infrastructure.Persistence.SlotRepository.<>c__DisplayClass6_1.<EnsureAheadInRangeAsync>b__4(Guid tutorId) in /src/AuraLearn.Infrastructure/Persistence/SlotRepository.cs:line 81
  at SlotAvailabilityService.EnsureAheadAsync(...) line 30
  at TutorService.SearchAsync(...) line 48
  at TutorsController.Search(...) line 31
```

## Causa raíz

`SlotGenerationService.GenerateSlots` recorría la franja con un bucle sobre
`TimeOnly`:

```csharp
var slotStart = franja.StartLocal;
while (slotStart.AddHours(1) <= franja.EndLocal)
{
    ...
    slots.Add(new Slot { ... });   // línea 116 del stack
    slotStart = slotStart.AddHours(1);
}
```

`TimeOnly.AddHours` **da la vuelta a las 24 h** (documentado por Microsoft:
*"If the result wraps past the end of the day, this method returns the number of
excess days as an out parameter"*): `23:00.AddHours(1) == 00:00`, que es `<= 23:00`.
Con cualquier franja cuyo `EndLocal` sea **23:00**, la condición nunca se vuelve
falsa → `slots.Add` en bucle infinito → `List.AddWithResize` → `OutOfMemoryException`.

No es un dato corrupto: `AvailabilityService.ReplaceForCurrentUserAsync` **acepta**
`EndLocal = 23:00` (exige minuto y segundo en 0 y `EndLocal <= 23:59`). Un tutor con
horario nocturno 19:00–23:00 tira el proceso con una sola petición anónima.

Además, antes de desbordar, `slotStart.AddHours(1)` en 23:00 producía
`endUtc < startUtc` (slot con duración negativa).

## Problemas secundarios encontrados

1. **Misma aritmética en la purga.** `SlotRepository.EnsureAheadInRangeAsync`
   comparaba `localTime.AddHours(1) <= f.EndLocal`; un slot de 23:00 nunca se
   clasificaba como «fuera de franja», así que la purga de horarios obsoletos
   fallaba justo en el borde del día.
2. **Endpoint anónimo sin tope de rango.** `SlotsController.GetSlots` acepta
   `?from=&to=` sin límite. `?to=3000-01-01` genera slots día a día durante
   ~356 000 días: OOM sin autenticación y sin datos especiales.
3. **DST no contemplado.** `TimeZoneInfo.ConvertTimeToUtc(local, zone)` lanza
   `ArgumentException` cuando la hora local no existe (salto de primavera). Un
   tutor con `America/New_York` o `Europe/Madrid` y una franja 02:00–04:00 hace
   fallar el catálogo público, porque el ensure-ahead corre dentro de
   `TutorService.SearchAsync`.

## Alcance
Backend (`api/`) únicamente. Sin cambios de esquema, sin migraciones, sin
frontend. Endpoint y contrato HTTP sin cambios salvo un 400 nuevo para rangos
incoherentes (`INVALID_RANGE`).
