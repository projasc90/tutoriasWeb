# Plan — Buscador de portada, perfil del tutor y checkout (0.34.0)

## Fase 0 — Modelo y migración

- `Tutor`: `ApproachTitle` (≤120), `ApproachItems` (`text[]`), `ApproachHidden`,
  `ReviewsHidden`. Los pasos se serializan como `Título|Descripción`
  (`ApproachItemsCodec`, mismo patrón que `subjects` en `text[]`).
- Nueva entidad `SinpeAccount` (singleton `00000000-…-0003`): `ReceptorPhone`,
  `ReceptorName`, `PaymentReason`, auditoría `UpdatedAt`/`UpdatedByUserId`.
- `Reservation.Topics` (`varchar(300)`).
- Migración `20261209053819_AddProfileCustomizationAndSinpeAccount` con bloque
  `// ROLLBACK MANUAL` y `defaultValue` en `approach_items` para no romper las 12
  filas del seed.

## Fase 1 — Perfil del tutor

- `TutorDto`: `TimeZoneId`, `ApproachTitle`, `ApproachItems`, `ApproachHidden`,
  `ReviewsHidden` como propiedades `init` (el record posicional no cambia).
- `TutorProfileResponse` / `UpdateTutorProfileRequest`: mismos campos como
  propiedades `init` para no tocar `TutorProfileServiceTests.CreateValidRequest`.
- `UpdateTutorProfileValidator` + `ValidateApproach` (título sin el separador,
  ≤60; descripción ≤240; máximo 3).
- UI pública: fuera badge «En Línea», tasa de asistencia, tiempo de respuesta y
  «12 Años de Cátedra»; KPI strip a 2 columnas; metodología y reseñas
  condicionadas; zona horaria del tutor bajo el título de horarios.
- `booking-engine.tsx`: fuera la píldora «En Vivo» y la tarjeta de horario
  especial; prop `timeZoneLabel`.
- Editor: `components/tutor/profile/approach-editor.tsx` integrado en
  `profile-form.tsx`.

## Fase 2 — Checkout

- Foto real del tutor en `order-summary.tsx` (`tutor.photoUrl` → `tutorPhotoUrl`).
- Countdown real: tick de 1 s, `secondsLeft = ceil((expiresAt-now)/1000)`,
  `TimerBanner({ secondsLeft })` con `mm:ss` y `role="timer"`.
- Temas: `PUT /api/reservations/{id}/topics` (dueño, estados vivos, ≤300, vacío =
  borrar, en bloque se escribe en todas las sesiones). El checkout lo guarda antes
  del comprobante y un fallo no bloquea el pago. El tutor lo ve en
  `/tutor/sesiones` junto a la materia y el nombre del alumno.

## Fase 3 — SINPE configurable

- `ISinpeAccountRepository` + `SinpeAccountRepository`, `SinpeAccountService`
  (validador explícito, GOTCHA-052), `SinpeAccountController`
  (`GET api/sinpe-account` anónimo, `PUT api/admin/sinpe-account` Admin).
- `ReservationService` gana `ISinpeAccountRepository` y resuelve
  número/titular/motivo con fallback a `SinpeConfig` + `SinpeAccountDefaults`.
  `PaymentInfoDto` publica `ReceptorName` y `PaymentReason`.
- Web: `useSinpeAccount()`, `payment-method-card` sin hardcodes, campo emisor a 8
  dígitos con `+506` fijo y `/admin/sinpe` para editarlo.

## Fase 4 — Buscador de portada

- `lib/tutores/search-params.ts`: `parseFilters` / `filtersToQueryString` +
  `normalizeAvailability` (`Hoy mismo → Hoy`).
- `/tutores/page.tsx` pasa a `async` con `searchParams: Promise<…>` (Next 16) y
  entrega `initialFilters` al directorio, que reescribe la URL al cambiar filtros.
- `HeroSearchCard`: controlado por `FormData`, `router.push` fusionando la query
  del `submitHref`, sin select de Nivel, chips de materias frecuentes navegables.
- CMS: se quitan los campos de nivel del editor y el validador acepta 0 opciones
  (el DTO y el JSON se mantienen para documentos guardados).

## Verificación

1. `cd api && dotnet build && dotnet test` → 462 superados, 8 omitidos.
2. `dotnet ef database update` aplicado en dev.
3. `cd web && npm run lint && npx tsc --noEmit` → 0 errores (8 warnings
   preexistentes).
4. `npx next build` → 36 rutas; `/admin/sinpe` presente; `/tutores` ahora `ƒ`.
5. Manual: portada «Física» + «Hoy» → `/tutores?query=Física&availability=Hoy`;
   perfil sin KPIs falsos; editor ocultando metodología y reseñas; checkout con
   foto, `mm:ss` decreciendo y SINPE del Admin; temas visibles en `/tutor/sesiones`.
