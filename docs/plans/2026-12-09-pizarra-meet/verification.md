# Verificación — Pizarra colaborativa dentro de Google Meet (add-on)

**Fecha:** 2026-12-09 · **Alcance verificado:** Fase 0 (stub + desbloqueo del iframe)

## Comandos ejecutados

```bash
cd web
npm install @googleworkspace/meet-addons          # → 1.2.0
npm run lint                                       # 0 errores, 8 warnings (baseline previo)
npx tsc --noEmit                                   # limpio
NEXT_PUBLIC_API_URL=https://api.example.invalid \
  NEXT_PUBLIC_SITE_URL=https://tuthoras.study \
  npm run build                                    # 37 rutas, incluye /meet/sidepanel
```

> El build local exige `NEXT_PUBLIC_API_URL` no-localhost porque `prebuild` corre
> `check-env.mjs` en un proceso aparte que **no** lee `.env.local` (que además apunta
> a `localhost:5037`). Se usa el mismo entorno que `web-ci.yml`, que ya define
> `NEXT_PUBLIC_SITE_URL=https://tuthoras.study`.

## Evidencia de cabeceras (servidor compilado, `next start`)

```
--- /meet                HTTP/1.1 404   (sin X-Frame-Options)
    Content-Security-Policy: frame-ancestors 'self' https://meet.google.com
    X-Content-Type-Options: nosniff
--- /meet/sidepanel      HTTP/1.1 200
    Content-Security-Policy: frame-ancestors 'self' https://meet.google.com
    X-Content-Type-Options: nosniff
--- /                    HTTP/1.1 200   X-Frame-Options: DENY
--- /tutores             HTTP/1.1 200   X-Frame-Options: DENY
--- /robots.txt          HTTP/1.1 200   X-Frame-Options: DENY
```

`robots.txt` confirmado con `Disallow: /meet` y `Disallow: /meet/`.

## Lo que la verificación **corrigió** del plan

1. **`proxy.ts` no puede borrar cabeceras de `next.config.ts`.**
   Con `proxy.ts` (matcher `/meet/:path*`) se comprobó que
   `response.headers.set("content-security-policy", …)` **sí** se aplica, pero
   `response.headers.delete("x-frame-options")` **no** elimina la cabecera: la regla
   de `next.config.ts` vuelve a imponerla. Se descartó el Proxy y las cabeceras se
   resolvieron en `next.config.ts`, que sigue siendo la única fuente (regla del repo)
   y evita una capa de runtime.

2. **`source: "/meet/:path*"` no coincidió.** Con path-to-regexp 8 (el que trae
   Next 16.3.6) esa regla no se aplicó a `/meet/sidepanel`: la respuesta llegaba sin
   cabeceras propias. Funcionan `source: "/meet"` (ruta exacta) y
   `source: "/meet/(.*)"` (regex). Ambas se usan.

3. **`X-Frame-Options` se puede dejar de emitir, pero no reescribir.** `DENY` y
   `SAMEORIGIN` bloquean `meet.google.com` y `ALLOW-FROM` está deprecado. La única
   salida es el lookahead negativo `/((?!meet).*)` en la regla general.

## Prueba dentro de Google Meet (✅ superada — 2026-12-09)

Add-on instalado y abierto en una reunión real. El panel lateral renderizó:

```
Add-on cargado correctamente.

Marco: SIDE_PANEL · Proyecto 537291541236

El lienzo colaborativo llega en la siguiente fase. Si ves este mensaje
dentro de Meet, el iframe y la sesión del SDK funcionan.
```

Cierra los cuatro criterios de salida de la Fase 0:

| Criterio | Resultado |
|---|---|
| Meet incrusta `https://tuthoras.study/meet/sidepanel` | ✅ el panel se renderizó |
| `createAddonSession` completa dentro del iframe | ✅ se alcanzó el estado `ready` |
| `getFrameType()` devuelve el marco esperado | ✅ `SIDE_PANEL` |
| El Project Number llega al bundle | ✅ `537291541236` |

