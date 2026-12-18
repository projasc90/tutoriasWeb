---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla
> compacta.

## Sprint actual — Checkout SINPE, multi-institución y mínimo ₡7.000 (0.49.0 → 0.49.1)

**Periodo:** 2026-12-16/18 · plan `docs/plans/2026-12-16-checkout-instituciones-minimo/`

### 0.49.1 (2026-12-18)
- **Fix de consumo Vercel:** el directorio usaba `router.replace` por cada tecla del buscador
  → petición RSC + Function por cambio. Ahora `window.history.replaceState` (GOTCHA-093).
- `/tutores/[id]`: `cache()` de React deduplica `fetchTutor` entre metadata y página.
- `api/vercel.json` solo tiene 1 cron diario (`purge` de pizarra, 04:00 UTC).

### Qué motivó el cambio
Cuatro peticiones: renombrar el teléfono del emisor en el checkout (y hacer opcional el
número de comprobante), permitir varios centros educativos por tutor, cambiar el título del
filtro de institución y subir el mínimo de precio de ₡0 a ₡7.000.

### Decisiones cerradas (no reabrir)
- **Multi-institución solo web**: `Tutor.Institutions` (`text[]`, 1-5, sin duplicados) y
  `InstitutionList` como única regla. Los DTOs conservan `Institution` (primera) y añaden
  `Institutions` (`init`); si llega la lista tiene prioridad sobre el campo heredado.
- **El comprobante sin número no participa en la idempotencia**: `ConfirmationNumber`
  nullable en DTOs; la unicidad solo se consulta si viene número.
- **₡7.000 es el piso del filtro y la tarifa mínima del tutor**: `CatalogsJson.PriceMinFloorCrc`;
  `CatalogsService` eleva filas guardadas con 0 a 7000; validadores del alta/perfil/Admin a 7000.
- **El filtro de institución conserva el parámetro `institution`** y la opción «Todas»; solo
  cambia el título («¿De dónde prefieres que el tutor sea egresado?»).
- App Flutter: solo se alineó el mínimo de tarifa/catálogo; no cambia el contrato.

### Trampas encontradas
- La migración scaffoldada de EF propone `DropColumn university` **antes** de `AddColumn
  institutions` y sin backfill (pérdida de datos): se reescribió a mano
  (add + `UPDATE … ARRAY[university]` + drop índice/columna) y se limpiaron los `UpdateData`.
- El `sed` en tests cambió `Institution = "X"` a `Institutions = ["X"]`, pero quedaron
  aserciones con `Institution` heredado y un constructor de `Slot` con `Institution = _tutor.Institution`
  que había que migrar a mano.

### Siguiente
Probar en navegador el checkout sin número de comprobante y el multiselect; valorar
multi-institución en Flutter.

## Sprint anterior — Perfil del estudiante, calificación real y CI (0.48.0)

**Periodo:** 2026-12-14 · plan `docs/plans/2026-12-14-perfil-rating-ci/`

### Qué motivó el cambio
Cuatro peticiones: icono `%` del checkout demasiado grande, página de perfil del estudiante,
el *Type-check* de `web-ci` fallaba siempre, y el badge «4.98 / 5.0» de la portada era texto
inventado del CMS.

### Decisiones cerradas (no reabrir)
- **Perfil solo web**: la app Flutter queda como follow-up.
- **`users.phone` es contacto del usuario**; `tutors.phone` sigue siendo el cobro SINPE. Se
  normaliza con `TutorPhone` (8 dígitos CR). `PATCH /api/auth/me`: `null` = no tocar,
  `""` = borrar; sin campos ⇒ 422.
- **La calificación del hero es derivada**: `GET /api/landing/rating` = AVG(2 dec) + COUNT de
  `reviews`. Se quitaron `ratingValue`/`ratingCaption` del CMS; solo queda `showRating`
  (`WithBlanks` → true). **0 reseñas ⇒ badge oculto.**
- **CI**: `type-check` = `next typegen && tsc --noEmit`; no versionar `next-env.d.ts`.
- **Icono `%`**: `text-[11px]` (tamaño real de `text-label-sm`), no `size-4`.

