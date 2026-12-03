---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.17.0) vive en `.ai/archive/version-changes-historico.md`.

## v0.21.0 — 2026-12-02

- **feat(sessions):** cada reserva confirmada obtiene su **reunion de Google Meet**, visible para estudiante y tutor (ADR-017, `docs/plans/2026-12-02-google-meet-sessions/`).
  - **db:** `reservations` suma `meet_link`, `meet_event_id`, `meet_created_at`, `meet_sync_error` (todas nullable); migración `AddReservationMeetLink` + rollback manual. Se descartaron las 24 `UpdateData` de `tutors.subjects` que propuso el scaffolding (drift conocido, ADR-012).
  - **backend:** puerto `IMeetingScheduler`, `GoogleCalendarSettings` (opcional; falla si está a medias), `GoogleCalendarMeetingScheduler` (refresh token cacheado, `events.insert?conferenceDataVersion=1&sendUpdates=all` con `hangoutsMeet`, polling del `entryPoint` de video, delete) y `DisabledMeetingScheduler`. `ReservationMeetCoordinator` orquesta en los **dos** caminos a `Confirmed` (monedero y approve del Admin), nunca lanza, es idempotente y persiste `meet_sync_error`. `ReservationDto` suma `MeetLink`/`MeetSyncError`; `POST /api/reservations/{id}/meet` (Admin o tutor dueño) reintenta (409 sin confirmar, 503 sin configurar).
  - **frontend:** `Reservation.meetLink`, `retryMeetLink()`, `web/lib/sessions.ts` (ventana 15 min antes / 30 después) y `components/sessions/join-session.tsx` con «Unirse a la sesión» (target `_blank`), estados «Aún no abre»/«Finalizada» y «Generar enlace» para el tutor. Integrado en `/estudiante/reservas`, `/tutor/sesiones` y la confirmación del checkout; el copy del placeholder deja de prometer algo que no ocurre.
  - **decidido:** cuenta de plataforma con refresh token (no OAuth por tutor), creación al confirmar el pago (no al reservar), fallo de Google best-effort con reintento manual, borrado del evento al cancelar y invitación por correo a tutor y estudiante.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **284/284** (18 nuevos), `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit` limpio.
  - **Pendiente manual:** Fase 0 (spike real del `conferenceData` con la cuenta organizadora) y definir `GoogleCalendar__*` en Vercel — ver `docs/plans/2026-12-02-google-meet-sessions/deploy.md`.

## v0.20.0 — 2026-12-02

- **feat(cms):** la página de inicio pasa a ser **editable desde el panel** (ADR-016, `docs/plans/2026-12-02-landing-cms/`).
  - **db:** nueva fila única `landing_settings` (`…0002`) con `content text`, `updated_at`, `updated_by_user_id`; migración `AddLandingSettings` (solo crea la tabla + rollback manual). Sin seed: el contenido por defecto vive en `LandingContentDefaults.SeedJson`.
  - **backend:** `LandingContentDto` tipado por sección + `Sections[]` (el índice es el orden); `LandingContentValidator` (10 claves sin repetir, hero obligatorio, conteos, longitudes, iconos/tonos en listas cerradas, enlaces internos); `LandingContentService`/`LandingContentRepository` con auditoría; `GET /api/landing` (anónimo) y `PUT /api/admin/landing` (Admin, 422 `LANDING_CONTENT_*`).
  - **frontend:** `web/lib/types/landing.ts`; `web/lib/landing/{defaults,tones,icons,server}.ts`; `use-landing-content` (caché de módulo); 13 componentes de `components/landing/` con props tipadas; `app/page.tsx` async con ISR de **60 s**; editor `/admin/landing` (visibilidad + reordenar, 10 secciones, «Restaurar textos actuales») y entrada «Contenido de inicio» en «Mi Panel».
  - **decidido:** iconos y tonos se guardan como **claves** (`verified`, `tertiaryFixed`) y se traducen a clases Tailwind literales (JIT; el panel no puede inyectar CSS). «Mostrar reseñas» oculta solo la sección de testimonios.
  - **scripts:** `web/scripts/export-landing-defaults.mjs` mantiene sincronizado `landing-defaults.json` ↔ `LandingContentDefaults.generated.cs`.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **267/267**, `npm run lint` 0 errores, `tsc --noEmit` limpio, `npm run build` 23 rutas, smoke API+UI verificado.

