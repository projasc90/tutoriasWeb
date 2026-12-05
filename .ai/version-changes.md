---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.22.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.28.2 — 2026-12-05

- **fix(cms):** la imagen del recuadro del hero no se podía publicar aunque la subida terminara bien (**GOTCHA-043/044**, `docs/plans/2026-12-05-landing-save-consistency/`).
  - **Causa:** `IFileStorage.SaveLandingImageAsync` devuelve `{ownerId:N}/landing/{archivo}` **sin barra inicial**, pero `EnsureLandingImage` lo validaba con `IsAllowedNavHref`, que solo acepta `/…`, `#…` o `http(s)://…`. Una imagen recién subida se rechazaba **siempre** al guardar, con un mensaje que parecía pedir una URL.
  - **fix(validador):** nuevo `IsAllowedImagePath` con las tres formas válidas: URL `http(s)`, ruta interna `/…` y ruta relativa del storage con categoría `landing` (`{32 hex}/landing/{archivo}`). Cubierto con dos `[Theory]` (4 rutas aceptadas / 4 rechazadas, incluidas `comprobante`, `../` y subcarpetas).
  - **fix(preview):** tras subir, la vista previa usaba el endpoint público, que lee la imagen **vigente del documento guardado**; como aún no se había guardado, devolvía 404 y parecía un fallo de subida. Ahora se muestra un `URL.createObjectURL(file)` inmediato (liberado al reemplazar o desmontar) con el aviso «Imagen subida. Pulsa Guardar cambios».
  - **fix(caché):** `landingHeroImageUrl(version)` y el `<img>` de la portada añaden `?v=<ruta>` para invalidar la caché del navegador y del `[ResponseCache]` al reemplazar la imagen.
  - Testing gate: `dotnet test` **413/413** (8 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK (26 rutas).

## v0.28.1 — 2026-12-05

- **fix(cms):** el editor de contenido perdía cambios y rechazaba enlaces intactos (`docs/plans/2026-12-05-landing-save-consistency/`, **GOTCHA-040/041/042**).
  - **Causa raíz:** `renderEditor(content, setContent, active)` era una **llamada de función**, no un componente. Los `onChange` de los editores hijos cerraban sobre el `content` del render en que se invocó el helper, así que editar un bloque reconstruía el documento desde una copia obsoleta: se descartaba lo escrito en otro bloque, reaparecían textos anteriores y el `PUT` enviaba un documento mezclado que el validador rechazaba por enlaces que el usuario nunca tocó.
  - **fix(estado):** `updateContent(updater)` con `setContent(prev => updater(prev))` y `renderEditor` → componente `SectionEditor` con los once casos en forma funcional. `ContentSidebar` y «Restaurar textos actuales» igual.
  - **fix(errores):** `LandingContentResult` gana `Errors` (`{property, code, message}`) y `UpdateAsync` devuelve **todos** los errores de FluentValidation (antes solo `Errors[0]`, así que el fallo de la imagen se reportaba con el mensaje de enlaces). El 422 incluye `errors[]`; la UI los pinta con `describeLandingField()` («Menú · enlace 3»).
  - **fix(imagen):** `LandingImageService.ConfirmAsync` valida con `GetInfoAsync` que el blob existe, pesa lo declarado y es imagen; nuevo `POST /api/admin/landing/hero-image/attach`. Sin esta confirmación se persistía una ruta inexistente y el recuadro fallaba al servirla, sin error al guardar.
  - **fix(caché):** `fetchLandingContent` con `cache: "no-store"` (GET del editor) y `refresh()` de `useLandingContent` tras guardar. El ISR de 60 s se mantiene solo para la portada.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **405/405** (7 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK (26 rutas).

## v0.28.0 — 2026-12-05

- **feat(cms):** el menú y el pie de la portada pasan de listas fijas a contenido con **visibilidad por enlace** y **destinos sugeridos** (`docs/plans/2026-12-05-landing-nav-hero-image/`).
  - **feat(nav):** `LandingNavItemDto` y `LandingLinkDto` ganan `Hidden` (opcional, `null` → `false`). Ocultar **conserva** el enlace en el documento: se puede volver a mostrar sin reescribirlo. `SiteHeader.visibleNavItems` y `FooterColumn` filtran los ocultos.
  - **feat(nav):** el validador distingue dos reglas de enlace: `hero.search.submitHref` sigue exigiendo ruta interna o ancla (su test es el guardarraíl de que la portada no enlaza fuera), mientras que menú y pie admiten además **URLs http/https** vía `EnsureHrefsAllowExternal`. Se rechazan `javascript:`, `data:`, `mailto:` y las protocol-relative (`//host`, open redirect).
  - **feat(admin):** nuevo `web/lib/landing/routes.ts` con las rutas públicas reales (`/`, `/tutores`, `/postular`, `/registro`, `/login`) y las anclas de la portada (`#buscador`, `#como-funciona`, `#catalogo`, `#disciplinas`, `#ser-tutor`). Se excluyen `/admin/*`, `/tutor/*` y `/estudiante/*`: exigen sesión y rol. Nuevo primitivo `HrefField` (desplegable agrupado + «Otra ruta o URL…» con texto libre) y `ToggleField` (interruptor `role="switch"`).
- **feat(hero):** el recuadro del hero deja de ser un degradado fijo.
  - **feat(hero):** nueva **imagen propia** (`hero.showcase.imagePath`) con subida directa a Blob (categoría `landing` nueva en `app/api/blob/upload/route.ts`) y respaldo multipart `POST /api/admin/landing/hero-image`. Endpoint anónimo `GET /api/landing/hero-image` para servirla. Sin imagen → se mantiene el degradado actual (cero regresiones).
  - **fix(security):** el endpoint público solo abre rutas con formato `{ownerId:N}/landing/{archivo}`; sin ese filtro, un documento con la ruta de un comprobante lo haría público.
  - **feat(hero):** dos interruptores, `showLiveLabel` (píldora «En Vivo») y `showSessionCard` (tarjeta de sesión). Con la tarjeta apagada la píldora flota sola en la esquina. Las tarjetas flotantes (calificación y confirmación) siguen siempre.
  - **feat(compat):** todo se resuelve en `LandingContentService.WithBlanks` con parámetros opcionales en los records: **sin migración**, sin tocar `landing-defaults.json` ni regenerar el `.cs` del seed, y los 378 tests previos siguen compilando sin cambios.
- Testing gate: `dotnet build` 0 warnings, `dotnet test` **398/398** (20 nuevos: 9 de contrato/validador + 11 de la imagen), `npm run lint` 0 errores (8 warnings previos), `tsc` limpio, `npm run build` OK (26 rutas).

## v0.27.0 — 2026-12-04

- **feat(tutor):** el monedero y las liquidaciones recibidas salen de `/tutor/sesiones` y pasan a una página propia, `/tutor/monedero` (`docs/plans/2026-12-04-session-order-wallet/`). `fetchTutorEarnings` + `openPayoutComprobante(token, id, "tutor")` se mueven sin cambios de contrato; el header de sesiones deja de usar `HeaderMetric` y pasa a un **enlace con el saldo** a la página nueva. Ruta registrada en `tutor-subnav.tsx` y en `TUTOR_ITEMS` de `user-menu.tsx`.
- **feat(sesiones):** las listas de sesiones se agrupan y ordenan en el cliente con `web/lib/session-order.ts` (`groupSessions`), compartido por tutor y estudiante. Bloques: **Esperando pago** (por `expiresAt` ASC, caducan en 60 min) → **Por cerrar** (solo tutor: `Confirmed` con `endAt` pasado, `endAt` DESC) → **Próximas** (`startAt` ASC) → **Completadas / anteriores** (`endAt` DESC) → **Canceladas y expiradas** al final. Antes el tutor recibía `OrderByDescending(Slot.StartAt)` (la más lejana arriba) y el estudiante por `CreatedAt`. Los `OrderBy` del repositorio se conservan: el API no cambia.
- **refactor(ui):** los mapas de estado se centralizan en `web/lib/reservation-status.ts` (`RESERVATION_STATUS_LABEL` / `RESERVATION_STATUS_TONE`). El tutor usaba un ternario inline con **todos** los badges en gris y `Rejected` cayendo en el `else`; ahora coincide con el estudiante.
- **style(saldos):** las cards de saldo pasan de relleno a **fondo neutro con borde de color**. `EarningsCard` se extrae a `web/components/tutor/earnings-card.tsx`: `border border-outline-variant border-l-4` + acento `border-l-primary` / `border-l-success` / `border-l-on-surface-variant`, icono en badge tonal y valor con `font-numeric`; sin `shadow-*`. La card del estudiante (`/estudiante/monedero`) aplica el mismo criterio con `border-l-primary`.
- Testing gate: `npm run lint` **0 errores** (8 warnings previos), `tsc --noEmit` limpio, `npm run build` OK (**26 rutas**, `/tutor/monedero` estática). Sin cambios en `api/`: el gate backend no aplica.

## v0.26.1 — 2026-12-04

- **fix(slots):** `OutOfMemoryException` en producción al listar el catálogo (`GET /api/tutors`, anónimo). El bucle de `SlotGenerationService.GenerateSlots` era `while (slotStart.AddHours(1) <= franja.EndLocal)` sobre `TimeOnly`; `AddHours` **envuelve** a las 24 h (`23:00 + 1 h == 00:00`), así que con `EndLocal = 23:00` no terminaba nunca. `AvailabilityService` acepta esa franja (horario nocturno normal), de modo que el fallo era alcanzable desde el panel del tutor. `docs/plans/2026-12-04-slot-generation-oom/`, **ERR-BE-014**, **GOTCHA-039**.
  - **fix(gen):** recorrido de la franja en **minutos enteros** del día (`minute + 60 <= endMinute`): desbordamiento imposible por construcción (máx. 23/día). `EndAt = StartAt.AddHours(1)` en UTC en vez de convertir el fin desde la hora local — antes 23:00 producía `end < start` y los cambios de horario daban duraciones de 0/2 h.
  - **fix(dst):** `zone.IsInvalidTime` antes de `ConvertTimeToUtc`; en el salto de primavera la hora no existe y el BCL lanza `ArgumentException`, que tumbaba el catálogo de un tutor en `Europe/Madrid` o `America/New_York` con franja 02:00–04:00. La hora se omite en vez de inventar el cupo.
  - **fix(purga):** `SlotRepository` delega en el nuevo `SlotGenerationService.IsInsideAvailability`; su `localTime.AddHours(1) <= f.EndLocal` tenía el mismo defecto y nunca purgaba el slot de 23:00. El caso «horario deshabilitado» desaparece: ninguna franja `WeeklyEnabled` casa.
  - **fix(seguridad):** `EnsureAheadAsync` acota la ventana a `SlotGenerationService.MaxWindowDays` (56, espejo de `booking_rules`). El endpoint de slots es **anónimo** y aceptaba `?to=3000-01-01` → OOM sin autenticación. `SlotsController` responde **400 `INVALID_RANGE`** si `from`/`to` son incoherentes.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **378/378** (7 nuevos), incluida una regresión con timeout para que un retorno del bucle infinito falle como test y no cuelgue la suite. Frontend sin cambios funcionales.
  - **Deuda:** sin soporte de franjas que crucen medianoche (22:00–02:00) — el día tendría que vivir en el `DateTime`, no en el `TimeOnly`. Verificación SQL pendiente contra Neon: `api/scripts/verify-slot-oom.sql`.

## v0.26.0 — 2026-12-04

- **feat(cms):** el documento de contenido cubre también la página `/postular` y el editor se reorganiza en dos columnas (ADR-016 ampliado, `docs/plans/2026-12-04-content-editor-postular/`).
  - **feat(postular):** nuevo nodo `postular` (insignia, titular, párrafo y hasta 6 ventajas con icono) en `LandingContentDto`, **antes de `UpdatedAt`** (record posicional). `LandingContentService.WithBlanks()` rellena el nodo con los defaults cuando la fila guardada no lo tiene → **sin migración** y sin romper el `PUT` del editor anterior. `ValidatePostular` exige 1-6 ventajas y los iconos entran en la whitelist compartida.
  - **fix(postular):** la página deja de tener textos hardcodeados y **se elimina el bloque «Ingresos promedio estimados / ₡380.000»**. Pasa a server component `async` con `getLandingContent()` (ISR 60 s) y recibe `chrome` en el header.
  - **refactor(admin):** `/admin/landing` usa `lg:grid-cols-[300px_minmax(0,1fr)]`. Nuevo `content-sidebar.tsx` (lista plana de 12 entradas: 10 secciones con número, flechas y visibilidad + «Página Postular» y «Menú y pie de página»); se eliminan las píldoras, la tarjeta «Secciones y orden» y `section-list-editor.tsx`. El chrome solo se muestra bajo su entrada.
  - Testing gate: `dotnet build` 0 warnings, `dotnet test` **371/371** (4 nuevos), `npm run lint` 0 errores, `tsc` limpio, `npm run build` OK (25 rutas, `/postular` ISR).
  - **Verificado sobre datos reales:** la fila en `landing_settings` (`2026-12-02`, 13 754 bytes) **no** contenía `postular` y el `GET /api/landing` lo devuelve completo (backfill en lectura).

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