### Trampas encontradas
- El scaffolder de EF volvió a meter los 12 `UpdateData` de `tutors` (GOTCHA-025): se
  limpiaron a mano en `AddUserPhone`.
- `GET /api/landing` sin fila en BD devuelve `LandingContentJson.Defaults` **sin** pasar por
  `WithBlanks`: los flags salen `null` y los resuelve el frontend con `?? true`.
- Sin `next typegen`, `tsc` falla en un checkout limpio por `LayoutProps<"/">` (GOTCHA-091).

### Siguiente
Probar en navegador `/estudiante/perfil` y el toggle del hero; replicar perfil en Flutter.

## Sprint anterior — Teléfono SINPE del tutor (0.47.0)

**Periodo:** 2026-12-13 · plan `docs/plans/2026-12-13-tutor-contact-phone/`

### Qué motivó el cambio
El giro de la liquidación se hacía copiando el número a mano en cada pago, y el estudiante no
tenía forma de contactar al docente de una sesión pagada.

### Decisiones cerradas (no reabrir)
- **Obligatorio** en el alta y en el guardado del perfil; **8 dígitos CR** normalizados por
  `TutorPhone` (acepta guiones, espacios y `+506`).
- **Una sola implementación** de la regla: `TutorPhone.Normalize`/`IsValid` la usan los dos
  validadores y los servicios.
- **El filtrado por estado va en el servidor**: `ToDto` anula `TutorPhone` salvo que la reserva
  esté `Confirmed`/`Completed`; el catálogo público no lo expone en absoluto.
- `tutor_payout_batches.phone` mantiene su significado (comprobante del giro); ahora solo se
  **precarga** desde el perfil.

### Trampas encontradas
- `multi_replace_string_in_file` con un `oldString` que terminaba en `>` de una etiqueta JSX
  abierta borró el `<div className="relative">` de `profile-form.tsx`: el `tsc` **sí** lo detecta
  (JSX mal cerrado), así que basta con correr el gate antes de seguir.
- Los `PUT` inválidos de estos controllers responden **400**, no 422: al probar con `curl` no
  confundirlo con un fallo de ruta.

### Siguiente
Avisar a los tutores existentes (su perfil pedirá el número la próxima vez que guarden) y valorar
si el Admin debe poder corregirlo desde `/admin/tutores`.

## Sprint anterior — Contenido legal editable y logout a la portada (0.46.0)

**Periodo:** 2026-12-13 · plan `docs/plans/2026-12-13-contenido-editable/`

### Qué motivó el cambio
Tres peticiones: iconos de contacto en el CMS, que el logout lleve siempre a la portada, y que
términos/privacidad/ayuda se administren desde el panel en lugar de vivir en el JSX.

### Decisiones cerradas (no reabrir)
- **Sin tabla nueva**: `legal.{terms,privacy}` y `help` son nodos del documento de landing
  (mismo precedente que `postular`), con `WithBlanks` como compatibilidad hacia atrás.
- **Fecha legal por página**: el servidor la sella y solo la avanza si el JSON de esa página
  cambió; el cliente nunca la envía. Editar el hero no mueve la fecha de los términos.
- **Logout sin pasar por `anonymous`**: `location.replace("/")` evita la carrera con las 10
  guardas de rol que redirigen a `/login`. Las guardas se quedan (cubren sesión expirada).
- **Una sección legal puede ser solo lista** (p. ej. «Qué datos tratamos»): se exige párrafo
  **o** viñetas, no ambas.

### Trampas encontradas
- `dotnet run --no-build` sirve el binario viejo si solo se recompiló el proyecto de tests: el
  `GET /api/landing` devolvía `legal: null` hasta recompilar la solución. Y un `next dev` ya
  escuchando hace que el nuevo **no arranque**: el HTML sale del caché ISR viejo y la medición
  miente. Antes de medir, comprobar los puertos.
- **Fecha de solo-día en `00:00Z` retrocede un día** al formatearla en hora CR («5 de
  diciembre»). Las fechas escritas a mano en el seed van a `06:00Z` (medianoche CR).