> Dato reutilizable: `537291541236` es el **Project Number de Google Cloud** y
> coincide con `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID` de `web/.env.example`.
> No hay que buscarlo en otra consola.

## Fases 1 y 2 (2026-12-09)

### Backend (Fase 1)

```
cd api && dotnet build          → 0 errores, 0 advertencias
dotnet test                     → 489/489 (8 omitidos por AURALEARN_TEST_POSTGRES)
```

27 tests nuevos: `WhiteboardRoomServiceTests` (14) y
`FirebaseRealtimeDatabaseClientTests` (13). Cubren lo que puede romperse en
producción y no el dibujo: usuario ajeno → 404, cuenta sin Google vinculada,
`seq` no creciente, autor de trazo fuera de la sala, `finalize` idempotente,
checkpoint mayor reemplaza el log, firma RSA real del JWT y caché del access
token (3 peticiones, no 4).

Migración `20261209092125_AddWhiteboardSessions`: se descartaron las 24
`UpdateData` sobre `tutors` que generó el scaffolding (drift conocido, ADR-012)
para que solo cree la tabla.

### Frontend (Fase 2)

```
cd web && npx tsc --noEmit     → limpio
npm run lint                   → 0 errores (8 warnings previos, ajenos)
next build --webpack           → ✓ /meet/mainstage y ✓ /meet/sidepanel
```

### Verificación de arranque del API

```
[auralearn] Pizarra realtime en https://tuthoras-default-rtdb.firebaseio.com (proyecto tuthoras)
```

Confirma que el JSON de la service account se parseó, que la URL se derivó del
`project_id` (la base es la default de `us-central1`) y que el arranque no falló.

### Contrato que el canvas debe respetar

Las reglas del transporte exigen `type`, `authorUid` y `at` (número) en cada
evento. `at` es el reloj del cliente, **no** viaja al API y sin él la escritura se
rechaza con un `PERMISSION_DENIED` que no explica la causa.

### Bug encontrado en la primera prueba real (2026-12-09)

**Síntoma:** 13 minutos antes de una sesión confirmada, el panel mostraba
«No tienes sesiones abiertas ahora».

**Causa doble (GOTCHA-072):**

1. El filtro usaba `joinWindow(...) === "open"`. Esa función exige `meetLink` y
   devuelve `unavailable` cuando falta; con Google Calendar deshabilitado **ninguna**
   reserva tiene enlace, así que nada pasaba el filtro. La pizarra no depende del
   enlace de Meet.
2. Solo se consultaba `fetchMyReservations` (`/api/reservations`, del estudiante).
   El tutor usa el mismo add-on y sus sesiones viven en
   `/api/reservations/tutor-sessions`.

**Corrección:** nuevo `whiteboardWindow(status, startAt, endAt)` en
`web/lib/sessions.ts` (espejo de `WhiteboardRoomService`: 15 min antes, 2 h después,
sin mirar el enlace) y el panel consulta las **dos** fuentes en paralelo, ignorando
en silencio la que responda 403.

### Bug 2 — 422 y 500 al abrir la sala (2026-12-09, GOTCHA-073)

**Síntoma:** al pulsar «Abrir pizarra», `POST /api/whiteboard/rooms` devolvía
**422** y, acto seguido, **500** en la misma pantalla.

**Causa doble:**

1. **422 `WHITEBOARD_ACCOUNT_NOT_LINKED`** — el servicio exigía identidad de Firebase
   del estudiante **y** del tutor. Los tutores del seed no tienen `User.UserId`, así que
   su `ExternalSubject` es `null` y la sala se rechazaba por el lado que no estaba
   pidiendo entrar.
2. **500** — al canjear la service account, `RSA.ImportFromPem` lanza
   **`ArgumentException`** (no `CryptographicException`) si la clave no es PEM válida,
   que es justo lo que pasa al pegar el JSON con los `\n` mal escapados. Solo se
   capturaba la segunda excepción.

