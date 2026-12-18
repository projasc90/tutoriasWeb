---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 90
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.31.0) vive en `.ai/archive/version-changes-historico.md`.

## v0.49.1 — 2026-12-18

- **perf(web):** el directorio `/tutores` ya no invoca el RSC en cada tecla/cambio de filtro.
  `tutores-directory.tsx` sincroniza la URL con `window.history.replaceState` (History API
  nativa, integrada al router de Next 16) en lugar de `router.replace`, que disparaba una
  nueva petición RSC a la Function en cada cambio. Reduce consumo de Fluid Provisioned Memory.
- **perf(web):** `/tutores/[id]` deduplica `fetchTutor` entre `generateMetadata` y la página
  con `cache` de React: una sola llamada a `GET /api/tutors/{id}` por request.
- Gate web: lint 0 errores, `type-check` y `build` OK.

## v0.49.0 — 2026-12-16 (app 0.1.2)

- **feat(tutores): varias instituciones educativas (1-5).** `Tutor.Institutions` en `text[]`
  (migración `20261216201406_AddTutorInstitutions`: add + backfill desde `university` + drop
  índice/columna, con ROLLBACK MANUAL). `InstitutionList` centraliza normalización
  (recorte, dedupe sin mayúsculas) y validación. DTOs duales: `Institution` (primera) se
  mantiene y `Institutions` (`init`) trae la lista; si llega la lista tiene prioridad sobre el
  campo heredado (la app Flutter sigue funcionando). Alta, perfil (`/tutor/perfil`) y panel
  Admin editan la lista; el filtro del directorio busca en cualquiera de los centros.
- **feat(checkout SINPE):** etiqueta «Número de teléfono de quien envía» y **número de
  comprobante opcional** en web y API (`SubmitComprobanteRequest`/`SinpeComprobanteDto`
  nullable; vacío = sin número y no participa en la idempotencia). La cola Admin muestra
  «Sin número» cuando falta.
- **feat(filtro):** título del filtro «¿De dónde prefieres que el tutor sea egresado?»;
  la opción sin filtro sigue siendo «Todas».
- **feat(precio): piso mínimo ₡7.000.** `CatalogsJson.PriceMinFloorCrc` (default y
  normalización de filas guardadas en `CatalogsService`); espejos web/Flutter y
  `DEFAULT_FILTERS.priceMin`; `parseFilters` y el input lo respetan. La tarifa mínima por hora
  del tutor sube a ₡7.000 en los tres validadores (alta, perfil, Admin) y en la UI web/Flutter
  (`app 0.1.2`).
- Tests backend **606** (10 omitidos): `InstitutionListTests`, multi-institución en
  `TutorProfileServiceTests`, comprobante opcional en `SinpeComprobanteValidatorTests` y
  `BookingValidationTests`, piso 7000 en `CatalogsServiceTests`.

## v0.48.0 — 2026-12-14

- **feat(estudiante): página `/estudiante/perfil`** con nombre editable y teléfono opcional.
  `GET/PATCH /api/auth/me` (`UserProfileService` + `UpdateMyProfileValidator`); el teléfono se
  normaliza con `TutorPhone` (8 dígitos CR) y `""` lo borra. El header muestra el nombre nuevo
  sin re-login (`useAuth.updateProfile`). Entrada en `student-subnav` y `user-menu`.
- **db:** migración `20261214222933_AddUserPhone` (`users.phone varchar(20)`, nullable) +
  rollback manual.
- **feat(landing): calificación real del hero.** `GET /api/landing/rating` (AVG 2 dec + COUNT
  de todas las reseñas, `ResponseCache(60)`); el badge muestra `X.XX / 5.0` + `N evaluaciones`
  solo si `hero.showcase.showRating` y hay reseñas. Se eliminaron `ratingValue`/`ratingCaption`
  del CMS y se añadió el toggle «Calificación real» en `/admin/landing`.
- **fix(ci):** `web-ci` *Type-check* fallaba siempre (`TS2304 LayoutProps`). Nuevo script
  `npm run type-check` = `next typegen && tsc --noEmit`; el workflow lo usa.
- **fix(ui):** icono `percent` del cargo de servicio a `text-[11px]` (checkout y motor de
  reserva), a tono con `text-label-sm`.
- Tests backend **592** (10 omitidos): `UserProfileServiceTests` + caso `ShowRating`.

## v0.47.0 — 2026-12-13

- **feat(tutores): teléfono de contacto/SINPE** (`tutors.phone`). Se pide en el paso
  **Documentos** del alta (obligatorio, 8 dígitos, normalizado por `TutorPhone`), se edita en
  `/tutor/perfil`, el Admin lo ve en `/admin/liquidaciones` y el diálogo de giro lo **precarga**, y
  el estudiante lo ve en sus reservas `Confirmed`/`Completed`.
- **seguridad:** `ReservationDto.TutorPhone` se anula en el servidor salvo que la reserva esté
  pagada, y el catálogo público (`/api/tutors`) **no** expone el número.
- **db:** migración `20261213082202_AddTutorPhone` (`phone varchar(20)`, nullable) + rollback manual.
- **ui(reserva/checkout):** la fila del cargo de servicio pasa a `text-label-sm` (mismo tamaño que
  el texto de ayuda de la tarjeta) e icono de 14 px.
- Tests backend **589** (10 omitidos); 22 casos nuevos, incluido `TutorPhoneTests`.

## v0.46.0 — 2026-12-13

- **feat(cms): términos, privacidad y ayuda editables desde `/admin/landing`.** El texto que
  estaba en JSX pasa al seed (`landing-defaults.json`) y se sirve desde el documento único; se
  persiste en `landing_settings` al primer guardado. Nodos nuevos `legal.{terms,privacy}` y
  `help` como propiedades `init` del DTO (GOTCHA-038), rellenados en `WithBlanks` para
  documentos antiguos.
- **feat(cms): fecha legal por página.** El servidor sella `updatedAt` y solo la avanza si el
  contenido de **esa** página cambió (comparación del JSON sin `updatedAt`); editar el hero no
  reescribe la fecha de los términos.