- El `StringListField` no admitía `multiline`/`maxLength`: se extendió para párrafos legales.
- `ItemList<T>` no sirve para listas de `string` (`Partial<string>` no es un `string`).

### Siguiente
Verificar el logout desde las otras dos rutas de rol y aplicar los iconos de contacto en la
portada real.

## Sprint anterior — Cargo de servicio de la plataforma (0.45.0)

**Periodo:** 2026-12-12 · plan `docs/plans/2026-12-12-platform-service-fee/`

### Qué motivó el cambio
El usuario pidió «una comisión de la plataforma» en las reglas de reserva que **se sume al
pago final** del estudiante. Ojo con el nombre: la **comisión %** que ya existía
(`platform_commission_percent`) hace lo contrario —se le **retiene al tutor**— y no se tocó.

### Decisiones cerradas (no reabrir)
- **Cargo fijo, una vez por compra.** En un bloque se guarda **solo en la primera reserva**
  del grupo (`groupReservations[0].PlatformFeeCrc`) y todos los totales usan
  `Sum(PriceCrc + PlatformFeeCrc)`: así el código que suma filas no necesita casos especiales.
- **Snapshot obligatorio** (`reservations.platform_fee_crc`): sin él, editar la regla
  reescribiría comprobantes pendientes del pasado.
- **Descripción obligatoria con monto** (422 `BOOKING_RULES_INVALID_FEE_DESCRIPTION`) y
  monto `0` normalizado a `null`: «₡0» y «sin definir» son el mismo estado.
- **El cargo no se devuelve** en ninguna cancelación, y **no entra** en `CalculateNetPayout`.
- **Flutter queda desalineado a propósito** (pedido del usuario): `checkout_screen.dart`
  cobra bien (`paymentInfo.amountCrc`), `booking_sheet.dart` aún muestra solo el precio.

### Trampas encontradas
- **ERR-BE-017:** el upsert de fila única enumeraba campos y el `PUT` respondía 200 con
  valores que nunca llegaron a la BD. `CurrentValues.SetValues` elimina la lista; cualquier
  campo nuevo de una fila singleton necesita test de ida y vuelta contra EF real.
- El scaffolder de EF vuelve a meter los **13 `UpdateData` de `tutors`** (drift ADR-012);
  se descartaron igual que en las dos migraciones anteriores.
- El build web exige URL **no localhost**: validar con
  `NEXT_PUBLIC_API_URL=https://api.tuthoras.test npx next build --webpack`.
- `RuleFieldKey = keyof BookingRulesInput` deja de compilar al añadir un campo **de texto**:
  hay que listar solo las reglas numéricas.

### Siguiente
1. Llevar el desglose a Flutter (`booking_sheet.dart` + `checkout_screen.dart`).
2. Probar en local el flujo completo con cargo: reserva suelta, bloque de 2 h y pago con
   monedero (el saldo debe cubrir precio + cargo).

## Sprint anterior — Cancelación del tutor y cola de pagos (0.40.0)

**Periodo:** 2026-12-10 · plan `docs/plans/2026-12-10-tutor-cancel-payment-actions/`

### Qué motivó el cambio
El tutor no tenía **ninguna** forma de cancelar: `PATCH /reservations/{id}/cancel` está
acotado a `Roles = "Estudiante"` y valida `StudentId`. Además el botón «Completar
sesión» quedaba pegado a la card de la sala.

### Decisiones cerradas (no reabrir)
- **Contrato nuevo, no aflojar el del estudiante**: `PATCH {id}/tutor-cancel` con
  `{ reason }` (10–300). Proviedad contra `Slot.Tutor.UserId`.
- **Reembolso íntegro y sin ventana de anticipación** si estaba `Confirmed`: la causa
  es del tutor. Motivo de ledger propio `TutorCancellationRefund = 5`.
- **Una `Confirmed` vencida no se cancela, se completa** (422 `SESSION_ALREADY_ENDED`).
- **`cancellation_reason` nullable = «canceló el estudiante»**: una sola columna
  distingue al autor sin añadir un enum de autor.
- En un bloque se cancela **todo el grupo**, salvo las sesiones ya vencidas (ADR-021).