**Corrección:**

- `ResolveParticipantsAsync` incluye **siempre** al solicitante (ya validado como
  partícipe) y al otro lado solo si tiene identidad vinculada. La autorización no se
  debilita: `participants` solo contiene gente que el servicio ya confirmó.
- `CreateAssertion` captura `CryptographicException | ArgumentException | FormatException`
  y `PutAsync` captura los fallos de transporte: el endpoint responde **503**
  `WHITEBOARD_STORE_UNAVAILABLE`, no un 500 sin causa.

**Regresión añadida:** `EnsureRoom_funciona_si_el_otro_participe_no_tiene_google_vinculado`
(reproduce el 422). Total: **490/490** tests.

> **Pendiente en producción del proyecto `api`:** la variable
> `Firebase__ServiceAccountJson` debe contener el JSON compactado en **una línea**. Si
> se pegó con saltos reales o con `\n` dobles, la firma falla y ahora se verá como 503
> (antes 500).

### Bug 3 — 503 `WHITEBOARD_STORE_UNAVAILABLE` con el arranque «correcto» (2026-12-09, GOTCHA-074)

**Síntoma:** el log de arranque mostraba
`[auralearn] Pizarra realtime en https://tuthoras-default-rtdb.firebaseio.com (proyecto tuthoras)`
—que parece sano— pero `POST /api/whiteboard/rooms` devolvía
`503 {"error":"WHITEBOARD_STORE_UNAVAILABLE"}`.

**Causa:** el JSON de la service account se pegó **doblemente escapado**, así que la
clave privada contenía la secuencia literal `\` + `n` en vez de saltos de línea reales.
El arranque no lo detectaba porque solo validaba que el texto contuviera
«BEGIN PRIVATE KEY»; la firma sí falla (`RSA.ImportFromPem` → `ArgumentException`).

**Corrección:**

- `NormalizePrivateKey` convierte `\n` literales en saltos reales al resolver la
  configuración. Un PEM válido siempre tiene saltos, así que el reemplazo es inocuo.
- El cliente RTDB recibe `ILogger`: el canje OAuth y el `PUT` ahora registran estado y
  cuerpo truncado de la respuesta. Un 503 ya no es mudo.

**Regresión añadida:** `Clave_con_saltos_doblemente_escapados_se_normaliza_y_firma`.
Total: **491/491** tests.

**Diagnóstico para el operador:** si tras desplegar vuelve el 503, el log del
contenedor de `api` dirá exactamente qué falló (clave no PEM, canje rechazado o `PUT`
con 401). Antes solo se veía el código.

### Bug 4 — `The addon session has already been created` (2026-12-09, GOTCHA-076)

**Síntoma:** al pulsar «Abrir pizarra», el SDK lanzaba
`Only instantiate the AddonSession once` y la actividad no se abría.

**Causa:** `createAddonSession()` era de un solo uso por frame y se llamaba en dos
sitios del mismo componente: al montar (para señalar que el add-on terminó de cargar) y
al lanzar la actividad. Además React en modo estricto ejecuta los efectos dos veces.

**Corrección:** `web/lib/meet-addon.ts` memoiza la **promesa** de la sesión y de cada
cliente (`getAddonSession`, `getSidePanelClient`, `getMainStageClient`). La primera
llamada crea; las siguientes reciben la misma, lo que también cubre llamadas
concurrentes. Como cada frame es un iframe con su propio bundle, la caché es por frame
por construcción.

**Verificado:** `tsc` limpio · lint 0 errores · build **38 rutas**.

### Bug 5 — Origen de `mainStageUrl` distinto al del manifest (2026-12-09, GOTCHA-077)

**Síntoma:** `Origin of the ActivityStartingState iframeURLs does not match the origin
of the URLs provided in the Add-on manifest.`

**Causa:** `mainStageUrl` se construía con `getSiteUrl()` (`NEXT_PUBLIC_SITE_URL`). El
SDK compara ese origen **exactamente** contra `addOnOrigins`; si la variable apunta al
apex y el manifest al `www` (o al revés), la validación falla aunque ambos sean el mismo
sitio para una persona.

**Corrección:** `getAddonOrigin()` devuelve `window.location.origin` y
`getMainStageUrl()` construye la URL desde ahí. El frame ya está incrustado, así que su
origen **es** uno de los declarados: es la única fuente de verdad que no requiere
coordinar la consola con las variables de Vercel.

**Verificado:** `tsc` limpio · lint 0 errores.

### Bug 6 — 400 vacío al abrir la sala (2026-12-09, GOTCHA-078)

**Síntoma:** `POST /api/whiteboard/rooms` → **400 Bad Request** con cuerpo vacío. El
panel solo podía mostrar «No se pudo completar la operación de la pizarra».

**Causa:** `[ApiController]` corta la petición **antes** del action cuando el body no
enlaza, y responde 400 sin detalle. El DTO era un `record` de un solo campo obligatorio
(`Guid ReservationId`), así que cualquier desajuste de nombre entre el cliente y el
servidor se manifestaba como un fallo ciego.

**Corrección:**

- `CreateWhiteboardRoomRequest(Guid? ReservationId = null, Guid? RoomId = null)` con
  `ResolveId()`: acepta el alias que envía cada frame.
- Chequeo explícito de `ModelState` → `400 { error, details[] }` con el campo culpable.
- Identificador ausente o no enlazable → **422 `WHITEBOARD_INVALID_REQUEST`**, no 400.
- El cliente envía ambos nombres y muestra el detalle si existe.

**Verificado:** `dotnet test` **491/491** · `tsc` limpio.

### Bug 7 — el 400 anterior tenía **dos** causas, no una (2026-12-09, GOTCHA-078 rev. 2)

**Síntoma:** tras desplegar la corrección del Bug 6, el 400 persistía, ahora **con**
cuerpo:

```
$.reservationId: The JSON value could not be converted to
                 AuraLearn.Application.Dto.CreateWhiteboardRoomRequest.
                 Path: $.reservationId | LineNumber: 0 | BytePositionInLine: 51.