- **feat(cms): iconos `mail`, `call` y `smartphone`** en el catálogo (TS + whitelist C#) y
  «Centro de Ayuda» del pie enlazado a `/ayuda`.
- **fix(auth): el logout siempre vuelve a la portada.** Antes solo limpiaba el storage: sin
  navegación, las 10 guardas de rol mandaban a `/login`. Ahora cierra Firebase con tope de 1,2 s
  y hace `location.replace("/")` sin emitir `anonymous` (evita la carrera con las guardas y
  el «atrás» no recupera la vista autenticada).
- **perf(web):** `/terminos`, `/privacidad` y `/ayuda` pasan de `revalidate 3600` a **60 s**.
- Validación: `MaxLegalParagraph = 2000`; cada sección exige al menos un párrafo **o** una
  viñeta (hay secciones solo con lista). Tests backend **557** (10 omitidos).

## v0.45.1 — 2026-12-13

- **fix(reglas): el cargo de servicio se guardaba solo en memoria.** El `PUT` respondía 200
  con `platformFeeCrc`/`platformFeeDescription`, pero el `GET` siguiente los devolvía `null`
  y la fila en BD no cambiaba. Causa: `BookingRulesRepository.UpsertAsync` copiaba los campos
  **uno a uno** sobre la entidad rastreada y la lista no incluía los nuevos. Ahora usa
  `Entry(existing).CurrentValues.SetValues(...)` (ERR-BE-017). Mismo arreglo aplicado a
  `SinpeAccountRepository`, `CatalogsRepository` y `LandingContentRepository`, que tenían el
  mismo patrón y habrían fallado con el próximo campo.
- **test(reglas):** `BookingRulesRepositoryTests` (Postgres real, `AURALEARN_TEST_POSTGRES`)
  cubre el ida y vuelta y el borrado del cargo; comparte colección con
  `EfTransactionStrategyTests` para no recrear el esquema en paralelo.
- **fix(web):** los errores de `PUT /api/admin/booking-rules` y del informe ya no son
  genéricos: `404` explica que el API desplegado no reconoce la ruta y el resto muestra el
  código HTTP.
- Verificado end-to-end: `PUT` → 200, `GET` → 750, `SELECT` en Postgres → `750|Cargo de prueba`.

## v0.45.0 — 2026-12-12

- **feat(reglas): comisión fija de servicio que se suma al total del estudiante.**
  `booking_rules.platform_fee_crc` + `platform_fee_description` (₡0–100 000, texto ≤120,
  obligatorio con monto). Vacío ⇒ el checkout no muestra la fila y nada cambia. La web
  (`booking-engine`, `OrderSummary`, checkout) muestra **Subtotal + cargo = Total**.
- **db(reservas): `reservations.platform_fee_crc`** — **snapshot** del cargo al reservar
  (NOT NULL default 0). En un bloque se guarda **solo en la primera reserva del grupo**,
  así `Sum(PriceCrc + PlatformFeeCrc)` nunca lo multiplica. `ReservationDto.TotalCrc` y
  `BookingGroupDto.{PlatformFeeCrc, SubtotalCrc}` lo exponen derivado.
  Migración `20261213014922_AddPlatformServiceFee` (+ `// ROLLBACK MANUAL`).
- **feat(admin): `/admin/ingresos`** con `GET /api/admin/revenue?from=&to=&page=&pageSize=`:
  totales de cargo y comisión, movimientos paginados, serie mensual (hora CR) y totales por
  tutor. Rango por defecto 6 meses; máximo 36 (422 `REVENUE_INVALID_RANGE`).
  La comisión % se lee del **ledger** (`PriceCrc - neto`), no se recalcula.
- **feat(cms): icono `percent`** en `LANDING_ICON_OPTIONS` y en `LandingContentOptions.Icons`
  (espejo manual: si falta en C#, el `PUT` del contenido da `LANDING_CONTENT_INVALID_ICON`).
- **fix(admin/pagos):** la tarjeta del comprobante muestra el cargo de servicio cuando > 0.
- **Sin cambios** en la liquidación del tutor ni en las cancelaciones: la comisión % sigue
  mirando solo `PriceCrc` y el crédito por cancelación no incluye el cargo.
- Tests backend **549** (8 omitidos sin `AURALEARN_TEST_POSTGRES`). Gate web: tsc limpio,
  lint 0 errores (8 warnings previos), build 39 rutas.

## v0.44.0 — 2026-12-12

- **refactor(pizarra): la paleta de matemáticas pasa a riel + panel (patrón Photoshop).**
  Antes las cuatro secciones estaban **apiladas** en un panel fijo: con 30+ glifos había
  que recorrerlo entero y no cabía en el panel lateral de Meet. Ahora un **riel vertical**
  de cuatro iconos (Operadores `calculate`, Cálculo `functions`, Griegas `π`, Plantillas
  `superscript`) y **un solo panel abierto** a su derecha con los símbolos de esa sección.
  Pulsar el icono activo lo cierra; **clic fuera** o `Escape` también, para que el panel
  no tape el lienzo justo cuando se quiere dibujar.
- **feat(pizarra): tamaño antes de colocar.** Control **S / M / L** en el panel
  (`fontSize` = `0.03 / 0.04 / 0.06` de la altura del lienzo) con vista previa del glifo
  armado a escala real. `stampSize` lo comparten la estampa de la paleta **y** el texto
  escrito a mano: si solo lo usara uno, escribir `∑` desde la paleta y `x` a mano daría
  dos tamaños distintos en la misma fórmula.
- **fix(pizarra):** comentario de `SHAPE_TOOLS` duplicado en `whiteboard-canvas.tsx`
  (residuo de la edición anterior).
- **Sin cambios en `api/` ni en las reglas de RTDB**: `fontSize` ya viajaba en el evento
  y `buildScene` lo lee; los símbolos siguen siendo `kind: "text"`.
- **Deuda anotada:** redimensionar un objeto **ya colocado** (selección + tirador) exige
  ocultarlo y reinsertarlo, porque el log es append-only y no hay evento de actualización;
  el `id` cambiaría y rompería las pilas de deshacer/rehacer. Se decidió ajustar el tamaño
  **antes** de colocar.
- Validado: `tsc` limpio · lint 0 errores (8 warnings previos) · `next build` OK.

## v0.43.0 — 2026-12-12

- **fix(pizarra): el texto no se podía escribir.** La rama `tool === "text"` de
  `handlePointerDown` no llamaba a `preventDefault()`: React montaba el `<input>` con
  `autoFocus`, y acto seguido la acción por defecto del `pointerdown` sobre el canvas
  movía el foco, disparaba `onBlur` → `commitDraft` con el valor vacío → el campo
  desaparecía sin dejar escribir. Ahora se llama a `preventDefault()` en el
  `pointerdown` (evita además la selección de texto y el arrastre fantasma).
- **fix(pizarra): el texto se duplicaba al confirmar con Enter.** `commitDraft()` hacía
  `setDraft(null)` y el desmontaje del input disparaba `blur`, que llamaba a la misma
  instancia con el `draft` aún no nulo → segundo evento idéntico. Se añade una guarda
  `committed` (ref) que se marca **antes** de tocar el estado.
- **fix(pizarra):** el campo de texto se posicionaba donde va la **línea base**, no
  donde se ve el texto: se alinea con `-translate-y-full`.
- **feat(pizarra): paleta de notación matemática.** Panel **flotante a la izquierda**
  (`whiteboard-math-palette.tsx`), colapsable, con símbolos en filas horizontales:
  operadores (`+ − × ÷ ± = ≠ ≤ ≥ ≈ ∞`), cálculo (`∑ ∏ ∫ ∂ √ ∛ lim Δ →`), griegas y
  plantillas (`x² x³ xⁿ a/b f(x) sin cos tan log ln`). Se superpone al canvas, así que
  no consume alto de layout (GOTCHA-083).
- **feat(pizarra):** modo **estampa**. Clic en un símbolo → el siguiente clic en el
  lienzo lo coloca ahí mismo, y la selección se mantiene armada hasta `Escape` (caso
  típico: varias integrales seguidas). Elegir otra herramienta la suelta, para que el
  siguiente clic no sorprenda.
- **feat(pizarra): raíz cuadrada dibujada.** `ObjectKind` += `"sqrt"`: gancho + barra
  superior sobre el rectángulo que define el arrastre, de modo que la barra cubre
  exactamente lo que se quiere encerrar (no es el carácter `√`). `outlinePoints` la
  trata como su caja, así que la goma la borra completa.
- **Sin cambios en `api/` ni en las reglas de RTDB**: los símbolos viajan como
  `kind: "text"` y la raíz como `kind: "sqrt"` dentro de `type: "stroke"`.
- Validado: `tsc` limpio · lint 0 errores (8 warnings previos) · `next build` OK.

## v0.42.0 — 2026-12-12

- **feat(disponibilidad):** el Gestor de Disponibilidad marca los **cupos ya
  reservados**. Antes la grilla decía "N cupos abiertos" con el total teórico y
  el header mostraba `0%` fijo (`occupiedHours={0}` y `busySlotsByHour={new Map()}`).
  Ahora cada franja muestra `X de Y libres` + `K ocupados` con hora y alumno, y la
  cabecera calcula el % real (con clamp a 100).
- **feat(disponibilidad):** nuevo módulo puro `web/lib/availability-occupancy.ts`
  que cruza las sesiones de `GET /api/reservations/tutor-sessions` con la matriz
  **semanal recurrente** usando una ventana móvil de **7 días** (cada `weekday`
  aparece una sola vez, así los conteos nunca superan la capacidad mostrada).
  Clave de cupo = `${weekday}|HH:mm` en la zona del tutor (`Intl.formatToParts`,
  no `America/Costa_Rica` fijo), y los inicios de cupo replican el bucle de
  `SlotGenerationService` (pasos de 60 min, admite franjas con minutos ≠ 00).
  **Sin cambios en `api/`.**
- **fix(disponibilidad):** cuenta como ocupado lo mismo que bloquea el slot en el
  backend (`PendingPayment` + `Confirmed`), espejo de
  `ReservationStateMachine.SlotBlockingStates`. `Cancelled`/`Expired`/`Rejected`/
  `Completed` liberan la hora.
- **fix(disponibilidad):** avisos no silenciosos: error al cargar sesiones (los
  cupos podrían verse libres sin estarlo) y contador de reservas activas **fuera de
  las franjas publicadas** (p. ej. tras borrar una franja), con copy distinto si el
  horario semanal está desactivado.
- **refactor(disponibilidad):** `DayColumn` recibe `occupancyByHour` en vez de
  `slotsOpenByRule` + `busySlotsByHour` (esta última se declaraba `"weekday|hour"`
  pero se leía con `${weekday}`, y nunca recibía datos). Eliminado `zonaLabel`
  (código muerto que arrastraba un warning de lint).

## v0.41.0 — 2026-12-10

- **feat(pizarra):** formas y texto en el lienzo: **línea, flecha, rectángulo, elipse
  y texto**, además del lápiz y la goma. Sin cambios en `api/` ni en las reglas de
  RTDB: el objeto viaja con `type: "stroke"` y un campo `kind`, que el `.validate` no
  restringe ni `ValidateEvents` inspecciona.
- **refactor(pizarra):** `SceneStroke` → `SceneObject` con `kind`; `drawStrokes` →
  `drawObjects` (switch por forma) y `visibleStrokes` → `visibleObjects`. Nuevo
  `outlinePoints(object)` que aproxima cualquier forma a una polilínea, de modo que el
  **hit-test de la goma sigue siendo uno solo** (distancia punto-segmento) en vez de
  una ecuación por forma: 4 vértices para el rectángulo, 32 muestras para la elipse,
  la caja del texto.
- **feat(pizarra):** dos ritmos de envío. El lápiz sigue volcando cada 100 ms (flujo
  continuo); las formas y el texto emiten **un solo** evento al terminar.
- **feat(pizarra):** el texto se escribe en un `<input>` superpuesto en el punto
  pulsado (`Enter` confirma, `Escape` cancela). `prompt()` está bloqueado en iframes
  de terceros, así que no era una opción.
- **fix(pizarra):** el aviso de guardado pasa a ser **texto inline** junto al título
  (`N elemento(s) · TutHoras · ✓ Guardada HH:MM`) y el botón **alterna** entre
  `Guardar` y `Reabrir pizarra`. Antes el aviso ocupaba una fila propia de ~44 px que
  le robaba altura al lienzo (GOTCHA-083) y el botón de guardar quedaba deshabilitado
  justo cuando había que reabrir.
- **fix(pizarra):** `send()` y `collectLog()` vuelven a enumerar campos a mano — el
  mismo error de GOTCHA-082 — así que `kind`, `text` y `fontSize` se habrían perdido en
  silencio. Ahora el cuerpo del evento se construye por **exclusión** (`eventData`), y
  la vista previa castea `data` a `Partial<Chunk>` en lugar de a una lista cerrada de
  campos.
- **fix(pizarra):** `ctx.font` no acepta variables CSS: `var(--font-sans, …)` se
  ignora en silencio y el texto salía a 10 px (el tamaño inicial del contexto), sin
  error alguno. Ahora usa una familia real.
- Validado: `dotnet test` **518/518** (8 omitidos) · `tsc` limpio · lint 0 errores
  (8 warnings previos) · `next build` OK.

## v0.40.0 — 2026-12-10

- **feat(sesiones):** el tutor puede **cancelar una sesión con justificación** desde
  `/tutor/sesiones`. Las reglas de cancelación eran exclusivas del estudiante (el
  `PATCH /cancel` está acotado con `[Authorize(Roles = "Estudiante")]` y valida
  `StudentId`), así que se añade un contrato propio:
  `PATCH /api/reservations/{id}/tutor-cancel` con `{ reason }` obligatorio
  (10–300). Propiedad contra `Slot.Tutor.UserId` (Admin incluido si tiene perfil).
- **Regla de dinero:** si la reserva estaba `Confirmed`, el estudiante recupera el
  monto **íntegro** al monedero **sin** la ventana de anticipación: la causa es del
  tutor, no del estudiante. Motivo de ledger nuevo `TutorCancellationRefund = 5` para
  distinguirlo del `CancellationCredit` del estudiante. `PendingPayment` no acredita
  (nunca salió dinero).
- **Una `Confirmed` vencida no se cancela, se completa:** cancelarla sería no pagarle
  al tutor una sesión ya dada (422 `SESSION_ALREADY_ENDED`). En un bloque se cancelan
  todas sus sesiones, salvo las ya vencidas (ADR-021: el bloque es una sola compra).
- **db:** columna `reservations.cancellation_reason` (varchar 500, nullable) +
  migración `20261210200246_AddReservationCancellationReason` con `Down()` y bloque
  `// ROLLBACK MANUAL`. `null` = canceló el estudiante, así una sola columna dice
  quién canceló.
- **fix(ui):** el botón «Completar sesión» ya no queda pegado a la card «Sala de la
  sesión». Pasa a una **fila de acciones** con `mt-auto … pt-4`, el mismo ritmo que
  `/estudiante/reservas`, y suma «Cancelar sesión» (borde `error`).
- **feat(ui):** el estudiante ve «Cancelada por el tutor: {motivo}» en el bloque de
  cerradas.
- **fix(ui):** `/admin/pagos` ordena **Aprobar → Rechazar → comprobante**, alineados
  en una fila; el comprobante deja de ser un botón con texto y pasa a **badge circular
  gris** de solo icono (`rounded-full bg-surface-container-high`, `aria-label`).
- **test(api):** 7 casos de `CancelByTutorAsync` (inexistente, ajeno, motivo corto,
  terminal, reembolso íntegro, pendiente sin reembolso, vencida). **518/518**.
- Validado: `dotnet build` 0/0 · `dotnet test` 518/518 · `tsc` limpio · lint 0 errores
  · `next build` OK.

## v0.39.0 — 2026-12-10

- **fix(pizarra):** «al guardar la pizarra se desconecta». **No era la red.** Al
  guardar, `FinalizeAsync` marca la sala como `closed` y las reglas de RTDB empiezan a
  rechazar escrituras (`status == 'open'`); el lienzo seguía activo, así que el
  siguiente trazo devolvía `PERMISSION_DENIED` y un `catch` único lo traducía como «se
  perdió la conexión» — mensaje falso, porque la sesión ya estaba guardada.
  Ahora `describeSendError` distingue permiso de transporte, el lienzo pasa a solo
  lectura (`readOnly`) y aparece **«Reabrir pizarra»**: reabrir es volver a llamar a
  `createWhiteboardRoom`, que reescribe el grant como `open` y ya era idempotente.
  **GOTCHA-084.**
- **feat(pizarra):** la pizarra guardada se puede **ver y descargar** desde el
  historial de sesiones. `GET /api/whiteboard/sessions/{reservationId}` →
  `WhiteboardSessionDetailDto` (metadatos + `Events[]`). Participante o **404**
  (GOTCHA-034); sin cierre guardado → 404 `WHITEBOARD_SESSION_NOT_SAVED`. **No**
  reutiliza `EnsureRoomAsync`: aquel *reabre* la sala, que es lo contrario.
- **feat(web):** `components/whiteboard/{whiteboard-session-button,whiteboard-dialog,
  whiteboard-preview}.tsx`. La vista previa pinta con `buildScene` + `renderScene`
  —el mismo motor del lienzo, cero duplicación— y descarga **PNG** con `toBlob` a 2×
  DPR. Entradas en `/estudiante/reservas` y `/tutor/sesiones` para sesiones
  `Completed`; van **fuera** de `JoinSession` porque esa tarjeta solo se pinta con
  `meetLink` y con Calendar deshabilitado casi nunca existe.
- **fix(api):** el log persistido se releía con el `JsonSerializer` por defecto, que es
  *case-sensitive*: el JSON está en camelCase, así que **todos los campos volvían
  `null` sin lanzar excepción** y la vista previa habría salido vacía. Ahora usa
  `JsonSerializerDefaults.Web`. Lo detectó el test, no el build.
- **test(api):** 5 casos de `GetStoredAsync`: estudiante, tutor, tercero (404 sin
  tocar la tabla), sesión sin guardar y JSON corrupto (devuelve la sesión sin eventos,
  no revienta).
- Validado: `dotnet test` **511/511** (8 omitidos) · `tsc` limpio · lint 0 errores
  (8 warnings previos) · `next build` OK.

## v0.38.1 — 2026-12-09

- **fix(pizarra):** el lienzo **acoplado al alto de la ventana de Meet**, sin scroll.
  Cuatro causas encadenadas: (1) el layout de `/meet` usaba `min-h-dvh`, que crece con
  el contenido en vez de ceñirse al marco del iframe; (2) los contenedores flex no
  tenían `min-h-0`, así que la zona del lienzo no podía encoger y empujaba la página;
  (3) el `<canvas>` era inline y su hueco de línea (~4 px) bastaba para desbordar;
  (4) la barra de herramientas no cedía espacio en ventanas estrechas.
  Ahora: `h-dvh overflow-hidden` en el layout, `min-h-0` en cada eslabón, canvas
  `absolute inset-0 block` y barra más compacta con breakpoints `sm:`. El panel
  lateral conserva scroll **interno** (`overflow-y-auto`) para no recortar contenido.
- Validado: `tsc` limpio · lint 0 errores (8 warnings previos) · `next build` OK.

## v0.38.0 — 2026-12-09

- **feat(pizarra):** **modelo de escena** (`web/lib/whiteboard-scene.ts`). El canvas
  pintaba de forma incremental (cada trozo una vez, anotado en un `Set`), lo que hacía
  imposibles la goma, deshacer y el repintado al redimensionar. Ahora
  `buildScene(chunks)` pliega el log en objetos con flag `hidden` y el canvas es una
  **proyección** de esa escena. Goma y deshacer son operaciones **aditivas**
  (`hide`/`show`), así que convergen entre participantes sin estado mutable compartido.
- **fix(pizarra):** el lienzo **se acopla al tamaño del contenedor**. Tenía
  `width={1600} height={900}` fijos y el CSS lo estiraba, así que cualquier ventana
  que no fuera 16:9 deformaba el trazo. Ahora `ResizeObserver` + *backing store* a
  `tamaño CSS × devicePixelRatio` con `setTransform`, que además deja el trazo nítido
  en pantallas retina.
- **feat(pizarra):** goma colaborativa (borra también lo del otro participante),
  deshacer/rehacer sobre los trazos propios, 6 colores, grosor 1-20 y opacidad
  10-100 %. Fondo de puntos en CSS (`radial-gradient`), fuera del bitmap.
- **feat(pizarra):** el contador pasa de «N evento(s)» a «N trazo(s)» visibles
  descontando los ocultos, que es lo que significa algo para el tutor.
- **fix(pizarra):** `send()` ya **no** enumera campos con whitelist: con la lista
  cerrada, `opacity` y `targetIds` se descartaban en silencio y el otro participante
  recibía eventos incompletos.
- **fix(pizarra):** un toque sin arrastre no se enviaba (el primer punto quedaba fuera
  de la cola de volcado): se veía en local pero nunca llegaba al par ni al log.
- **fix(pizarra):** el trazo en curso se pinta en una segunda capa con `drawStrokes`;
  llamar dos veces a `renderScene` borraba la escena confirmada.
- **test(api):** `hide`/`show`/`clear` pasan `ValidateEvents` y solo `stroke` cuenta
  para `StrokeCount`. Blindaje por si se endurece `type` a un enum cerrado.
- **Sin cambios en `api/` ni en las reglas de RTDB**: el `.validate` no restringe
  campos extra, así que los tipos nuevos pasan sin redesplegar `firebase/`.
- Validado: `dotnet test` **506/506** (8 omitidos) · `tsc` limpio · lint 0 errores
  (8 warnings previos) · `next build` OK.

## v0.37.1 — 2026-12-09

- **fix(pizarra):** el lienzo se abría pero **no se podía dibujar**, sin ningún error
  en pantalla ni en consola. Causa: `main-stage` leía `getAuth().currentUser?.uid`
  **de forma síncrona al montar el marco**, y el SDK aún no había restaurado la sesión
  persistida (IndexedDB, asíncrono) → `uid` quedaba `null` para siempre; `send()`
  empezaba con `if (!db || !room || !uid) return;` y descartaba cada trazo **en
  silencio**. La suscripción `onChildAdded` sí funcionaba (por eso no había error de
  reglas): el único dato obsoleto era el `uid` capturado. **GOTCHA-080.**
- **feat(firebase):** `waitForFirebaseUid(timeoutMs)` espera la **primera emisión** de
  `onAuthStateChanged`; sustituye a `currentFirebaseUid()` (eliminado: era el origen
  del bug). Sin sesión tras 4 s, el main stage muestra un error accionable en lugar de
  un lienzo inerte.
- **fix(pizarra):** `useWhiteboard.send` devuelve `boolean` y **publica** el motivo
  cuando no puede escribir, en vez de retornar en silencio.
- **feat(pizarra):** pintado **local optimista** en el canvas: el trazo aparece
  mientras se mueve el puntero y no al llegar el eco del transporte (~100 ms). Un
  fallo de sincronización deja de parecer «no puedo dibujar». El registro `painted`
  ahora tiene cota (`MAX_PAINTED`), porque crecía sin límite en sesiones largas.
- Validado: `tsc` limpio · `lint` 0 errores (8 warnings previos) · `next build` OK.
- **Pendiente de confirmar en producción**: que el segundo participante vea el trazo.

## v0.37.0 — 2026-12-09

- **feat(pizarra):** **purga de salas vencidas**, el ítem 1.8 del plan que faltaba.
  `POST /api/whiteboard/maintenance/purge` + cron diario en `api/vercel.json`
  (`0 4 * * *`). Sin esto cada sesión deja cientos de miles de puntos y el nodo crece
  indefinidamente (~4 MB/h contra 1 GB gratuito = 2-3 meses de margen).
  `IWhiteboardRoomStore.PurgeExpiredAsync` lee los *grants* en **una** pasada y borra
  grant + contenido **solo** si `expiresAt` venció: nunca al cerrar, porque reabrir
  una sala guardada debe conservar el lienzo. Un grant sin `expiresAt` o sin
  `reservationId` se conserva (basura antes que borrar una sala viva). El grant se
  borra **primero**: al revés quedaría una sala «abierta» apuntando a un nodo vacío.
- **feat(seguridad):** la purga se autentica con `CRON_SECRET` (Vercel lo inyecta y
  envía `Authorization: Bearer` por su cuenta) comparado en **tiempo constante**. Si
  la variable falta, el endpoint responde **404** — apagado, no abierto: un despliegue
  sin el secreto no expone un borrado masivo.
- **feat(sesiones):** la tarjeta de la sesión avisa de que existe pizarra
  («Actividades → Tus complementos → TutHoras») cuando la ventana de la pizarra está
  abierta. Un add-on de Meet no se abre por URL y se instala por cuenta: sin esta nota
  nadie descubre que la sesión tiene pizarra. Usa `whiteboardWindow` (no `joinWindow`)
  y se oculta cuando la reserva no está `Confirmed` o está fuera de ventana.
- **feat(diagnóstico):** `GET /api/whiteboard/diagnostics` comprueba **dos** cadenas
  independientes: el transporte (RTDB) y la tabla `whiteboard_sessions`. Devuelve
  `persistence: "TABLE_MISSING"` cuando falta la migración — un estado que antes solo
  se descubría al fallar «Guardar pizarra» con un 500 opaco, porque dibujar seguía
  funcionando perfectamente. Nuevo `IWhiteboardSessionRepository.IsAvailableAsync`.
  **GOTCHA-079.**
- **chore(infra):** `firebase/deploy-rules.mjs` despliega las reglas de RTDB **sin
  Firebase CLI** (JWT RS256 con la service account del API + `PUT` a
  `/.settings/rules.json`), relee lo aplicado y compara. `--dry-run` muestra las
  reglas activas y el diff. Verificado: las reglas de producción ya coinciden con
  `database.rules.json`.
- **docs:** `docs/plans/2026-12-09-pizarra-meet/summary.md`, ADR-026 y ADR-027,
  `SECRETS.md` (`CRON_SECRET`).
- Validado: `dotnet test` **505/505** (8 omitidos) · `tsc` limpio · lint 0 errores ·
  `next build` 38 rutas · reglas de RTDB verificadas contra producción.
- Pendiente: Fase 3 (prueba con 2 participantes en una reunión real).

## v0.36.1 — 2026-12-09

## v0.36.1 — 2026-12-09

- **fix(api):** el 400 de `POST /api/whiteboard/rooms` tenía **dos** causas, no una.
  (1) El DTO seguía siendo un **record posicional**: System.Text.Json no enlaza por
  nombre y trata el objeto JSON entero como el valor del parámetro. Pasa a `sealed class`
  con `{ get; init; }`. (2) El identificador estaba tipado `Guid?`, pero el `roomId` que
  emite **este mismo API** es `ToString("N")` (sin guiones) y el convertidor de `Guid` de
  System.Text.Json **solo acepta `"D"`**. Ahora ambos alias son `string?` y se normalizan
  con `Guid.TryParse` (`D`/`N`/`B`/`P`), rechazando `Guid.Empty`. La causa (2) habría
  roto la apertura **desde el escenario principal** en el deploy siguiente, así que se
  corrigió antes de que apareciera en producción. **GOTCHA-078 rev. 2.**
- **fix(api):** `InvalidModelStateResponseFactory` en `Program.cs` para que el 400 por
  fallo de enlace respete el contrato `{ error }` del repo en lugar de devolver
  `ProblemDetails`.
- **test(api):** `WhiteboardRequestBindingTests` (9 casos). Los tests de controller y
  servicio **no** cubren el *model binding* —construyen el DTO ya materializado y se
  saltan System.Text.Json—, que es justo donde vivía el bug. Cubre los 4 formatos de
  GUID, ambos alias, cuerpo vacío, texto no-GUID, `Guid.Empty` y campo desconocido.
- Validado: `dotnet build` 0/0 · `dotnet test` **500/500** (8 omitidos) · `tsc` limpio ·
  lint 0 errores (8 warnings previos).
- Pendiente: `firebase deploy --only database`, migración en dev y la prueba real
  de dibujo entre dos participantes.

## v0.36.0 — 2026-12-09

- **feat(pizarra):** Fases 1 y 2 del add-on de Meet. Backend: `WhiteboardRoomService`
  (apertura con *grant* e ingreso por reserva `Confirmed`; `finalize` idempotente con
  `seq` monótono y tope de 4 MB), `WhiteboardController`, cliente RTDB sin NuGet nuevo,
  tabla `whiteboard_sessions` (log en `jsonb`) y reglas de RTDB versionadas en
  `firebase/`. Frontend: `use-whiteboard` (transporte), `whiteboard-canvas`,
  `main-stage` y `side-panel` (login Google + lista de sesiones en ventana +
  `startActivity`).
- **fix(lint):** `setState` síncrono en efecto (GOTCHA-008/069) en `main-stage` y
  `side-panel`. La rama sin configuración se resuelve en el estado inicial
  (`useState(() => …)`) y el bootstrap del panel encadena dentro de una IIFE async
  con guard `useRef`, en vez de saltar entre estados intermedios desde el efecto.
- **fix(api):** el build local exige `NEXT_PUBLIC_API_URL` no-localhost porque
  `prebuild` corre `check-env.mjs` en un proceso aparte que no lee `.env.local`.
- **fix(pizarra):** el panel no listaba sesiones aunque estuvieran en ventana. Usaba
  `joinWindow`, que exige `meetLink` y devuelve `unavailable` cuando falta (con Google
  Calendar deshabilitado, siempre). Nuevo `whiteboardWindow` en `web/lib/sessions.ts`
  (15 min antes / 2 h después, sin mirar el enlace) y el panel consulta las reservas
  del estudiante **y** del tutor, ignorando en silencio la que responda 403.
  **GOTCHA-072.**
- **fix(pizarra):** `POST /api/whiteboard/rooms` devolvía 422 si el **otro** participe
  no tenía Google vinculado (los tutores del seed no tienen `UserId`). Ahora el
  solicitante siempre entra y los fallos del transporte devuelven **503** en vez de un
  500 opaco. **GOTCHA-073.**
- **fix(pizarra):** `503 WHITEBOARD_STORE_UNAVAILABLE` con el arranque aparentemente
  correcto. **Causa raíz:** el JWT de service account pedía un solo scope
  (`firebase.database`) cuando la REST de RTDB exige **dos** (`firebase.database` +
  `userinfo.email`), y le faltaba el claim `iat`. El canje devolvía un token sin permiso
  y el `PUT` respondía 401. Se añade además `GET /api/whiteboard/diagnostics` (Admin)
  que distingue `NO_CONFIG` / `KEY_NOT_PEM` / `OAUTH_REJECTED` / `WRITE_REJECTED`, y
  `NormalizePrivateKey` repara los `\n` doblemente escapados. **GOTCHA-074 y
  GOTCHA-075.** 491/491 tests.
- **fix(meet):** `POST /api/whiteboard/rooms` devolvía **400 vacío** cuando el body no
  enlazaba (`[ApiController]` corta antes del action y no devuelve detalle). El DTO pasa
  a dos alias opcionales (`ReservationId?`, `RoomId?` + `ResolveId()`), se comprueba
  `ModelState` con `{ error, details[] }` y un identificador ausente responde **422** con
  código en vez de 400 mudo. **GOTCHA-078.** 491/491 tests.
- **fix(meet):** `mainStageUrl` se construía con `NEXT_PUBLIC_SITE_URL`, y el SDK exige
  que su origen coincida **exactamente** con `addOnOrigins` del manifest. Ahora se
  deriva de `window.location.origin` (el frame ya está incrustado, así que su origen es
  necesariamente uno de los permitidos). **GOTCHA-077.**
- **fix(pizarra):** `createAddonSession` se llamaba dos veces (al montar y al lanzar la
  actividad) y el SDK solo admite una sesión por frame. Nuevo `web/lib/meet-addon.ts`
  que memoiza la promesa (`getAddonSession`, `getSidePanelClient`,
  `getMainStageClient`), lo que también cubre la doble ejecución de efectos de React en
  modo estricto. **GOTCHA-076.**
- Validado: `dotnet build` 0/0 · `dotnet test` **491/491** (8 omitidos) ·
  `tsc` limpio · lint 0 errores (8 warnings previos) · `next build` con
  `/meet/mainstage` y `/meet/sidepanel`.
- Arranque verificado: `[auralearn] Pizarra realtime en
  https://tuthoras-default-rtdb.firebaseio.com (proyecto tuthoras)`.
- Pendiente: `firebase deploy --only database`, migración en dev y la prueba real
  de dibujo entre dos participantes.

## v0.35.0 — 2026-12-09

- **feat(meet):** andamiaje del add-on de Google Meet (pizarra colaborativa). Solo
  **Fase 0** del plan `2026-12-09-pizarra-meet`: rutas nuevas `/meet` (layout sin
  chrome, `noindex`), `/meet/sidepanel` (wrapper server) y
  `components/meet/side-panel.tsx` (`"use client"`), que crea la sesión del SDK y
  muestra el estado. Sin canvas, sin RTDB y sin `startActivity` todavía.
- **feat(seguridad):** `next.config.ts` deja de emitir `X-Frame-Options` en `/meet`
  para que Meet pueda incrustarlo: la regla general pasa a
  `source: "/((?!meet).*)"` y el add-on recibe su propia regla con
  `Content-Security-Policy: frame-ancestors 'self' https://meet.google.com`
  **enforzada**. El resto del sitio conserva `DENY` y la CSP `Report-Only`.
  Verificado con `curl` en `/meet`, `/meet/sidepanel`, `/`, `/tutores` y `/robots.txt`.
- **chore(deps):** `@googleworkspace/meet-addons@1.2.0` (SDK oficial, solo cliente).
- **feat(env):** `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER` (Project **Number**) leída
  solo por `lib/env.ts`; **opcional** en `check-env.mjs` para no romper `web-ci.yml`.
  `getMeetAddonProjectNumber()` devuelve `null` si falta o no es numérica.
- **fix(robots):** `/meet` y `/meet/` fuera del índice.
- Validado: `npm run lint` 0 errores (8 warnings previos) · `tsc` limpio · build
  **37 rutas** (`/meet/sidepanel` nueva) · cabeceras verificadas con `curl` en
  servidor compilado.
- **GOTCHA-070** (el Proxy no borra cabeceras de `next.config.ts`) y **GOTCHA-071**
  (`/meet/:path*` no coincide en `headers()` con path-to-regexp 8).
- **Validado dentro de Google Meet** (2026-12-09): el panel lateral mostró
  «Add-on cargado correctamente · Marco: SIDE_PANEL · Proyecto 537291541236».
- **feat(api, pizarra Fase 1):** `IWhiteboardRoomStore` +
  `FirebaseRealtimeDatabaseClient` (JWT RS256 de service account → access token
  cacheado 55 min → `PUT` REST; **sin NuGet nuevo**, patrón de
  `VercelBlobFileStorage`), `WhiteboardRoomService` (apertura con *grant* e ingreso
  por reserva `Confirmed`; `finalize` idempotente con `seq` monótono y tope de 4 MB),
  `WhiteboardController` (`POST/GET /api/whiteboard/rooms`, `POST …/finalize`; no
  partícipe → 404), entidad `WhiteboardSession` (log en `jsonb`, una fila por sala),
  `firebase/database.rules.json` + `firebase/firebase.json` versionados.
- **db:** migración `20261209092125_AddWhiteboardSessions` con `// ROLLBACK MANUAL`;
  se descartaron las 24 `UpdateData` sobre `tutors` del scaffolding (drift, ADR-012).
- **docs:** `docs/plans/2026-12-09-pizarra-meet/deploy.md` (manifest exacto, pasos de
  Google Cloud, service account y solución de problemas).
- Validado: `dotnet build` limpio · `dotnet test` **489/489** (8 omitidos; +27 nuevos:
  `WhiteboardRoomServiceTests`, `FirebaseRealtimeDatabaseClientTests`).
- Pendiente: service account en Vercel, `firebase deploy --only database` y el canvas
  (Fase 2).
- Pendiente: definir la variable en Vercel, crear el deployment en Google Cloud
  (Marketplace SDK + Workspace add-ons API) e instalar el add-on para probar el
  panel dentro de una reunión.

## v0.34.0 — 2026-12-08

- **feat(buscador):** el hero de la portada envía `query` y `availability` a
  `/tutores`; el directorio los parsea en el servidor (`lib/tutores/search-params.ts`)
  y reescribe la URL al filtrar. `Hoy mismo` → `Hoy`. Select «Nivel» eliminado
  (GOTCHA-053: no existe en `Tutor`); el DTO/JSON del CMS lo conservan.
- **feat(perfil):** fuera badge «En Línea», «99.4 % asistencia», «<15 min
  respuesta», «12 Años de Cátedra» y la tarjeta «¿Requieres un horario especial?».
  Metodología configurable (título + 3 pasos `Título|Descripción` en `text[]`) con
  interruptor de ocultar; reseñas ocultables. Zona horaria real bajo
  «3. Horarios Disponibles» (`timeZoneLabelOf`). `TutorDto` gana `TimeZoneId`,
  `ApproachTitle`, `ApproachItems`, `ApproachHidden`, `ReviewsHidden` como `init`.
- **feat(checkout):** foto real del tutor, contador `mm:ss` con tick de 1 s y
  `role="timer"`, teléfono emisor a 8 dígitos con `+506`. `reservations.topics` +
  `PUT /api/reservations/{id}/topics`: el alumno escribe los temas y el tutor los
  ve en `/tutor/sesiones` con la materia.
- **feat(sinpe):** tabla singleton `sinpe_account` (`receptor_phone`,
  `receptor_name`, `payment_reason`) editable en `/admin/sinpe`; `GET
  /api/sinpe-account` anónimo + `PUT /api/admin/sinpe-account`. `PaymentInfoDto`
  publica titular y motivo; se eliminó el `?? "88888888"`. El fail-fast de
  `Sinpe__ReceptorPhone` sigue vigente como seed/fallback.
- **db:** migración `20261209053819_AddProfileCustomizationAndSinpeAccount`
  (`approach_*`, `reviews_hidden`, `topics`, `sinpe_account`) con
  `// ROLLBACK MANUAL`.
- Validado: `dotnet test` **462/462** (8 omitidos) · web lint 0 errores (8
  warnings previos), `tsc` limpio, build **36 rutas** (`/admin/sinpe` nueva,
  `/tutores` pasa a `ƒ`).
- Pendiente app Flutter: `checkout_screen.dart` sigue con `88888888` y
  `AURALEARN-TUTORIA`; no edita metodología ni muestra temas.

## v0.33.3 — 2026-12-08

- **docs(manual):** maquetación del índice y de las cabeceras de capítulo.
  - **Subsecciones indentadas**: `.toc-list .toc-h3 { margin-left: 14mm }`.
    El selector incluye `.toc-list` porque `.toc-list li { margin: 0 … }` anulaba
    el margen por especificidad: capítulos a 0 y subsecciones a 53 px.
  - **Número al final con puntos guía**: nuevo `span.toc-leader` (cadena larga
    recortada con `overflow: hidden`). El `li::after` con `border-bottom: dotted`
    dibujaba una línea continua, no puntos, y dejaba el número pegado al título.
    **GOTCHA-065.**
  - **Marca y título en línea**: `h2 { display: flex; align-items: baseline }`
    con la marca en `::before` como flex item. Con `display: block` la marca
    ocupaba un renglón propio y el título caía debajo.
  - Tres `SyntaxError` por backticks en comentarios CSS dentro del template
    literal: **GOTCHA-063 confirmado** (ahora 4 veces).
- Validado: 51/51 títulos con página · 46 páginas · 0 en blanco · 3.4 MB ·
  capítulos a 0 px y subsecciones a 53 px · `web/` lint + `tsc` limpios.

## v0.33.2 — 2026-12-08

- **docs(manual):** el PDF pasa de 49 a **46 páginas** con índice **numerado** y
  sin páginas en blanco. `web/`, `api/` y `app/` siguen intactos.
  - **Índice con números de página reales** (dos pasadas): `pdfjs-dist` lee en qué
    página cayó cada título y se reimprime. La página se localiza por un
    **marcador ASCII invisible** (`[[n]]`, blanco 5 pt) inyectado junto al `h2`/`h3`:
    buscar por texto fallaba con ligaduras («per fi l», «califi car») y dejaba
    6 títulos sin número.
  - **`scripts/lib/slices.mjs`**: parte las capturas que exceden la caja A4
    (182 × 245 mm) en tramos con 24 px de solape. Antes, `figure img { width:100% }`
    con `break-inside: avoid` empujaba la imagen entera a la página siguiente y
    dejaba huecos de media página. Hoy se parten 5 capturas (11 figuras).
  - **`scripts/lib/brand.mjs`**: deriva el monograma **sin fondo** desde
    `design/brand/tuthoras-icon.png` con la misma técnica de `generate-icons.mjs`
    (flood fill + alpha fraccional + des-premultiplicado). El arte original traía
    lienzo `#eeedf6` y el PDF imprimía un cuadrado claro alrededor del squircle.
  - **Contenido ampliado**: capítulo «Recorridos completos» (reservar y pagar, y
    publicar perfil hasta cobrar), «Preguntas de facturación», apéndice «Mapa de
    pantallas» (ruta ↔ rol ↔ captura), tablas de desenlace de la ventana de pago,
    ejemplo numérico de comisión (₡20 000 → ₡18 000) y tabla de casos de cancelación.
- Patrones nuevos: **GOTCHA-061** (texto invisible en el PDF: `opacity:0` no se
  pinta), **GOTCHA-062** (`<hr>` y párrafos sueltos generan páginas en blanco con
  `page-break-before`), **GOTCHA-063** (backticks dentro de un template literal de
  CSS rompen el script).
- Validado: **51/51** títulos con página · 0 páginas en blanco (47 → 46) · figura
  máxima 172 mm (límite 200) · 3.4 MB · `web/` lint 0 errores + `tsc` limpio.

## v0.33.1 — 2026-12-08

- **docs(manual):** manual de usuario de la web publicada: `docs/manual/manual.md`
  (13 capítulos), **28 capturas** reales y **PDF de 49 páginas**. Sin cambios en
  `web/`, `api/` ni `app/`.
  - Motor propio en paquete npm aislado (`playwright` + `marked` + `sharp`):
    perfil persistente `.auth/<grupo>`, redacción de PII y `page.pdf()`.
    **`web/package.json` sin tocar**, así que el gate del frontend no aplica.
  - Copy verificado contra `web/app/ayuda/page.tsx`, `landing-defaults.json`,
    `.ai/GLOSSARY.md` y `BookingRulesDefaults` (12 h, 60 min, 60 min, 14 días,
    10 %). Única ruta sin captura: `/checkout/<id>` (sin reservas en la cuenta).
- Patrones nuevos: **GOTCHA-058** (Google rechaza navegadores de Playwright),
  **GOTCHA-059** (roles del JWT `Estudiante`/`Tutor`/`Admin`), **GOTCHA-060**
  (la portada publicada no tiene todos los `id` de `web/`; `/panel` redirige).
- Validado: `node --check` de los 3 scripts · HTML `28 figuras / 28 pies / 0
  faltantes / 41 entradas de índice` · PDF 3.3 MB con portada e índice.

## v0.33.0 — 2026-12-08

- **feat(web):** la marca de `/login` y `/registro` sale de `landing_settings`
  (`chrome.nav`), igual que el header, en lugar del monograma «T» hardcodeado.
  - **Nuevo `components/landing/brand-logo.tsx`** (`BrandLogo`, sin hooks, sirve
    en server y client) con `size` `sm` (32 px) y `lg` (56 px, apilado).
    Reemplaza **cuatro** copias del markup: header (se borra su `Logo` privado),
    footer, login y registro. Sin cambios visuales en header/footer.
  - **`/login` sin formulario de correo/contraseña:** Google es el único acceso
    de la UI; `loginUser`/`useAuth.login`/`LoginPayload` **se conservan** como
    contrato del API. `opengraph-image.tsx` pasa a `async` + `getLandingContent()`.
- Testing gate: lint 0 errores (8 warnings previos) · `tsc --noEmit` limpio ·
  `build` 35 rutas · `/login` y `/registro?redirect=/tutores` con «T · TutHoras».

> v0.31.0 y anteriores en `.ai/archive/version-changes-historico.md`.