### Trampas encontradas
- El scaffolder de EF vuelve a proponer los **12 `UpdateData` de `tutors`**
  (`approach_items`/`subjects`): es el drift de ADR-012. Descartarlos siempre, igual
  que en `AddWhiteboardSessions`. Efecto colateral: `migrations
  has-pending-model-changes` responde «Changes…» **aunque** el snapshot sí tenga la
  columna nueva (comprobarlo con `migrations script`, no con ese comando).
- `npm run build` falla en `prebuild` sin `NEXT_PUBLIC_API_URL`: correr
  `node scripts/check-env.mjs --allow-local` y `next build` con URL pública simulada.

### Siguiente
Probar en entorno real: cancelar una `Confirmed` futura (motivo + monedero del
estudiante) y una del bloque; revisar la fila de `/admin/pagos` en móvil.

## Sprint anterior — Add-on de pizarra para Google Meet (0.37.0, fases 0-2)

**Periodo:** 2026-12-09 · plan `docs/plans/2026-12-09-pizarra-meet/`

### Estado al cerrar
Fases 0-2 desplegadas y el add-on ya se muestra correctamente dentro de Meet. Bug 7
corregido: el 400 al abrir la sala tenía **dos** causas —record posicional + `Guid` que
solo acepta formato `"D"` mientras el API emite `"N"`—.

**Reglas de RTDB verificadas en producción** con `firebase/deploy-rules.mjs` (sin
Firebase CLI). La migración la aplica el job `migrate` del CI;
`GET /api/whiteboard/diagnostics` reporta `persistence: "TABLE_MISSING"` si no llegó.

### Lo que sigue
1. **Fase 3**: prueba con dos participantes (trazo cruzado, limpiar, reapertura, cierre
   brusco). Es lo único que falta para dar la pizarra por terminada.
2. **Purga de salas vencidas**: nada borra `whiteboard/{roomId}`; ~4 MB/h de dibujo
   contra 1 GB gratuito = 2-3 meses. Purgar **solo** `expiresAt` vencido, nunca al
   cerrar (reabrir debe conservar el lienzo).

### Qué motivó el cambio
El usuario quiere la pizarra colaborativa **dentro de Google Meet**, no una página
aparte. Se entrega por fases.

### Decisiones cerradas (no reabrir)
- Transporte realtime: **Firebase Realtime Database**. Sin hub SignalR (el
  contenedor de Vercel tiene `maxDuration` de 300 s) y sin Firestore (1 escritura/s
  por documento obliga a trocear los trazos).
- Autorización: ***rules* de RTDB + *grant* escrito por el API**; los participantes
  salen de `User.ExternalSubject` (ya es el UID de Firebase). Sin token de sala.
- El add-on vive en el `web/` de Vercel; Firebase no aloja el frontend.
- Identidad: solo Google, un login en el side panel (side panel y main stage
  comparten partición de storage).
- **Sin fase local**: se prueba contra `https://tuthoras.study`.

### Hecho
- **Fase 0 (web, ✅ probada en Meet):** `next.config.ts` sin `X-Frame-Options` en
  `/meet` (regla general `/((?!meet).*)` + CSP `frame-ancestors` enforzada).
  El panel mostró «SIDE_PANEL · 537291541236».
- **Fase 1 (api):** `FirebaseRealtimeDatabaseClient` (JWT RS256 + REST, sin NuGet
  nuevo), `WhiteboardRoomService`, `WhiteboardController`, `whiteboard_sessions`
  (log en `jsonb`), `firebase/database.rules.json`.
- **Fase 2 (web):** `use-whiteboard` (transporte), `whiteboard-canvas`, `main-stage`
  (no vuelve a loguear) y `side-panel` (login + sesiones en ventana +
  `startActivity`).

### Verificado
`dotnet build` 0/0 · `dotnet test` **489/489** (8 omitidos) · `tsc` limpio · lint 0
errores (8 warnings previos) · build con `/meet/mainstage` y `/meet/sidepanel`.
Arranque: `[auralearn] Pizarra realtime en https://tuthoras-default-rtdb.firebaseio.com`.