request:         The request field is required.
```

**Causa 1 — el DTO seguía siendo un record posicional.** Aunque tuviera dos parámetros
opcionales, System.Text.Json intentaba interpretar el objeto JSON **entero** como el
valor del parámetro, y al no poderlo convertir marcaba además `request` como ausente.
La corrección del Bug 6 no atacó la causa: solo añadió detalle al error.

**Causa 2 — y esta era la que habría seguido rompiendo la pizarra:** el identificador
se enlazaba a `Guid?`, pero el `roomId` que **este mismo API emite** va en formato `"N"`
(`reservation.Id.ToString("N")`, 32 caracteres sin guiones) y viaja así en el
`additionalData` del add-on. El convertidor de `Guid` de System.Text.Json **solo acepta
formato `"D"`**:

```
The JSON value is not in a supported Guid format
```

Es decir: aun arreglando la aridad, el escenario principal habría recibido otro 400 al
abrir la sala con el identificador que el propio servidor le entregó. El fallo estaba
latente y solo se habría visto **después** del siguiente deploy.

**Corrección:**

| Cambio | Archivo |
|--------|---------|
| `record` posicional → `sealed class` con `{ get; init; }` | `WhiteboardDto.cs` |
| `Guid?` → `string?` en ambos alias + normalización con `Guid.TryParse` (acepta `D`, `N`, `B`, `P`) y rechazo de `Guid.Empty` | `WhiteboardDto.cs` |
| `InvalidModelStateResponseFactory` → `400 { error: "INVALID_REQUEST", details[] }` en lugar de `ProblemDetails` | `Program.cs` |
| Mensaje de 422 distingue «falta» de «no es un GUID válido» | `WhiteboardController.cs` |
| 9 tests de enlace con `JsonSerializerDefaults.Web`: los 4 formatos, alias, cuerpo vacío, texto inválido, `Guid.Empty`, campo desconocido | `WhiteboardRequestBindingTests.cs` |

**Por qué ningún test lo detectó antes:** el fallo ocurría en el *model binding*, antes
de que el action se ejecutara. Los tests existentes llamaban al servicio o al controller
con un DTO ya construido, saltándose por completo System.Text.Json.

**Verificado:** `dotnet test` **500/500** (492 previos + 9 nuevos − 1 renombrado), 8
omitidos sin `AURALEARN_TEST_POSTGRES` · `dotnet build` 0 errores · `tsc` limpio ·
`npm run lint` 0 errores.

**Lección:** un formato de identificador que el servidor **emite** debe estar cubierto
por un test de **ida y vuelta** (serializar → deserializar). El `ToString("N")` pasó
desapercibido porque se eligió por compactitud de la clave en el transporte, sin
comprobar que el mismo valor debía volver a entrar por el *binder*.

### Cierre de la puesta en marcha (2026-12-09)

Tras confirmar que el add-on **se muestra correctamente** dentro de Meet, quedaban dos
dependencias de infraestructura que no se ven desde la UI:

**1. Reglas de RTDB — ya desplegadas y verificadas.**

La Firebase CLI no está instalada, y no hace falta: `firebase/deploy-rules.mjs` firma un
JWT RS256 con la misma service account del API y hace `PUT` a
`/.settings/rules.json`, que es lo que hace la CLI por dentro. Después **relee** las
reglas y las compara con `database.rules.json`.

```text
$ node firebase/deploy-rules.mjs --dry-run
Proyecto:  tuthoras
Base:      https://tuthoras-default-rtdb.firebaseio.com
Reglas:    …/firebase/database.rules.json
Modo:      dry-run (solo lectura)
…
↔ Las reglas activas ya coinciden en estructura.
```

**2. Persistencia del cierre — ahora diagnosticable.**

El diagnóstico solo comprobaba el transporte. Con `status: "OK"` se podía dibujar y
**«Guardar pizarra» devolvía 500** si faltaba la migración: dos cadenas independientes y
una sola vigilada (GOTCHA-079). Ahora responde:

```json
{
  "configured": true,
  "status": "OK",
  "persistence": "OK",
  "persistenceHint": "El cierre de sesión se puede guardar.",
  "databaseUrl": "https://tuthoras-default-rtdb.firebaseio.com"
}
```

`persistence: "TABLE_MISSING"` significa que el job `migrate` del CI no llegó a aplicar
`whiteboard_sessions`. La migración también se puede aplicar a mano con
`dotnet ef database update --project AuraLearn.Infrastructure --startup-project AuraLearn.Api`.

**3. Descubribilidad (Fase 2.5).** Un add-on de Meet **no se abre por URL** y se instala
por cuenta, así que la tarjeta de la sesión ahora avisa:
«Dentro de la reunión puedes abrir la pizarra colaborativa en Actividades → Tus
complementos → TutHoras».

**Verificado:** `dotnet test` **501/501** (8 omitidos) · `tsc` limpio · `npm run lint`
0 errores.

### Bug 8 — el lienzo se abre pero no se puede dibujar (2026-12-09, GOTCHA-080)

**Síntoma:** dentro de Meet la pizarra abre correctamente (lienzo visible, botones
activos), pero al arrastrar el puntero **no aparece ningún trazo** y el contador se
queda en «0 evento(s)». **Ningún error** en la UI y nada en la consola del iframe: ni
`PERMISSION_DENIED`, ni fallo de red.

**Diagnóstico:** la suscripción `onChildAdded` **sí** funciona (no hay error de
reglas), así que el transporte y el `grant` están bien. El único dato obsoleto es el
`uid`:

1. `main-stage.tsx` hacía `setUid(currentFirebaseUid())`, es decir
   `getAuth().currentUser?.uid`, **una sola vez y de forma síncrona** al montar el
   frame.
2. `currentUser` es `null` hasta que el SDK termina de restaurar la sesión persistida
   (IndexedDB), y esa restauración es **asíncrona**. El `uid` quedaba `null` para
   siempre, aunque la sesión se hidratara 100 ms después.
3. `useWhiteboard.send()` empezaba con `if (!db || !room || !uid) return;` → cada
   trazo se descartaba **en silencio**.
4. El canvas **solo pintaba lo que llegaba por `onChildAdded`** (sin render local), así
   que el trazo no aparecía en ningún sitio.

El cuadro que lo delata: el contador en 0 y **sin mensaje de error**. Si el problema
fueran las reglas, `onChildAdded` habría publicado el motivo en rojo.

**Corrección:**

| Cambio | Archivo |
|--------|---------|
| `waitForFirebaseUid(timeoutMs)` basado en la primera emisión de `onAuthStateChanged`; se elimina `currentFirebaseUid()` (era el origen) | `web/lib/firebase.ts` |
| `await waitForFirebaseUid()`; sin sesión tras 4 s → error accionable, no lienzo inerte | `web/components/meet/main-stage.tsx` |
| `send()` devuelve `boolean` y **publica** el motivo cuando no puede escribir | `web/hooks/use-whiteboard.ts` |
| Pintado **local optimista**: el trazo aparece mientras se mueve el puntero; `painted` con cota `MAX_PAINTED` | `web/components/meet/whiteboard-canvas.tsx` |

**Lecciones:** (1) en un marco que no hizo el login, `currentUser` no se lee
síncronamente; (2) una guarda `if (!dep) return;` en un camino de usuario debe
exponer el motivo — el retorno silencioso convirtió un bug de 30 segundos en una
sesión de diagnosis; (3) un canvas colaborativo debe pintar en local antes de
confirmar el envío, o todo fallo de escritura se ve como «no funciona el dibujo».

**Verificado:** `tsc` limpio · `lint` 0 errores · `next build` OK.
**Pendiente de confirmar en producción:** trazo visible al instante y eco en el
segundo participante.

### Pendiente de la Fase 3

1. Dos cuentas en una reunión real: trazo cruzado (A ve lo de B en < 1 s).
2. «Limpiar» de un lado borra en ambos.
3. Cerrar y reabrir el panel conserva el lienzo (`onChildAdded` reentrega lo escrito).
4. **Cierre brusco** (cerrar la pestaña sin guardar) → el otro participante guarda y el
   log llega completo.
5. Prueba negativa: cuenta ajena a la reserva → `PERMISSION_DENIED` en RTDB y 404 en el API.

## Riesgos residuales de la fase


- **`X-Frame-Options` ausente en `/meet`**: la defensa de encuadre pasa a ser la CSP
  `frame-ancestors`, que es la cabecera vigente. El resto de las cabeceras de
  seguridad se conserva en esa ruta.
- **El add-on se instala por cuenta**: cada participante debe tenerlo instalado para
  ver el panel; no se comparte por URL como una página normal.
- **La configuración del manifest no vive en el repo**: vive en Google Cloud
  Console. `deploy.md` documenta qué se configuró y cómo desinstalarlo.

## Pendiente de esta fase

- [ ] Definir `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER` (Project **Number**) en Vercel.
- [ ] Crear el deployment HTTP con `sidePanelUrl: https://tuthoras.study/meet/sidepanel`
      y `addOnOrigins: ["https://tuthoras.study"]`.
- [ ] `curl -sI https://tuthoras.study/meet/sidepanel | grep -iE 'x-frame|content-security'`
      → debe replicar la evidencia local.
- [ ] Abrir el panel desde Meet y confirmar el mensaje "Add-on cargado correctamente."
