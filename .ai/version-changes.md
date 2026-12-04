---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.17.0) vive en `.ai/archive/version-changes-historico.md`.

## v0.25.0 — 2026-12-04

- **fix(booking):** incidente `22001 value too long for type character varying(100)` en `/api/reservations/block` (ADR-022, `docs/plans/2026-12-04-booking-validation-toasts/`).
  - **Causa:** la clave de idempotencia se concatenaba con los ids de los slots y superaba el `varchar(100)` (1 sesión = **101** caracteres; la versión anterior daba 100 exactos). Segunda causa oculta: `ux_reservations_idempotency_key` era único **global** y las N reservas del bloque comparten clave.
  - **Arreglo:** `block-${crypto.randomUUID()}` (longitud fija) + `BLOCK_INVALID_IDEMPOTENCY_KEY` (422) + índice único **parcial** `WHERE booking_group_id IS NULL` (migración `MakeIdempotencyKeyPartialForGroups`).
  - **feat(checkout):** el estudiante **sube el archivo** del comprobante (obligatorio). `reservations.comprobante_storage_path|file_name|content_type|size_bytes` (migración `AddReservationSubjectAndProof`); el servicio valida metadatos reales con `GetInfoAsync` y **exige que la ruta cuelgue del estudiante** (impedía adoptar comprobantes ajenos). Nuevo `POST /api/reservations/{id}/comprobante/file` (multipart, dev) y `GET /api/admin/payments/{id}/comprobante` + botón en `/admin/pagos`. `PaymentMethodCard` pasa de dropzone muerto a `<input type="file">` real.
  - **feat(booking):** la **materia** se valida contra las del tutor y se persiste en `reservations.subject`; viaja en la reserva para que el tutor sepa qué preparar.
  - **fix(booking):** elegir un día ya **no auto-marca** la primera hora (`viewDayKey` vs `activeDayKey`); antes navegar por el calendario creaba selecciones invisibles.
  - **feat(ui):** toasts globales con `@base-ui/react/toast` (ya instalado) — `ToastProvider` en el layout raíz + `useToast()`, integrado en reserva, checkout, tutor y admin. **Conviven** con los mensajes inline.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **364/364** (11 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK, 2 migraciones aplicadas.
  - **Deuda:** mostrar el comprobante al estudiante en `/estudiante/reservas`; `WalletEntryReason` propio para las compensaciones de carrera.

## v0.24.0 — 2026-12-03

- **feat(booking):** comprobantes de liquidación para el tutor, cards rellenas, slots libres reales y bloques de sesiones continuas (ADR-021, `docs/plans/2026-12-03-booking-blocks-tutor-proofs/`).
  - **feat(tutor):** `GET /api/tutors/me/payouts/{id}/comprobante` con **verificación de propiedad** (`GetComprobanteForUserAsync`, 404 si el lote es ajeno). Sección «Liquidaciones recibidas» en `/tutor/sesiones`: los datos ya llegaban al cliente (`earnings.payouts`) y **nunca se pintaban**.
  - **fix(seguridad):** `GetComprobanteAsync` no comprobaba dueño; solo lo salvaba el `[Authorize(Roles="Admin")]` del controller.
  - **ui:** `EarningsCard` pasa a rellena con letras blancas: Pendiente `bg-primary`, Girado `bg-success`, Saldo `bg-inverse-surface`. Se añade el token **`--success` `#146c2e`** al tema (MD3 no traía verde; `tertiary` es marrón).
  - **fix(slots):** el selector ofrecía horas **ya reservadas** — la cadena de lectura nunca cruzaba con `reservations`, así que el 409 aparecía solo al enviar y el contador «N libres» mentía. Nuevo `GetUnavailableSlotIdsAsync` + `SlotAvailabilityService.GetBookableAsync` descartan `PendingPayment`/`Confirmed`. **También** se corrigió `GetNextAvailableStartAsync` (el «próximo cupo» del catálogo anunciaba horas tomadas).
  - **feat(booking blocks):** se elimina el **«Pack 4 Sesiones»** (card muerta, sin rastro en backend) y en su lugar se pueden marcar 1-4 horas **consecutivas** pagadas con un solo comprobante. Nuevo `reservations.booking_group_id` (migración `AddReservationBookingGroup` con `// ROLLBACK MANUAL`): el único de `confirmation_number` pasa a **parcial** por grupo. `POST /api/reservations/block` valida consecutividad (`EndAt[i] == StartAt[i+1]`), mismo tutor y persiste en **una transacción** (todo o nada, con compensación del monedero si hay carrera). `SubmitComprobanteAsync` valida contra el **total** y `DecideAsync` resuelve el bloque entero.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **353/353** (14 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK, migración aplicada.
  - **Deuda:** cancelar una sola sesión de un bloque no está contemplado; la compensación de una carrera usa `CancellationCredit` como motivo prestado.

## v0.23.0 — 2026-12-03

- **feat(admin/payouts):** panel Admin completo y liquidación al tutor por SINPE (ADR-019, ADR-020, `docs/plans/2026-12-03-admin-panel-payouts/`).
  - **db:** `users` suma `is_active`/`deactivated_at`/`deactivation_reason` (migración `AddUserActiveFlag`); nuevas `tutor_payout_batches`/`tutor_payout_items`, `wallet_entries.payout_batch_id` y `booking_rules.platform_commission_percent` (migración `AddTutorPayouts`). Ambas con `// ROLLBACK MANUAL`; se descartaron los 24-25 `UpdateData` de `tutors.subjects` que propone el scaffolder (drift de ADR-012).
  - **comisión:** `BookingRules.PlatformCommissionPercent` (0-50, default 10 %) editable en `/admin/configuracion`. Se aplica al completar; **sin recálculo retroactivo**.
  - **fix crítico en `CompleteAsync`:** acreditaba el 100 % en **dos `SaveChanges` sin transacción**. Ahora acredita el **neto** (`CalculateNetPayout`) y persiste estado + crédito en **una transacción** (`CompleteWithPayoutAsync`), protegido por el índice único parcial `ux_wallet_entries_tutor_payout_reservation`.
  - **liquidación:** `TutorPayoutService` calcula el total **desde el ledger** (nunca desde `PriceCrc`), valida el comprobante contra los metadatos reales del storage, verifica monto (`expectedAmountCrc` en 422) y ejecuta lote + líneas + débito en una transacción con `FOR UPDATE`. Endpoints `GET /api/admin/payouts/pending`, `GET /api/admin/payouts`, `POST /api/admin/payouts`, `POST /api/admin/payouts/comprobante`, `GET /{id}/comprobante` y `GET /api/tutors/me/payouts` (cierra el P1 de ganancias).
  - **cuentas desactivables:** login → **403 `ACCOUNT_DISABLED`**; revocación de JWT en `OnTokenValidated` con caché de 30 s (`AccountStatusCache` + `IAccountStatusInvalidator`); el tutor desactivado desaparece del catálogo y de `/tutores/{id}`; reactivable. Invariantes «no autodesactivarse» y «no dejar el último Admin activo».
  - **admin de tutores:** `GET/PUT /api/admin/tutors` con email, estado, sesiones completadas y pendiente de girar; edición de credenciales, institución, tarifa, bio y materias (email **no** editable).
  - **frontend:** menú del Admin en **dos grupos** («Administración» + «Mi panel de tutor» si tiene perfil); `app/admin/layout.tsx` + `AdminSubnav` (se retira `<SiteHeader />` de las 5 páginas); `/admin/usuarios` con editar/rol/desactivar y `/admin/estudiantes` → redirect; `/admin/liquidaciones` con tabs, selección múltiple, total reactivo y `PayoutDialog`; tarjeta de Ganancias en `/tutor/sesiones`. `Admin` aceptado en las rutas de tutor (backend y `/tutor/disponibilidad`).
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **339/339** (30 nuevos), `npm run lint` 0 errores (8 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` OK (rutas `/admin/usuarios` y `/admin/liquidaciones`).
  - **Deuda:** el comprobante **del estudiante** sigue sin subida de archivo (el dropzone del checkout es UI muerta); desactivar un tutor no cancela sus reservas futuras.

## v0.22.1 — 2026-12-03

- **fix(cors):** el API acepta los tres orígenes del producto — `https://tuthoras.study`, `https://www.tuthoras.study` y `https://tutorias-web.vercel.app` (`docs/plans/2026-12-03-cors-multiorigen/`).
  - **Causa:** `www` es un origen distinto para CORS y `api/vercel.json` declaraba un único `Access-Control-Allow-Origin`; el preflight lo responde el **edge** de Vercel, así que `Cors__Origins` sola no cambiaba nada (ERR-BE-010 / GOTCHA-017).
  - **edge:** `api/vercel.json` pasa a **una entrada `headers` por origen** (`has` → `origin` con `eq`), ACAO exacto + `Vary: Origin`; se retira `Access-Control-Allow-Credentials` (la sesión usa `Authorization`, no cookies).
  - **backend:** nueva `Infrastructure/Configuration/CorsSettings.cs` (normaliza trim/`/` final/dedupe y falla al arrancar con un origen no absoluto `http`/`https` sin ruta); `Program.cs` loguea `[auralearn] CORS N origen(es): …` y avisa si queda vacía fuera de Development. Sin variable: `http://localhost:3000` en Development, vacío en Production.
  - **docs:** `deploy-guide.md` documenta que un dominio nuevo se sincroniza en **tres** sitios (`Cors__Origins`, `api/vercel.json`, Firebase *Authorized domains*); `infra.instructions.md`, ERR-BE-010 y GOTCHA-017 ampliados.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **308/308** (14 nuevos), `jq . api/vercel.json` válido.

## v0.22.0 — 2026-12-03

- **feat(auth/ui):** identidad visible en el header y paneles con sesiones en rejilla (ADR-018, `docs/plans/2026-12-03-header-auth-sessions-grid/`).
  - **db:** `users` suma `photo_url` (`varchar(500)`, nullable) con la migración `AddUserPhotoUrl` (solo la columna + rollback manual; se descartaron 24 `UpdateData` de `tutors.subjects` que propuso el scaffolder, mismo drift de ADR-012).
  - **backend:** el claim `picture` del ID token de Firebase viaja en `ExternalIdentity.PhotoUrl`, saneado en `FirebaseIdTokenValidator` (solo `http`/`https`, ≤500 chars); `AuthService` la persiste en el alta, en la vinculación por email y la refresca si cambió, **sin borrarla** cuando el token no la trae. `AuthResponse.PhotoUrl`; `GET /api/auth/me` pasa a leer de BD (devuelve `email`, `fullName` y `photoUrl` reales).
  - **frontend:** el header pierde la CTA «Reservar un Tutor» (y `chrome.nav.ctaLabel` sale de `landing-defaults.json`, del seed generado, de `LandingNavDto`, del validador, de `lib/types/landing.ts` y del editor `/admin/landing`). Sin sesión queda un botón **primario** «Iniciar sesión» visible en móvil; con sesión, `UserMenu` (avatar + nombre, rutas por rol y «Cerrar sesión» al final) con cierre por Escape/clic fuera/navegación. Nuevo `use-user-avatar` con prioridad **foto de tutor → foto de Google → iniciales** usando el `Avatar` de base-nova (antes sin uso).
  - **layout:** `/estudiante/reservas`, `/tutor/sesiones` y `/admin/pagos` pasan de lista vertical a `grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3` con tarjetas `h-full` y acciones al pie; contenedores a `max-w-7xl` alineados con los subnavs. La tarjeta de pagos reorganiza metadatos a 2 columnas y botones en fila.
  - **fix:** `ProfilePhotoCard` estaba importado pero no renderizado en `/tutor/perfil`: la foto de perfil del tutor no se podía subir desde la UI. Ahora aparece junto a la tarjeta de verificación.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **294/294** (9 nuevos), `npm run lint` 0 errores (8 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` 23 rutas.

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