### Bloqueos conocidos
- El build local exige `NEXT_PUBLIC_API_URL` no-localhost: `prebuild` no lee
  `.env.local` (usa el entorno de `web-ci.yml`).
- **GOTCHA-070** (el Proxy no borra cabeceras) y **GOTCHA-071** (`/meet/:path*` no
  coincide en `headers()`).
- Las reglas exigen `at` (número) en cada evento; el canvas lo envía y **no** viaja al API.

### Siguiente
`firebase deploy --only database` → `dotnet ef database update` en dev → probar el
trazo entre dos participantes en una reunión real.

## Sprint anterior — Buscador, perfil y checkout honestos (0.34.0)

**Periodo:** 2026-12-08 · plan `docs/plans/2026-12-08-buscador-perfil-checkout/`

### Qué motivó el cambio
Cuatro deudas de honestidad del producto: el buscador del hero no filtraba, el
perfil mostraba métricas inventadas, el checkout enseñaba datos de pago escritos a
mano y los «temas de la sesión» se perdían al no existir columna.

### Hecho
- **Buscador**: `lib/tutores/search-params.ts` (codec + `normalizeAvailability`
  `Hoy mismo → Hoy`). `/tutores/page.tsx` pasa a `async` con
  `searchParams: Promise<…>` y entrega `initialFilters`. El directorio reescribe la
  URL al filtrar (una sola vez, con guard de hidratación). El hero usa `FormData` +
  `router.push` fusionando la query del `submitHref`.
- **Nivel eliminado** del hero: `Tutor` no tiene la columna (GOTCHA-053). El
  validador del CMS acepta 0 `levelOptions`; el DTO/JSON se conservan.
- **Perfil**: `ApproachTitle`/`ApproachItems` (serializados `Título|Descripción` en
  `text[]` como `subjects`), `ApproachHidden`, `ReviewsHidden`. Fuera badge «En
  Línea», 99.4 %, <15 min, «12 Años de Cátedra» y «horario especial».
- **SINPE**: tabla `sinpe_account` (singleton `…0003`) + `SinpeAccountService` +
  `/admin/sinpe`. `ReservationService` gana `ISinpeAccountRepository` y resuelve
  número/titular/motivo con fallback a `SinpeConfig`.
- **Checkout**: foto real, `secondsLeft` con tick de 1 s, emisor 8 dígitos,
  `reservations.topics` con endpoint propio.

### Verificado
`dotnet test` 462/462 (8 omitidos) · migración aplicada en dev · web lint 0 errores
(8 warnings previos) · `tsc` limpio · build **36 rutas** (`/admin/sinpe` nueva;
`/tutores` de `○` a `ƒ`).

### Lecciones
- Añadir una dependencia al ctor de `ReservationService` rompe **5 sitios** de
  tests (`ReservationServiceTests` ×2, `Block`, `Validation` ×2, `Completion` ×2);
  el doble queda centralizado en `TestSinpeAccounts`.
- `setState` en un `useEffect` para re-sincronizar props dispara
  `react-hooks/set-state-in-effect`: usar «adjust state during render» (ver
  `sinpe-account-form.tsx`).
- Leer `searchParams` hace la ruta dinámica: `/tutores` deja de prerenderizarse.

## Sprint anterior — Maquetación del índice y cabeceras del PDF (0.33.3)

**Periodo:** 2026-12-08 · sin plan (tres ajustes de CSS de impresión)

### Qué motivó el cambio
El índice salía plano (misma altura para capítulos y subsecciones), el separador
entre título y página era una línea continua en vez de `......`, y la marca del
capítulo ocupaba un renglón propio con el título debajo.

### Hecho
- **Subsecciones indentadas**: `.toc-list .toc-h3 { margin-left: 14mm }`. El
  selector necesita el contenedor: `.toc-list li { margin: 0 … }` anulaba el
  margen del hijo por especificidad. Ahora `h2` a 0 px y `h3` a 53 px.