## v0.19.0 — 2026-12-01

- **feat(reviews):** el estudiante califica (1-5 estrellas + comentario) las sesiones finalizadas y esas reseñas alimentan el rating del tutor (ADR-015).
  - **Backend:** nueva entidad `Review` + migración `AddReviews` (tabla `reviews`, `ux_reviews_reservation_id` único, `ck_reviews_stars_range`, 3 FKs `Restrict`, rollback manual). `IReviewRepository`/`ReviewRepository` y `ReviewService` con la regla `Completed || Slot.EndAt + 1h`, edición 24 h, `DisplayName` («Mariana C.») calculado en servidor y recomputo idempotente de `tutors.rating`/`tutors.reviews`.
  - **API:** `ReviewsController` → `POST /api/reviews` (201/400/403/404/409/422), `PUT /api/reviews/{id}`, `GET /api/reviews/mine`, `GET /api/reviews/tutor/{id}` paginado y público.
  - **Seed:** los 12 tutores pasan de ratings ficticios (4.76-5.00 con 39-201 reseñas) a `0/0`; el catálogo los ordena después de los tutores con reseñas.
  - **Frontend:** `TutorRating`/`StarRow`, `StarRatingInput`, `ReviewDialog`, hooks `use-tutor-reviews`/`use-my-reviews`; modal «Calificar/Editar reseña» en `/estudiante/reservas` y listado real con «Ver más» en `/tutores/[id]` (elimina la reseña hardcodeada).
  - **db/docs:** ADR-015, `docs/plans/2026-12-01-tutor-reviews/`, `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **253/253**, `npm run lint` 0 errores, `tsc --noEmit` limpio, `npm run build` OK.

## v0.18.0 — 2026-12-01

- **feat(payments):** la plataforma pasa a **mono-moneda (₡ CRC) con SINPE Móvil como único método de pago** (ADR-014).
  - **Config única:** nuevo `web/lib/payments.ts` con `PLATFORM_CURRENCY`, `PLATFORM_CURRENCY_SYMBOL`, `ENABLED_PAYMENT_METHODS = ["sinpe"]`, `PAYMENT_METHOD_LABELS` y `crcToUsdReference()`. Reemplaza las **4 copias** de `Math.round(priceCrc / 520)` que había en `profile-form`, `step-subjects`, `step-review` y `onboarding-wizard`.
  - **Header:** eliminado el toggle `CRC ₡ / USD $` (era decorativo: `aria-pressed` fijo, sin estado ni conversión). `components/landing/currency-toggle.tsx` → `site-header.tsx` (el archivo siempre exportó `SiteHeader`); **13 imports** migrados. Eliminados los exports sin consumidores `IconBadge`, `MiniTrustBadge` y `StarGlyph`.
  - **Checkout:** `PaymentMethodCard` pierde el selector de 3 tabs —sin tarjeta ni IBAN, que solo mostraban «próximamente»— y queda una única tarjeta SINPE Móvil con la marca «Único método disponible».
  - **UI sin dólares:** retiradas las props `priceUsd` y los textos `~$X USD` de `tutores`, `mentors`, `application-card`, `subject-cards`, `booking-engine`, `order-summary` y las páginas que los pasaban. `booking-engine` deja de listar «Visa / Mastercard» y «Transferencia IBAN».
  - **Copy:** `rigor`, `steps`, `footer`, `tutor-cta`, `/postular`, `save-action-bar` y `availability-chrome` dejan de prometer tarjeta internacional, IBAN o USD.
  - **Contrato intacto (deuda explícita):** el API sigue exigiendo `PriceUsd` (`1..100`) en la postulación y en el perfil; el frontend lo envía derivado de `crcToUsdReference()` pero **no lo muestra en ninguna parte**. Retirarlo requiere tocar DTOs, servicios, entidad y migración (fuera de este alcance).
  - **docs:** ADR-014, `docs/plans/2026-12-01-mono-moneda-sinpe/`, README, `Instrucciones.md`, `CONTEXT_INDEX`, `PROJECT_MAP` y skill `sinpe-payments`.
  - Testing gate: `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` OK.