- **Puntos guía reales**: nuevo `span.toc-leader` con `flex: 1 1 auto;
  overflow: hidden` y `::before` con una cadena larga de puntos, recortada al
  ancho disponible. Sustituye al `li::after` con `border-bottom: dotted`, que
  dibujaba una línea de 1 px y no puntos.
- **Marca y título en línea**: `h2 { display: flex; align-items: baseline;
  gap: 3.5mm }` y la marca como flex item en `::before`. Con `display: block`
  forzaba salto de línea.
- Sin cambios en `manual.md` ni en las capturas: solo maquetación.

### Verificado
51/51 títulos con página · 46 páginas · 0 en blanco · 3.4 MB · capítulos a 0 px
y subsecciones a 53 px medidos con `getBoundingClientRect` · revisión visual del
índice y de una cabecera · `web/` lint 0 errores + `tsc` limpio.

## Sprint anterior — PDF del manual: índice numerado y sin huecos (0.33.2)

**Periodo:** 2026-12-08 · sin plan (mejora acotada a `docs/manual/`)

### Qué motivó el cambio
El PDF salía con huecos de media página (capturas más altas que la caja A4
empujadas a la página siguiente), sin números en el índice, con el cuadrado claro
del lienzo de marca detrás del logo y con un texto demasiado esquemático.

### Hecho
- **`scripts/lib/slices.mjs`**: `sliceIfTall` parte las capturas con
  `alto/ancho > 1.2` en tramos con 24 px de solape. Se parten 5 capturas
  (`01-portada` en 3, las demás en 2); 11 figuras en total, todas ≤ 172 mm.
- **`scripts/lib/brand.mjs`**: deriva `assets/tuthoras-mark.png` (RGBA) desde
  `design/brand/tuthoras-icon.png` con flood fill + alpha fraccional +
  des-premultiplicado (misma técnica que `web/scripts/generate-icons.mjs`).
- **Índice numerado en dos pasadas**: `pdfjs-dist` mide la página de cada
  encabezado y se reimprime. La localización usa un marcador `[[n]]` en blanco
  5 pt inyectado en el `h2`/`h3`; buscar por texto dejaba 6 títulos sin número.
- **CSS de impresión**: `hr { display: none }`, marca del capítulo como
  `h2::before`, `figure img { max-height: 200mm }`, `tr`/`thead` sin cortes.
  Pasó de 49 a **46 páginas** y de 1 página en blanco a 0.
- **Contenido**: «Recorridos completos» (reservar y pagar; publicar perfil y
  cobrar), «Preguntas de facturación», «Mapa de pantallas» (ruta ↔ rol ↔ captura),
  tablas de desenlace de la ventana de pago y ejemplo numérico de comisión.

### Verificado
`51/51` títulos con página (ninguno en el índice) · 0 páginas en blanco ·
46 páginas, 3.4 MB · `web/` sin tocar (lint 0 errores + `tsc` limpio).

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.34.0 | Buscador con filtros reales, perfil sin datos falsos, SINPE editable | `2026-12-08-buscador-perfil-checkout/` |
| 0.33.3 | Índice del PDF con puntos guía y marca en línea | `docs/manual/` |
| 0.33.2 | PDF con índice numerado, icono sin fondo y paginación sin huecos | `docs/manual/` |
| 0.33.1 | Manual de usuario: 28 capturas del sitio publicado + PDF | `2026-12-08-manual-usuario/` |
| 0.33.0 | Marca única en auth y solo Google (`BrandLogo`) | ADR-018 · `web/` |
| 0.32.0 | Favicon e iconos de app con la marca real | `design/brand/` + `npm run icons` |
| 0.31.1 | 500 al reservar: execution strategy de EF (`ReliableTransaction`) | `2026-12-06-ef-execution-strategy/` |
| 0.31.0 | Filtro de disponibilidad real, paginación y páginas legales | `2026-12-06-directory-completion/` |
| 0.30.0 | Cierre de configuración fail-fast | ADR-024 · `2026-12-06-config-closeout/` |
| 0.29.0 | App Flutter + catálogos servidos por API | ADR-023 · `2026-12-06-app-flutter/` |

> Entradas anteriores (≤ v0.28.0) en `.ai/archive/active-memory-historico.md`.
