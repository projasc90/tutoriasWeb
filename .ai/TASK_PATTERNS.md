---
id: task-patterns
priority: 3
loadWhen: debug-o-bug-recurrente
maxLines: 125
---

# Task Patterns — AuraLearn

Patrones, bugs recurrentes y gotchas permanentes. Máximo: patrones realmente útiles; archivar los que dejen de aplicar.

Formato: **Contexto → Error observado → Causa → Solución → Aprendido en (fecha)**

---

## GOTCHA-001 — Convenciones de `web/`: Next 16, base-nova, tokens MD3, iconos

- **Contexto:** cualquier tarea de código o estilos en `web/` (App Router, `components/ui/`, secciones nuevas).
- **Error observado:** (a) APIs de Next 14/15 que ya no aplican; (b) importar primitivas Radix o `asChild`; (c) clases tipo `bg-[#3525cd]`/`text-slate-500`; (d) mezclar Material Symbols con lucide.
- **Causa:** Next.js 16.3.6 tiene cambios rompientes (`web/AGENTS.md` lo advierte); el design system usa `@base-ui/react` (estilo `base-nova`, no Radix); el tema son tokens Material 3 en `app/globals.css` (`@theme inline`, Tailwind 4 CSS-first, sin `tailwind.config`); los iconos son duales por contexto.
- **Solución:** revisar `web/node_modules/next/dist/docs/` antes de escribir código y copiar patrones del repo (`LayoutProps<"/">`); en `components/ui` copiar `button.tsx`/`sheet.tsx` o usar `npx shadcn add` con lucide; en producto usar tokens (`bg-primary`, `text-on-surface-variant`, `text-title-md`) y `<MaterialIcon name="verified" />` (nombres del set de Google, en inglés).
- **Aprendido en:** 2026-09-27 (configuración inicial; consolidado 2026-11-01).

## GOTCHA-006 — Particularidades de Next 16 + lint react-hooks en web/

- **Contexto:** crear layouts anidados o componentes con estado que se re-sincroniza con props.
- **Error observado:** (a) `LayoutProps<"/tutor">` no compila (solo satisface `"/"`); (b) `react-hooks/set-state-in-effect` marca como error `setState` síncrono dentro de `useEffect`.
- **Causa:** los tipos generados de Next 16 en este repo solo tipan `LayoutProps<"/">`; el lint de react-hooks prohíbe el patrón effect-para-sincronizar-props.
- **Solución:** layouts anidados con `{ children: ReactNode }`; para re-sincronizar estado con props usar el patrón "adjust state during render" (guardar el valor previo en state y hacer `setState` condicional durante el render), como en `ProfileForm`.
- **Aprendido en:** 2026-10-11 (plan tutor-profile-complete).

## GOTCHA-008 — Hook de datos: setState en effect solo con IIFE async inline

- **Contexto:** hooks de datos en `web/hooks/` (patrón `ApiState`).
- **Error observado:** `error Calling setState synchronously within an effect` al hacer `void load()` en el effect cuando `load` es un `useCallback` que llama `setState` (aunque sea tras un `await`).
- **Causa:** la regla de react-hooks v6 no traza el límite async de funciones referenciadas; sí acepta la IIFE async inline con `await` antes del `setState` (patrón de `use-availability.ts`). Complementa GOTCHA-006 (variante "adjust state during render").
- **Solución:** copiar el patrón de `use-availability.ts`: IIFE async inline en el `useEffect` (con flag `cancelled`) y exponer `reload` como callback aparte para eventos del usuario. Evitar estados `idle` que nunca se producen (rompen el narrowing de TS en las páginas).
- **Aprendido en:** 2026-10-12 (hook use-booking-rules).

## GOTCHA-009 — Servidores dev desactualizados tras cambios de código

- **Contexto:** smoke E2E contra `localhost:5037` (API) y `localhost:3000` (web) con procesos ya corriendo.
- **Error observado:** endpoint nuevo devuelve 404 (API) o la página muestra contenido viejo/500 (web) aunque el build local esté en verde.
- **Causa:** el proceso en el puerto es un binario/servidor viejo (`AuraLearn.Api` compilado antes, o `next start` con un build anterior). `dotnet run --no-build` y `next start` no recogen cambios.
- **Solución:** identificar el PID (`lsof -nP -iTCP:<puerto> -sTCP:LISTEN`), matarlo y relanzar: API `cd api/AuraLearn.Api && dotnet run --no-build` (tras `dotnet build`), web `npm run dev` (o `npm run build && npm start`). Verificar siempre el endpoint nuevo con curl antes del smoke de navegador.
- **Aprendido en:** 2026-10-16 (smoke de `GET /api/admin/users` → 404 con binario viejo).

## GOTCHA-017 — En Vercel, los `OPTIONS` los responde el edge (no el contenedor)

- **Contexto:** configurar CORS de una API desplegada como **Container** en Vercel, con cabeceras también en ASP.NET (`AllowAnyHeader()`).
- **Error observado:** `Request header field authorization is not allowed by Access-Control-Allow-Headers in preflight response`. Las rutas públicas funcionan; solo fallan las que llevan `Authorization`.
- **Causa:** el preflight **no llega al contenedor**. Vercel lo intercepta en el edge y lo responde con las cabeceras de `vercel.json` (regla `headers`), así que el middleware CORS de la aplicación es código muerto en producción.
- **Cómo confirmarlo:** pedir un path que no matchee la regla (`OPTIONS /health` → `200` del contenedor) y otro que sí (`OPTIONS /api/tutors` → cabeceras del JSON). Si el path inexistente `OPTIONS /nope` devuelve `204` **sin** `Access-Control-Allow-Origin`, el edge está cortando ahí.
- **Solución:** declarar `Authorization` en `Access-Control-Allow-Headers` de `vercel.json` y usar `source: "/(.*)"` para cubrir todas las rutas (no solo `/api/`). Mantener `Access-Control-Allow-Origin` con el origen **exacto** si hay `Allow-Credentials: true` (con `*` el navegador rechaza). Cambiar el origen exige **redeploy**.
- **Variante multi-dominio (2026-12-03):** `Access-Control-Allow-Origin` admite **un solo** valor por respuesta, así que una segunda regla no basta con repetir la misma entrada: se necesita **una entrada `headers` por origen** con `has: [{ type: "header", key: "origin", value: { eq: "<origen>" } }]`. Sin la regla, el dominio nuevo recibe la respuesta **sin** `Access-Control-Allow-Origin` (error del navegador: *No 'Access-Control-Allow-Origin' header is present*) aunque el `Cors__Origins` del contenedor ya lo incluya, porque el edge ni siquiera consulta el middleware. Si se abandona `Allow-Credentials` (este proyecto autentica con `Authorization`, no cookies) se puede añadir `Vary: Origin`; con `Allow-Credentials: true` y `*` el navegador rechaza sin más.
- **Aprendido en:** 2026-12-01 (panel admin contra el API real; ERR-BE-010) · ampliado 2026-12-03 (dominios `tuthoras.study` y `www.tuthoras.study`).

## GOTCHA-018 — `?? default` no cubre una variable de entorno vacía

- **Contexto:** leer configuración con fallback (`builder.Configuration["X"] ?? "default"`).
- **Error observado:** el API desplegado emitía JWT sin `iss`/`aud` y rechazaba sus propios tokens (`The audience 'empty' is invalid`), con `appsettings.json` correcto.
- **Causa:** `IConfiguration` devuelve `""` (no `null`) si la variable existe vacía, y **gana** sobre el JSON; `??` solo cubre `null`. `JwtSecurityToken` omite el claim cuando el valor es nulo o vacío.
- **Solución:** `string.IsNullOrWhiteSpace` en todos los resolutores (patrón de `JwtSettings`, `DatabaseConnectionString`, `VercelBlobConfiguration`), una sola resolución compartida por emisor y validador, y log de arranque que delate el valor efectivo — en el panel del proveedor una variable vacía es invisible.
- **Aprendido en:** 2026-12-01 (ERR-BE-011; plan `2026-12-01-jwt-audience-fix`).

## GOTCHA-016 — `dotnet run` aplica launchSettings y migra la BD local

- **Contexto:** correr migraciones contra Neon desde la máquina de desarrollo.
- **Error observado:** el log dice `Conexión a PostgreSQL desde ConnectionStrings:Default (localhost/auralearn_dev)` y en producción aparece `42P01: relation "tutors" does not exist` aunque `/health` responde `Healthy`.
- **Causa:** `dotnet run` carga `launchSettings.json` → `ASPNETCORE_ENVIRONMENT=Development` → `appsettings.Development.json`, cuyo `ConnectionStrings:Default` apunta a `localhost` y **gana** sobre `DATABASE_URL_UNPOOLED` (prioridad #1 en ADR-010). Las migraciones se aplican al Postgres local y Neon queda vacío. `/health` solo hace `SELECT 1`, así que no detecta el esquema ausente.
- **Solución:** migrar con `ASPNETCORE_ENVIRONMENT=Production` + `DATABASE_URL_UNPOOLED`, y comprobar que el log diga `desde DATABASE_URL_UNPOOLED (ep-xxx.neon.tech/neondb)`. Desde 0.13.1 el arranque registra host/base y avisa `N migraciones pendientes`. Ver ERR-BE-007.
- **Aprendido en:** 2026-11-01 (primer deploy real; ERR-FE-005 en el catálogo de frontend).


## GOTCHA-019 — El ID token de Firebase se canjea; la validación no se delega al SDK

- **Contexto:** integrar Firebase Auth (login con Google) en una app que ya emite su propio JWT.
- **Error que se evita:** usar el ID token de Firebase como credencial de la app (o peor, leer `email`/`sub` del token sin verificar firma) — cualquiera puede fabricar un JWT con `sub`/`email` arbitrarios y entrar como otro usuario.
- **Solución:**
  1. El navegador obtiene el token con `signInWithPopup` y lo envía a `POST /api/auth/google`.
  2. El backend valida **firma** (JWKS de Google, cacheadas por `ConfigurationManager`), **emisor** (`https://securetoken.google.com/{projectId}`), **audiencia** (= `projectId`, así un token de otro proyecto se rechaza), **vigencia**, **solo RS256** (`ValidAlgorithms`, evita confusión de algoritmos) y **`email_verified = true`** antes de vincular cuentas por email.
  3. El API responde con el JWT propio: roles, guards y paneles no cambian.
- **Detalles que muerden:**
  - `JsonWebTokenHandler.ValidateTokenAsync` **no lanza**: el motivo está en `result.Exception`. Para distinguir rotación de llaves hay que inspeccionarlo buscando `SecurityTokenSignatureKeyNotFoundException` (con `TryAllIssuerSigningKeys = false` para que no lo enmascare).
  - Un `kid` desconocido no es «token inválido»: refrescar el JWKS (`RequestRefresh()` + `GetConfigurationAsync`) **una vez** y reintentar; si no, cada rotación de Google tumbaría el login.
  - El handler puede mapear `sub` a `ClaimTypes.NameIdentifier`: consultar ambos nombres.
- **Aprendido en:** 2026-12-01 (plan `2026-12-01-firebase-google-auth`; ADR-013).

## GOTCHA-020 — Inicializar Firebase a nivel de módulo rompe `next build`

- **Contexto:** `initializeApp(firebaseConfig)` en la cabecera de un módulo importado por componentes `"use client"`.
- **Error observado:** el build falla o se prerenderiza con configuración vacía, porque Next ejecuta los componentes cliente durante el prerender, donde `process.env.NEXT_PUBLIC_*` puede no estar inyectado (CI/preview sin las variables).
- **Solución:** inicialización **perezosa** (`getFirebaseAuth()` que construye el `Auth` en el primer uso) + `getApps()[0] ?? initializeApp(...)` para tolerar Fast Refresh. Validar la configuración dentro de la acción (`readConfig()` al hacer clic) y devolver un mensaje accionable en vez de reventar el render.
- **Aprendido en:** 2026-12-01 (ADR-013; `web/lib/firebase.ts`).

## GOTCHA-021 — Cuentas sin contraseña rompen el login clásico (`PasswordHash` nullable)

- **Contexto:** al admitir identidades externas (Google) el usuario puede no tener contraseña local.
- **Error que se evita:** `PasswordHasher.VerifyHashedPassword(user, null, pwd)` lanza `ArgumentNullException` → **500** en `/api/auth/login`, y un atacante puede usar ese 500 para enumerar qué cuentas son de Google.
- **Solución:** `PasswordHash` nullable en entidad y columna; guardar `string.IsNullOrEmpty(user.PasswordHash)` → **401** antes de verificar (misma respuesta que contraseña incorrecta). Al vincular por email se conserva el hash existente, así que la contraseña sigue funcionando.
- **Aprendido en:** 2026-12-01 (ADR-013; migración `AddExternalIdentityToUsers`).

## GOTCHA-022 — Calificar sesiones: `Completed` no basta, el reloj también abre la ventana

- **Contexto:** cualquier regla que dependa de "la sesión ya ocurrió" (reseñas, futuras
  métricas de asistencia, recordatorios).
- **Error que se evita:** exigir `ReservationStatus.Completed` deja al estudiante sin poder
  calificar, porque `Completed` solo se alcanza cuando **el tutor** pulsa
  `PATCH /api/reservations/{id}/complete` y no existe job de auto-completado. Al revés,
  auto-completar desde un worker cambiaría la liquidación (`TutorPayout`) y la máquina de
  estados.
- **Solución:** la elegibilidad usa **dos condiciones independientes**:
  `status == Completed || (status == Confirmed && slot.EndAt + 1h <= now)`. La fecha vive en
  `Slot.EndAt` porque `reservations` no tiene `CompletedAt`; el tutor se deriva de
  `reservation.Slot.TutorId` porque `Reservation` no tiene FK directa a `Tutor`. La regla se
  expone como método **estático y puro** (`ReviewService.CanReview`) para testearla sin
  infraestructura, y el frontend replica solo el cálculo de visibilidad (`web/lib/reviews.ts`)
  con el servidor como autoridad (`422 REVIEW_NOT_ELIGIBLE`).
- **Aprendido en:** 2026-12-01 (plan `2026-12-01-tutor-reviews`; ADR-015).

## GOTCHA-023 — Configuración editable: claves cerradas en BD, nunca clases ni CSS

- **Contexto:** cualquier contenido de UI que se edite desde el panel (textos, iconos,
  colores, orden) y que acabe renderizado en `web/`.
- **Error que se evita:** guardar en BD valores que se inyectan en `className`. Dos
  problemas: (1) Tailwind 4 aplica JIT y solo genera las clases que **ve literalmente** en el
  código, así que una clase venida de la BD nunca se compila y el elemento sale sin estilo;
  (2) cualquiera con acceso al panel podría inyectar clases arbitrarias.
- **Solución:** persistir **claves** de una lista cerrada (`verified`, `tertiaryFixed`,
  `featured`) validadas en el backend (`LandingContentOptions.Icons`/`Tones`/`DisciplineVariants`)
  y traducirlas en el cliente a clases literales mediante mapas (`web/lib/landing/tones.ts`,
  `web/lib/landing/icons.ts`). Los mapas usan **strings completos** (`"text-primary"`,
  `"bg-secondary-fixed text-on-secondary-fixed"`), nunca concatenación.
- **Corolario:** al añadir una opción nueva hay que tocar backend (whitelist), mapa del
  cliente y el selector del editor; los tres espejos se declaran en comentarios de cabecera.
- **Aprendido en:** 2026-12-02 (plan `2026-12-02-landing-cms`; ADR-016).

## GOTCHA-024 — El hero de la landing: un `onSubmit` lo vuelve client y rompe el build

- **Contexto:** convertir la portada en server component (para leer contenido de la BD en
  build/ISR).
- **Error que se evita:** `next build` falla con
  `Event handlers cannot be passed to Client Component props` porque el formulario del
  buscador tenía `onSubmit={(e) => e.preventDefault()}` y se renderizaba desde un server
  component.
- **Solución:** aislar la parte interactiva en su propio archivo `"use client"`
  (`components/landing/hero-search-card.tsx`) y dejar el resto del hero estático. Regla:
  cuando un server component nuevo compone código antiguo, revisar `onSubmit`, `onClick`,
  `onChange` y `defaultValue` controlado **antes** de correr el build.
- **Aprendido en:** 2026-12-02 (plan `2026-12-02-landing-cms`; ADR-016).

## GOTCHA-025 — El scaffolder de EF inyecta 24 `UpdateData` de `tutors.subjects` en cada migración

- **Contexto:** añadir una migración pequeña (p. ej. `AddUserPhotoUrl`, una sola columna nullable).
- **Error que se evita:** `dotnet ef migrations add` genera, además del cambio real, **24 bloques
  `UpdateData`** sobre `tutors.subjects` en `Up()` **y** en `Down()`. Aplicarlos reescribe datos de
  negocio sin motivo y el `Down()` los "restaura" con los mismos valores del seed. Ya ocurrió en
  `AddExternalIdentityToUsers`, `AddReservationMeetLink` y `AddUserPhotoUrl`.
- **Solución:** tras generar la migración, **reescribir el archivo a mano** dejando solo el cambio
  real (+ `Down()` inverso + bloque `// ROLLBACK MANUAL`). No editar el `Designer.cs` ni el snapshot.
  Verificar con `dotnet ef migrations script` que el SQL contiene únicamente el `ALTER`/`CREATE`.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-header-auth-sessions-grid`; ADR-018).

## GOTCHA-026 — `dotnet build/test` falla con EPERM dentro del sandbox de la terminal

- **Contexto:** ejecutar el testing gate del backend desde el agente.
- **Error:** `MSB4018 ... mkdir("/tmp/.dotnet/shm/session<N>", AllUsers_ReadWriteExecute) == -1;
  errno == EPERM` durante `RestoreTask` de NuGet. No sirve redefinir `TMPDIR`: la ruta es fija.
- **Solución:** ejecutar `dotnet` **fuera del sandbox** y con `DOTNET_CLI_HOME="$PWD/api/cli-home"`
  (sin la variable, .NET falla con «no se puede determinar el directorio raíz del usuario»).
  Pedir validación de escritura sobre `/tmp/.dotnet/shm` también es rechazada: hay que salir del
  sandbox.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-header-auth-sessions-grid`; ADR-018).

## GOTCHA-027 — `react-hooks/set-state-in-effect` bloquea cerrar un menú al navegar con un efecto

- **Contexto:** un desplegable del header debe cerrarse cuando cambia la ruta.
- **Error:** `useEffect(() => setOpen(false), [pathname])` → ESLint (react-hooks v6) reporta
  `Avoid calling setState() directly within an effect` y rompe el gate de lint.
- **Solución:** modelar el estado como «abierto en esta ruta»: `const [openOn, setOpenOn] =
  useState<string | null>(null)` + `const open = openOn === pathname`. El cierre al navegar es
  derivado y no necesita efecto (`web/components/auth/user-menu.tsx`).
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-header-auth-sessions-grid`; ADR-018).

## GOTCHA-028 — Descargar un archivo protegido con `<a href>` no envía el Bearer

- **Contexto:** el comprobante del giro al tutor (`GET /api/admin/payouts/{id}/comprobante`)
  exige `Authorization: Bearer`.
- **Error:** `<a href="${API}/api/admin/payouts/..." target="_blank">` recibe **401**: el
  navegador no adjunta la cabecera, y tampoco se pueden poner cabeceras en un `<a>`.
- **Solución:** `fetch` con el token → `res.blob()` → `URL.createObjectURL` →
  `window.open(url)` → `URL.revokeObjectURL` diferido (`openPayoutComprobante` en
  `web/lib/api.ts`). Mismo patrón a recordar para cualquier descarga autenticada.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-admin-panel-payouts`; ADR-019).

## GOTCHA-029 — Caché de estado de cuenta: el puerto vive en Application, no el `IMemoryCache`

- **Contexto:** revocar un JWT al desactivar la cuenta exige consultar la BD en cada request;
  se resuelve con caché de 30 s.
- **Error:** `using Microsoft.Extensions.Caching.Memory` en `AuraLearn.Application` → `CS0234`:
  la capa **no referencia** el paquete de caché de ASP.NET Core.
- **Solución:** puerto `IAccountStatusInvalidator` en `Application/Interfaces` y la
  implementación `MemoryAccountStatusInvalidator` en `AuraLearn.Api/Security`. La clave y el
  TTL viven en `AccountStatusCache` (Application, solo constantes).
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-admin-panel-payouts`; ADR-020).

## GOTCHA-030 — Un índice único nuevo puede romper la migración por datos históricos

- **Contexto:** `ux_wallet_entries_tutor_payout_reservation` impide acreditar dos veces la
  misma reserva.
- **Riesgo:** si la BD ya tuviera créditos `TutorPayout` duplicados (posible con el
  `CompleteAsync` anterior, sin transacción), `CREATE UNIQUE INDEX` falla y bloquea el deploy.
- **Solución:** el `// ROLLBACK MANUAL` de `AddTutorPayouts` incluye la consulta de
  duplicados (`GROUP BY reservation_id HAVING COUNT(*) > 1`) para deduplicar antes de
  reaplicar. En un índice único nuevo, documentar siempre cómo detectar el dato conflictivo.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-admin-panel-payouts`; ADR-019).

## GOTCHA-031 — Un índice único «global» bloquea cualquier agrupación posterior

- **Contexto:** varias reservas de una misma compra debían compartir el número de
  comprobante SINPE.
- **Error:** `ux_reservations_confirmation_number` era único **global**, así que la
  segunda reserva del grupo chocaba al guardar el mismo número.
- **Solución:** añadir la columna de agrupación (`booking_group_id`) y convertir el
  índice en **parcial** (`WHERE booking_group_id IS NULL`), con un índice nuevo para
  el grupo. Al cambiar un único a parcial, revisar siempre quién más depende del
  invariante original.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-booking-blocks-tutor-proofs`; ADR-021).

## GOTCHA-032 — EF fusiona dos `HasIndex` sobre la misma propiedad

- **Contexto:** se querían dos índices sobre `booking_group_id` (uno único para el
  comprobante y otro normal para consultar el grupo).
- **Error:** EF genera **un solo** índice: el segundo `HasIndex` sobrescribe al
  primero, y la migración sale con un único índice mal filtrado (o como `RenameIndex`).
- **Solución:** no declarar dos índices sobre la misma propiedad. Si se necesita
  consultar por grupo, el índice único parcial ya sirve (el planificador lo usa con
  el mismo predicado cuando aplica).
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-booking-blocks-tutor-proofs`).

## GOTCHA-033 — `dotnet ef migrations remove` no siempre restaura el snapshot

- **Contexto:** tras generar una migración con índices incorrectos se descartó con
  `migrations remove` y se regeneró.
- **Error:** el snapshot conservó restos del intento anterior y la nueva migración
  salió como un `RenameIndex` de un índice inexistente.
- **Solución:** verificar `git status` sobre `AuraLearnDbContextModelSnapshot.cs` y,
  si el snapshot arrastra cambios, `git checkout --` del archivo y borrar a mano el
  `.cs` + `.Designer.cs` sobrantes antes de regenerar.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-booking-blocks-tutor-proofs`).

## GOTCHA-034 — Endpoint de descarga con `Role` ampliado = fuga de datos ajenos

- **Contexto:** el tutor debía ver sus comprobantes y el endpoint era `[Authorize(Roles="Admin")]`.
- **Riesgo:** cambiar a `"Tutor,Admin"` sin más habría dejado a cualquier tutor
  descargar el comprobante de otro, porque el servicio resolvía el lote solo por id.
- **Solución:** un método con la propiedad dentro del filtro
  (`GetComprobanteForUserAsync(batchId, tutorUserId)`) y **404** para el ajeno, no 403
  (no revelar existencia). Ampliar un rol nunca es solo cambiar el atributo.
- **Aprendido en:** 2026-12-03 (plan `2026-12-03-booking-blocks-tutor-proofs`).

## GOTCHA-035 — Clave compuesta que crece con N contra una columna de longitud fija

- **Contexto:** un bloque de 1-4 sesiones generaba su clave de idempotencia concatenando
  los ids de los slots: `block-<ids>-student-<uuid>-<ts>`.
- **Error:** `reservations.idempotency_key` es `varchar(100)`. Con **1** sesión la clave
  medía ya **101** caracteres → `22001 value too long` en cada intento. La versión previa
  (`slot-`, 5 letras) daba **100 exactos**: vivía en el borde y nadie lo notó.
- **Solución:** claves de **longitud fija** (`crypto.randomUUID()`), nunca derivadas del
  número de elementos; y validar la longitud en el servicio
  (`BookingBlockLimits.MaxIdempotencyKeyLength`) para responder 422 en vez de dejar que
  Postgres devuelva un 500.
- **Por qué no lo cazaron los tests:** usaban claves cortas (`"key"`) y NSubstitute no
  aplica constraints de BD. Para columnas con límite, un test con un valor realista o una
  prueba de integración.
- **Aprendido en:** 2026-12-04 (plan `2026-12-04-booking-validation-toasts`; ADR-021).

## GOTCHA-036 — Un índice único global impide agrupar filas que comparten clave

- **Contexto:** las N reservas de un bloque comparten una sola compra y, por tanto, una
  sola clave de idempotencia.
- **Error:** `ux_reservations_idempotency_key` era único **global** → `23505 duplicate key`
  al insertar la segunda reserva del bloque (quedaba oculto detrás del error del `varchar`).
- **Solución:** índice **parcial** `WHERE booking_group_id IS NULL`; las filas de bloque
  quedan fuera de la unicidad y su idempotencia la resuelve
  `GetByBookingGroupKeyAsync` (misma clave → devuelve el bloque existente).
- **Aprendido en:** 2026-12-04 (plan `2026-12-04-booking-validation-toasts`; ADR-021).

## GOTCHA-037 — Validar el archivo sin comprobar el prefijo del dueño permite adoptar blobs ajenos

- **Contexto:** el estudiante envía la ruta de su comprobante ya subido al storage.
- **Riesgo:** validar solo tipo y tamaño deja pasar una ruta de otro usuario: bastaba
  conocer (o adivinar) un pathname para «adoptar» el comprobante de otra persona.
- **Solución:** exigir `storagePath.StartsWith($"{studentId:N}/comprobante/")`. El prefijo
  con el id del usuario es el control de acceso (mismo criterio que
  `web/app/api/blob/upload/route.ts` al firmar la subida).
- **Aprendido en:** 2026-12-04 (plan `2026-12-04-booking-validation-toasts`).

## GOTCHA-038 — Añadir un campo a un record posicional del CMS rompe todos los `new(...)`

- **Contexto:** `LandingContentDto` y compañía son `record` **posicionales**: el orden de
  parámetros es el contrato. El documento también se deserializa desde JSON, así que un orden
  distinto cambia también el mapeo.
- **Riesgo:** insertar el nodo nuevo en medio obliga a reescribir cada construcción y cada
  `with`; y si se añade **después de `UpdatedAt`**, el JSON gana un campo tras la marca de
  tiempo y las pruebas de round-trip se vuelven confusas.
- **Solución:** añadir el nodo **inmediatamente antes de `UpdatedAt`** y, cuando puede faltar
  en filas ya guardadas, normalizarlo en el servicio (`WithBlanks`) en **lectura y escritura**.
  Un campo aditivo en un documento JSON no necesita migración.
- **Aprendido en:** 2026-12-04 (plan `2026-12-04-content-editor-postular`).

## GOTCHA-039 — `TimeOnly`/`DateOnly` **envuelven**: nunca como condición de avance de un bucle

- **Contexto:** cualquier bucle que recorra horas del día (`while (t.AddHours(1) <= fin)`) o
  sume duraciones a un `TimeOnly` en `api/`.
- **Error observado:** `OutOfMemoryException` en producción. `GET /api/tutors` (anónimo) moría
  con `List.AddWithResize` dentro de `SlotGenerationService`. Con `EndLocal = 23:00`,
  `23:00.AddHours(1)` devuelve `00:00`, que sigue siendo `<= 23:00` → el bucle no terminaba.
- **Causa:** `TimeOnly` representa una hora **del día** y `Add*`/`Subtract` **dan la vuelta** a
  las 24 h (documentado por Microsoft, con `wrappedDays` como parámetro `out` en
  `AddHours(value, out int)`). No es un dato corrupto: `AvailabilityService` acepta
  `EndLocal = 23:00`, así que un horario nocturno normal lo dispara. El mismo
  `AddHours` estaba en la purga de `SlotRepository` y fallaba en el borde del día.
- **Solución:** recorrer en `TimeSpan`/minutos enteros (`for (var m = ini; m + 60 <= fin; m += 60)`
  con `TimeOnly.FromTimeSpan`) y fijar el fin en UTC (`StartAt.AddHours(1)`), no convirtiendo
  la hora local de fin. Si el horario puede cruzar medianoche, llevar el día en el `DateTime`,
  no en el `TimeOnly`. Criterios de negocio compartidos → función estática testeable
  (`SlotGenerationService.IsInsideAvailability`), no lógica duplicada en el repositorio.
- **Aprendido en:** 2026-12-04 (incidente `ERR-BE-014`, plan `2026-12-04-slot-generation-oom`).

## GOTCHA-040 — Un editor con `setState({ ...props, x })` dentro de un helper de render pierde cambios

- **Contexto:** editores grandes que delegan el formulario a una función (`renderEditor(content,
  setContent, active)`) en lugar de a un componente, con editores hijos que reciben
  `onChange={(x) => setContent({ ...content, x })}`.
- **Error observado:** en `/admin/landing`, editar un bloque descartaba lo escrito en otro, y al
  cambiar de sección el formulario **volvía a los textos anteriores**. Además el `PUT` fallaba con
  un enlace inválido que el usuario nunca tocó, porque el documento enviado mezclaba versiones.
- **Causa:** el helper devuelve elementos con closures que capturan el `content` del render en que
  se **invocó** la función. Como el árbol no se recrea por identidad de componente, esos `onChange`
  escriben sobre una copia obsoleta del documento y pisan lo demás.
- **Solución:** `setState` **funcional** en todos los handlers (`setContent(prev => ({ ...prev, x }))`)
  y convertir el helper en un componente React real para que React gestione los closures. Regla
  general: nunca cerrar sobre el estado al escribir; derivar siempre de `prev`.
- **Aprendido en:** 2026-12-05 (fix `2026-12-05-landing-save-consistency`).

## GOTCHA-041 — `fetch` del editor cacheado + caché de módulo = «el menú no cambia»

- **Contexto:** documentos de contenido compartidos entre el panel de admin y el sitio público
  (`GET /api/landing` consumido por `fetchLandingContent`, `useLandingContent` y la portada ISR).
- **Error observado:** tras guardar, el header y el pie de las demás páginas seguían mostrando el
  contenido anterior; recargar el editor mostraba datos viejos.
- **Causa:** tres cachés en serie sin invalidación: la de `fetch` de Next (sin `cache: "no-store"`),
  la variable de módulo `cached` de `useLandingContent` (nadie la resetea) y el ISR de 60 s de la
  portada (intencional).
- **Solución:** `no-store` en el GET del **editor**; llamar `refresh()` del hook compartido tras un
  guardado correcto; dejar el ISR (`LANDING_REVALIDATE_SECONDS`) solo para la portada pública.
  Regla: si un documento se edita y se consume en otro árbol de React, el guardado debe invalidar
  la caché del consumidor.
- **Aprendido en:** 2026-12-05 (fix `2026-12-05-landing-save-consistency`).

## GOTCHA-042 — Subida directa al store: la ruta devuelta no prueba que el archivo exista

- **Contexto:** subidas cliente→Blob con token firmado (`app/api/blob/upload`) donde el API solo
  recibe la referencia después.
- **Error observado:** se persistía `imagePath` y la imagen no se servía (store privado o subida
  interrumpida), sin ningún error visible al guardar.
- **Causa:** el SDK del cliente devuelve el `pathname` sin confirmación del servidor; solo la
  whitelist MIME/tamaño del token protege la escritura, no la existencia ni el tamaño real.
- **Solución:** endpoint `attach` (`POST .../attach`) que llama a `IFileStorage.GetInfoAsync` y exige
  que el tamaño y el tipo reales coincidan, y que la ruta cuelgue del usuario autenticado (mismo
  patrón que la foto del tutor). Aplicado a la imagen del hero en `LandingImageService.ConfirmAsync`.
- **Aprendido en:** 2026-12-05 (fix `2026-12-05-landing-save-consistency`).

## GOTCHA-043 — Validar una ruta de storage con la regla de enlaces la rechaza siempre

- **Contexto:** campos que guardan una **ruta de storage** (`{ownerId:N}/categoria/archivo.ext`)
  y que pasan por un validador pensado para enlaces de navegación.
- **Error observado:** el Admin subía la imagen del hero, la subida terminaba bien y al guardar
  aparecía «la imagen debe ser una ruta del almacenamiento («/…») o una URL https://…», como si
  pidiera una URL. Nunca se podía publicar una imagen subida desde archivo.
- **Causa:** `IFileStorage.SaveLandingImageAsync` devuelve `{guid:N}/landing/{archivo}` **sin barra
  inicial**, mientras que `IsAllowedNavHref` solo acepta `/…`, `#…` o `http(s)://…`; la ruta real
  no cumple ninguna y se rechaza siempre. El mensaje culpaba al usuario de no usar una URL.
- **Solución:** validador propio (`IsAllowedImagePath`) que reconoce **tres** formas: URL http(s),
  ruta interna servida por el sitio (`/…`) y ruta relativa del storage con la categoría correcta
  (`{32 hex}/landing/{archivo}`). Nunca reutilizar la regla de `href` para valores que no son
  enlaces. Regresión cubierta con `[Theory]` sobre la ruta real del storage.
- **Aprendido en:** 2026-12-05 (fix de la imagen del recuadro del hero).

## GOTCHA-044 — La vista previa de un archivo recién subido no puede depender del documento guardado

- **Contexto:** editores que suben un archivo y guardan solo la **referencia** en un documento que
  se persiste aparte (botón «Guardar cambios»).
- **Error observado:** tras subir la imagen del hero, el recuadro de vista previa quedaba roto y
  parecía que la subida había fallado, aunque la ruta ya estaba en el estado del formulario.
- **Causa:** la vista previa pedía el endpoint público, que lee la imagen **vigente del documento
  guardado**; como el documento aún no se había guardado, no había nada que servir.
- **Solución:** `URL.createObjectURL(file)` como vista previa inmediata (liberándolo al reemplazar o
  desmontar) y un aviso «Imagen subida. Pulsa Guardar cambios». Versionar la URL del endpoint por
  la ruta del storage (`?v=`) para invalidar su caché al reemplazar.
- **Aprendido en:** 2026-12-05 (fix de la imagen del recuadro del hero).

## GOTCHA-045 — Un cliente nuevo no puede crear una segunda fuente de verdad para catálogos

- **Contexto:** clientes adicionales (móvil, portal) que necesitan listas de apoyo
  —instituciones, niveles, disponibilidades, zonas horarias, materias sugeridas— que
  hasta ahora solo existían como constantes en `web/lib/data/*.ts`.
- **Error observado:** al crear la app Flutter, lo natural es copiar esas constantes
  a Dart. Quedan tres copias (web, app, backend) y añadir una institución exige
  desplegar dos clientes, con riesgo de que se desincronicen.
- **Causa:** los catálogos de apoyo nunca tuvieron dueño en el backend porque solo
  un cliente los usaba. Al aparecer el segundo, el contrato hay que fijarlo en la API.
- **Solución:** fila única `platform_catalogs` con documento JSON (mismo patrón que
  `landing_settings`, ADR-016), servida por `GET /api/catalogs` **anónimo** con
  fallback a los defaults del código. Los clientes consumen el endpoint y guardan
  una copia local **solo como fallback de red**, nunca como fuente de verdad.
  Regla: si falta un valor, se añade en `api/`, no en el cliente.
- **Aprendido en:** 2026-12-06 (ADR-023, app Flutter).

## GOTCHA-046 — `Forbid()` devuelve 403 sin cuerpo: el cliente no puede leer el error

- **Contexto:** clientes que traducen códigos de error del backend a mensajes.
- **Error observado:** al mapear `{ "error": "CODE" }`, los 403 de rol insuficiente
  llegaban con body vacío y el cliente mostraba «error desconocido» o lanzaba una
  excepción de parseo.
- **Causa:** `Forbid()` sin un esquema de autenticación que produzca un challenge
  (JWT Bearer configurado solo para validar, no para retar) responde 403 sin
  `ProblemDetails`.
- **Solución:** decidir **siempre** por el `statusCode` primero y usar el body solo
  como refinamiento: 401 → sesión, 403 → permisos, 404 → no encontrado, y solo en
  400/409/422 intentar leer `{error}` o `ProblemDetails.extensions.error`.
  Nunca asumir que un error trae cuerpo.
- **Aprendido en:** 2026-12-06 (app Flutter, `ApiClient._mapHttpError`).

## GOTCHA-047 — `flutter create` y `dart format` sobrescriben lo que el agente asume

- **Contexto:** arrancar un proyecto Flutter dentro de un monorepo existente.
- **Error observado:** `create_file` falla con «File already exists» para
  `pubspec.yaml` y `analysis_options.yaml` (los genera `flutter create`), y tras
  `dart format` el constructor de `ApiClient` quedó reformateado con la inicialización
  en línea y el campo `_dio` desapareció del bloque de declaraciones.
- **Causa:** `flutter create` ya escribió esos archivos, y `dart format` reescribe
  cualquier bloque multilínea (incluidos initializer lists largos).
- **Solución:** en un proyecto existente, **editar** (no crear) los archivos que el
  scaffolder genera; y después de cada `dart format`, volver a correr `flutter analyze`
  para detectar declaraciones que el formateador haya reordenado.
- **Aprendido en:** 2026-12-06 (scaffold de `app/`).

## GOTCHA-048 — `?? "valor-de-prueba"` en configuración de negocio es un fallback que publica datos falsos

- **Contexto:** auditar config de `api/` antes del primer despliegue real.
- **Error observado:** `Program.cs` hacía `builder.Configuration["Sinpe:ReceptorPhone"] ?? "88888888"`
  y `CreateFileStorage` caía a `LocalFileStorage` cuando faltaban las credenciales
  de Blob. Ambos son *fallbacks silenciosos*: el arranque sale bien y el daño
  aparece después (pagos a una cuenta inexistente, archivos que desaparecen al
  reciclar la instancia).
- **Causa:** tratar un valor de producción como si tuviera un default razonable.
  Un default solo es legítimo cuando el peor caso es inofensivo (p. ej. el CORS
  local en Development).
- **Solución:** resolver la config en un `record XxxSettings.Resolve(read, isDevelopment)`
  con **fail-fast** fuera de Development, y eximir solo los modos que no sirven
  tráfico (`ApplyMigrations=true`). El mensaje de la excepción debe nombrar la
  variable y el síntoma.
- **Aprendido en:** 2026-12-06 (ADR-024).

## GOTCHA-049 — `dotnet run` con `launchSettings.json` ignora `ASPNETCORE_ENVIRONMENT`

- **Contexto:** probar el arranque en `Production` para validar el fail-fast.
- **Error observado:** se exportó `ASPNETCORE_ENVIRONMENT=Production` y la app
  arrancó en `Development` (`launchSettings.json` trae su propio
  `environmentVariables`, que gana).
- **Causa:** `dotnet run` carga `launchSettings.json` por defecto y sus variables
  sobreescriben las del proceso.
- **Solución:** usar `--no-launch-profile` (o ejecutar el DLL directamente).
  Complemento: `dotnet run --project AuraLearn.Api` desde `api/` exige la ruta
  relativa correcta (`./AuraLearn.Api/AuraLearn.Api.csproj`), no solo el nombre.
- **Aprendido en:** 2026-12-06.

## GOTCHA-050 — Un `page.tsx` con `"use client"` no puede exportar `metadata`

- **Contexto:** dar título y OG propios a `/tutores` y `/tutores/[id]`.
- **Error observado:** ambas páginas eran `"use client"` (filtros, motor de
  reserva) y heredaban el título genérico del layout raíz.
- **Causa:** `metadata`/`generateMetadata` solo se exportan desde server
  components; el `"use client"` desactiva esa posibilidad.
- **Solución:** mover el contenido interactivo a un componente cliente
  (`components/tutores/tutores-directory.tsx`, `components/tutor/tutor-detail-view.tsx`)
  y dejar `page.tsx` como server component que exporte `metadata`. En rutas
  dinámicas, `generateMetadata` puede además llamar `notFound()` en la página para
  responder 404 real.
- **Aprendido en:** 2026-12-06 (ADR-024).

## GOTCHA-051 — Dos fuentes de cabeceras HTTP se desincronizan y la que pierde es la silenciosa

- **Contexto:** añadir cabeceras de seguridad al sitio.
- **Error observado:** `web/vercel.json` no tenía `headers` pero `api/vercel.json`
  sí (CORS por 3 orígenes hardcodeados), y los orígenes también vivían en
  `Cors__Origins`. Un dominio nuevo exigía tres ediciones manuales.
- **Causa:** repartir la misma configuración entre el edge y el runtime.
- **Solución:** una sola fuente por capa — `next.config.ts` para el sitio y la
  variable `Cors__Origins` para el API — y que el otro sitio sea derivado o se
  valide en CI.
- **Aprendido en:** 2026-12-06.

## GOTCHA-052 — FluentValidation registrado en DI no valida nada por sí solo

- **Contexto:** auditar el directorio; se suponía que `pageSize=500` devolvía 400.
- **Error observado:** `TutorSearchCriteriaValidator` estaba en
  `AddValidatorsFromAssemblyContaining(...)` pero **nadie lo invocaba**. Sin
  auto-validación (`AddFluentValidationAutoValidation`, que el proyecto no usa),
  registrar un validador no hace nada: `pageSize=500` se ejecutaba sin límite y el
  `sitemap.ts` recibía datos en lugar del 400 esperado.
- **Causa:** confundir "registrado en DI" con "aplicado". En este repo la
  validación es **explícita**: `AdminTutorService` y `AdminUserService` llaman a
  `validator.Validate(criteria)` como primera línea.
- **Solución:** validar en el controller o al inicio del servicio, como ya hacían
  los servicios de Admin. Si se añade auto-validación, hacerlo como cambio
  transversal con tests de todos los endpoints afectados.
- **Aprendido en:** 2026-12-06 (cierre funcional del directorio).

## GOTCHA-053 — Un filtro de UI sin parámetro en el contrato es un filtro que miente

- **Contexto:** el sidebar del directorio tenía radios de Nivel y Disponibilidad.
- **Error observado:** ambos cambiaban el estado de React, pero
  `TutorSearchParams`/`TutorSearchCriteria` no tenían esos campos: el resultado
  nunca cambiaba. El usuario creía filtrar.
- **Causa:** construir la UI antes que el contrato, sin un test que compare el
  payload enviado con lo que el backend entiende.
- **Solución:** para cada filtro, decidir explícitamente entre (a) implementarlo
  de punta a punta (campo en el DTO + query + validación) o (b) **quitarlo** de la
  UI. Nunca dejar un control que no tiene efecto. En este cierre: Disponibilidad
  se implementó contra slots reales; Nivel se eliminó porque `Tutor` no tiene el
  dato.
- **Aprendido en:** 2026-12-06.

## GOTCHA-054 — "Hoy" en un catálogo con hora local no es "hoy" en UTC

- **Contexto:** filtro de disponibilidad del directorio.
- **Error observado (evitado):** comparar `DateTime.UtcNow.Date` con
  `Slot.StartAt` desplaza el día 6 horas para Costa Rica; a las 20:00 locales
  «Hoy» pasaría a ser mañana.
- **Solución:** `AvailabilityWindow` convierte «ahora» a
  `America/Costa_Rica`, calcula el día local y devuelve los límites como
  medianoche local expresada en UTC (`TimeZoneInfo.ConvertTimeToUtc`). Los mismos
  tests cubren el caso 03:00 UTC = 21:00 del día anterior en CR.
- **Aprendido en:** 2026-12-06.

## GOTCHA-055 — `EnableRetryOnFailure` rompe los `BeginTransactionAsync` manuales

- **Contexto:** cualquier repositorio que abra una transacción explícita (reservas,
  monedero, disponibilidad, giros).
- **Error observado:** 500 `INTERNAL_ERROR` al reservar. En el log, la última
  consulta correcta y después nada; la excepción real es
  `InvalidOperationException: The configured execution strategy
  'NpgsqlRetryingExecutionStrategy' does not support user-initiated transactions`.
- **Causa:** `EnableRetryOnFailure` instala una `IExecutionStrategy` que rechaza
  operaciones dentro de una transacción abierta a mano (no puede reproducir el
  bloque completo si falla el commit).
- **Solución:** envolver el bloque en `db.Database.CreateExecutionStrategy()`
  (`ReliableTransaction.RunAsync/RunOnceAsync`); con commit ambiguo, añadir
  `verifySucceeded`. Nunca volver a `_db.Database.BeginTransactionAsync()` directo.
- **Extra:** con transacciones reales aparecen FKs que los mocks ocultaban — el
  débito del monedero debe ir **después** del insert de la reserva (`Restrict`).
- **Aprendido en:** 2026-12-06 (ERR-BE-015).

## GOTCHA-056 — Iconos de `web/`: archivos de convención vs `metadata.icons`

- **Contexto:** cambiar el favicon o los iconos de app en `web/`.
- **Error observado:** (a) el `favicon.ico` seguía siendo el de
  `create-next-app` aunque hubiera `icon.tsx`; (b) declarar `metadata.icons` en
  `layout.tsx` genera `link` duplicados; (c) al derivar alpha de un PNG con
  fondo claro, el monograma desaparece.
- **Causa:** Next 16 emite `rel="icon"`/`rel="apple-touch-icon"` desde los
  archivos `app/favicon.ico`, `app/icon.png` y `app/apple-icon.png` (con hash de
  caché), y `metadata.icons` se suma a esos `link` en lugar de reemplazarlos. El
  alpha por mezcla aplicada a todo el tile interpreta el blanco del glifo como
  "más allá del azul" y lo deja fuera.
- **Solución:** un solo origen de verdad — archivos de convención en `app/` +
  `public/icons/*` para el manifest (URLs estables, sin hash). Generar con
  `npm run icons` (`web/scripts/generate-icons.mjs`): bounding box del tile,
  **flood fill desde los bordes** para descartar el lienzo y cobertura
  fraccional solo en el anillo del borde, con des-premultiplicado del color.
  `apple-icon` va a sangre porque iOS aplica su propia máscara.
- **Aprendido en:** 2026-12-08 (v0.32.0).

## GOTCHA-057 — La marca estaba copiada a mano en cuatro sitios

- **Contexto:** cambiar el logo, el monograma o el nombre de la marca en `web/`.
- **Error observado:** `/login` y `/registro` mostraban un monograma «T» fijo
  mientras el header mostraba otra cosa; editar `brandLetter`/`brandName` en
  `/admin/landing` no cambiaba las pantallas de acceso, y el mismo markup
  (`h-8 w-8 rounded-md bg-gradient-to-br from-primary…`) aparecía duplicado en
  header, footer, login y registro.
- **Causa:** no existía un componente de marca; cada pantalla replicaba el
  markup y escribía la letra a mano.
- **Solución:** `web/components/landing/brand-logo.tsx` (`BrandLogo`, sin
  `"use client"` para servir también en server components) con `size` `sm`/`lg`
  y `stacked`. Toda pantalla que muestre la marca lee `chrome.nav` de
  `landing_settings` (client vía `useLandingContent`, server vía
  `getLandingContent`). Nunca escribir la letra ni el nombre a mano.
- **Aprendido en:** 2026-12-08 (v0.33.0).

## GOTCHA-058 — Google OAuth rechaza los navegadores de Playwright

- **Contexto:** automatizar cualquier flujo detrás de Google (login, Drive, Meet)
  desde un script de Playwright.
- **Error observado:** la pantalla de Google responde «No puedes acceder / Es
  posible que no sean seguros este navegador o la app» y el script se queda
  esperando indefinidamente.
- **Causa:** Playwright lanza Chrome con `--enable-automation`, lo que deja
  `navigator.webdriver = true`; Google lo trata como navegador no confiable.
- **Solución:** `chromium.launchPersistentContext(dir, {
  ignoreDefaultArgs: ["--enable-automation"],
  args: ["--disable-blink-features=AutomationControlled"] })` y
  `channel: "chrome"` (Chrome instalado, no el Chromium empaquetado). El login
  sigue siendo **manual**: el script sondea `localStorage` y espera. Verificado
  con `navigator.webdriver === false`. Alternativa si persiste: lanzar el Chrome
  del usuario con `--remote-debugging-port=9222` y `connectOverCDP`.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.1).

## GOTCHA-059 — Los roles del JWT son `Estudiante`/`Tutor`/`Admin`, no `student`/`tutor`/`admin`

- **Contexto:** cualquier script, test o herramienta fuera de `web/` que compare
  el rol de `localStorage["auralearn.auth"]` o del claim del JWT.
- **Error observado:** el capturador esperaba `student`, la sesión real era
  `Estudiante`, y nunca detectaba el login (10 minutos de espera silenciosa).
- **Causa:** el backend emite los roles del enum `Role` con su nombre C#
  (`Estudiante`, `Tutor`, `Admin`); los nombres de grupo de la herramienta no
  tienen por qué coincidir.
- **Solución:** mapear grupo → rol real (`GROUP_AUTH = { student: "Estudiante",
  … }`) y comparar con `===` sin `toLowerCase`. Si la comparación falla, la
  herramienta debe decir qué rol vio en vez de esperar.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.1).

## GOTCHA-060 — La portada publicada no tiene todos los `id` de `web/`

- **Contexto:** enlazar anclas de la portada (`#disciplinas`, `#catalogo`,
  `#ser-tutor`) desde documentación, emails o el CMS.
- **Error observado:** `document.querySelector("#disciplinas")` devuelve `null`
  en producción y la captura sale idéntica a la anterior.
- **Causa:** el CMS (`landing_settings.sections`) permite desactivar secciones;
  en producción `disciplines`, `mentors`, `testimonials` y `tutorCta` están
  ocultas, así que su markup (y su `id`) no se renderiza.
- **Solución:** no asumir anclas. Localizar la sección por el texto de su
  encabezado (`h2`) y verificar que el `scrollY` cambió antes de capturar;
  comprobar los `id` reales con un `goto` + `evaluate`. Además `/panel` no es una
  pantalla propia: redirige por rol y duplica la captura del destino.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.1).

## GOTCHA-061 — Texto invisible en el PDF: `opacity: 0` no se pinta

- **Contexto:** localizar un encabezado en el PDF impreso (índice numerado,
  anclas internas) buscando su texto en la capa de texto.
- **Error observado:** los marcadores inyectados con `opacity: 0` no aparecían:
  `0/51` títulos localizados, todos «—» en el índice.
- **Causa:** Chrome omite del PDF los nodos con `opacity: 0` (y `display: none`,
  `visibility: hidden`): no llegan a la capa de texto que lee `pdfjs-dist`.
- **Solución:** pintar el marcador en **blanco sobre papel blanco**
  (`color: #ffffff; font-size: 5pt; line-height: 0`). Se imprime invisible pero
  existe en la capa de texto → `51/51`. Verificar siempre releyendo el PDF
  generado, no el HTML.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.2).

## GOTCHA-062 — `<hr>` y párrafos sueltos generan páginas en blanco

- **Contexto:** CSS de impresión con `h2 { page-break-before: always }`.
- **Error observado:** páginas 24 y 25 del manual con una sola línea
  («Manual de usuario · 24 / 47») y nada más.
- **Causa:** el `---` del Markdown se convierte en `<hr>` y el párrafo
  `.chapter-mark` quedaba solo al final de una página; el `h2` siguiente, que
  rompe página, generaba otra. Dos saltos seguidos = página vacía.
- **Solución:** `hr { display: none }` (los capítulos ya llevan su línea) y la
  marca del capítulo como `h2::before` con `background-image`, no como `<p>`
  hermano. Auditar siempre con el conteo de caracteres por página de `pdfjs`.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.2).

## GOTCHA-063 — Backticks dentro de un template literal de CSS rompen el script

- **Contexto:** comentarios CSS dentro de `` const CSS = ` … ` ``, en
  `docs/manual/scripts/build-pdf.mjs`.
- **Error observado:** `SyntaxError: Unexpected identifier 'opacity'` al ejecutar
  `node scripts/build-pdf.mjs`; el archivo no compilaba.
- **Causa:** los comentarios del CSS citaban `` `opacity: 0` `` y
  `` `display: none` ``; el backtick **cierra** el template literal y el resto
  se interpreta como JavaScript.
- **Solución:** dentro de un template literal de CSS no usar backticks, ni en
  comentarios. `node --check` antes de cada corrida lo detecta al instante.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.2).

## GOTCHA-064 — Un `margin` en el hijo pierde contra la regla del contenedor

- **Contexto:** indentar los submenús del índice del PDF (`.toc-h3`) sin tocar
  los capítulos (`.toc-h2`).
- **Error observado:** `left` idéntico (0 px) en capítulos y subsecciones; el
  índice salía plano pese a declarar `.toc-h3 { margin-left: 14mm }`.
- **Causa:** `.toc-list li { margin: 0 0 2.4mm }` tiene especificidad (0,1,1) y
  `.toc-h3 { margin-left }` solo (0,1,0): la regla del contenedor gana y anula
  el margen del hijo.
- **Solución:** subir la especificidad con el contenedor:
  `.toc-list .toc-h3 { margin-left: 14mm }` (y `.toc-list .toc-h2 { margin-left: 0 }`
  para dejarlo explícito). Verificar con `getBoundingClientRect().left`, no a ojo.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.3).

## GOTCHA-065 — `border-bottom: dotted` no son puntos de índice

- **Contexto:** separar el título de la página en el índice del PDF con una línea
  de puntos, como en un índice impreso.
- **Error observado:** el separador salía como una **línea continua fina**, no
  como `......`, y el número quedaba pegado al borde del texto.
- **Causa:** `border-bottom: dotted` dibuja guiones de 1 px del color del borde;
  a 0.5 pt parece una línea. Además, al ir en `li::after` no comparte el flujo
  del enlace y no hay forma de controlar el ancho.
- **Solución:** un `span.toc-leader` real con `flex: 1 1 auto; overflow: hidden`
  y un `::before` con una cadena larga de puntos. El recorte del `overflow` la
  adapta al ancho disponible sin medir caracteres ni usar `leader()` (CSS
  Generated Content, que Chrome no implementa).
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.3).

## GOTCHA-066 — `::before` con `display: block` apila el título debajo del logo

- **Contexto:** cabecera de capítulo con la marca a la izquierda y el título al
  lado, no debajo.
- **Error observado:** el logo ocupaba un renglón propio y el `h2` caía en la
  línea siguiente, gastando 9 mm de alto por capítulo.
- **Causa:** la marca se generaba con `h2::before { display: block }`, que por
  definición ocupa todo el ancho y fuerza un salto de línea antes del texto.
- **Solución:** `h2 { display: flex; align-items: baseline; gap: 3.5mm }` y la
  marca como flex item (`flex: 0 0 auto; width/height: 9mm; align-self: center`
  con `background-image`). El título queda a la derecha y la marca se centra
  respecto a la línea base.
- **Aprendido en:** 2026-12-08 (`docs/manual`, v0.33.3).

## GOTCHA-067 — `searchParams` es `Promise` en Next 16 y hace la ruta dinámica

- **Contexto:** que `/tutores` arrancara con los filtros que el usuario escribió
  en el buscador de la portada.
- **Error observado (dos formas):**
  1. Leer `props.searchParams` de forma síncrona rompe el tipado (`Promise<…>`) y
     el valor llega `undefined` en runtime.
  2. Leerlos con `useSearchParams()` en el componente cliente exige un límite de
     `<Suspense>` y provoca el error de prerender.

- **Solución:** declarar el `page.tsx` como `async` y `await searchParams`, parsear
  allí con un codec puro (`lib/tutores/search-params.ts`) y pasar el resultado al
  cliente como `initialFilters`. Confirmado en
  `web/node_modules/next/dist/docs/01-app/03-api-reference/03-file-conventions/page.md`.
- **Efecto colateral aceptado:** la ruta deja de ser estática (`○` → `ƒ`). Si el
  SEO o el coste de Vercel importan, medir antes.
- **Aprendido en:** 2026-12-08 (`web/app/tutores/page.tsx`, v0.34.0).

## GOTCHA-068 — Un ctor de `Application` con dependencia nueva rompe tests a mano

- **Contexto:** `ReservationService` necesitaba leer la cuenta SINPE de BD, así que
  ganó `ISinpeAccountRepository` como último parámetro.
- **Error observado:** 7 errores `CS7036` en **5 archivos** de tests que construyen
  el servicio directamente (`ReservationServiceTests` ×2, `ReservationBlockTests`,
  `BookingValidationTests` ×2, `ReservationCompletionTests` ×2).
- **Solución:** centralizar el doble en `TestSinpeAccounts` (`Empty()` = sin fila,
  conserva el comportamiento previo; `With(...)` = fila configurada). Al añadir
  dependencias al ctor, actualizar los 5 sitios en el mismo commit.
- **Regla general:** si el servicio se construye a mano en tests, una dependencia
  nueva es un cambio de contrato de test, no solo de producción.
- **Aprendido en:** 2026-12-08 (`api/AuraLearn.Application/Services/ReservationService.cs`, v0.34.0).

## GOTCHA-069 — `setState` en `useEffect` para re-sincronizar props: error de lint

- **Contexto:** el formulario del panel SINPE debía reflejar el estado canónico que
  devuelve el servidor después de guardar.
- **Error observado:** `react-hooks/set-state-in-effect` (error, no warning):
  «Avoid calling setState() directly within an effect».
- **Solución:** patrón «adjust state during render» de la documentación de React:
  guardar la prop anterior en un `useState` y, si cambió, `setForm(...)` durante el
  render. Mismo enfoque que `profile-form.tsx` con `lastProfile`.
- **Aprendido en:** 2026-12-08 (`components/admin/sinpe-account-form.tsx`, v0.34.0).

## GOTCHA-070 — El Proxy (antes middleware) NO puede borrar cabeceras de `next.config.ts`

- **Contexto:** el add-on de Google Meet necesita que `/meet/*` se pueda incrustar en
  `meet.google.com`, pero `next.config.ts` envía `X-Frame-Options: DENY` y
  `frame-ancestors 'none'` a todo el sitio.
- **Error observado:** con `web/proxy.ts` (matcher `/meet/:path*`),
  `response.headers.delete("x-frame-options")` no tiene efecto: la cabecera sigue
  llegando. En cambio `response.headers.set(...)` **sí** se aplica.
  Verificado con `curl -sI http://localhost:3111/meet/sidepanel`.
- **Causa:** Next aplica las cabeceras de `headers()` en el router; el Proxy sólo
  *añade/sobrescribe* las suyas sobre la respuesta. El borrado no se propaga a la
  cabecera ya impuesta por la configuración.
- **Solución:** no usar el Proxy para esto. En `next.config.ts`, excluir la ruta con
  un lookahead negativo en la regla general —`source: "/((?!meet).*)"`— y añadir una
  regla propia para el add-on con las mismas cabeceras **sin** `X-Frame-Options` y con
  `Content-Security-Policy: frame-ancestors …` **enforzada** (en `Report-Only` no
  bloquea). `X-Frame-Options` no admite ningún valor que permita un ancestro externo
  (`ALLOW-FROM` está deprecado), así que omitirla es la única salida.
- **Aprendido en:** 2026-12-09 (`web/next.config.ts`, `docs/plans/2026-12-09-pizarra-meet`).

## GOTCHA-071 — `source: "/meet/:path*"` no coincide en `headers()` (path-to-regexp 8)

- **Contexto:** declarar la regla de cabeceras del add-on como
  `source: "/meet/:path*"` en `next.config.ts`.
- **Error observado:** la regla se ignoraba en silencio: `/meet/sidepanel` respondía sin
  ninguna cabecera de las declaradas (ni CSP ni `nosniff`), mientras el resto del sitio
  seguía correcto.
- **Causa:** con path-to-regexp 8 (Next 16.3.6) el modificador `*` sobre un parámetro no
  produjo coincidencia en `headers()`, aunque la documentación muestre `/blog/:slug*`.
- **Solución:** usar la ruta exacta y la forma regex:
  `{ source: "/meet" }` + `{ source: "/meet/(.*)" }`, compartiendo el mismo array de
  cabeceras. Verificar siempre con `curl -sI` sobre la ruta nueva **y** sobre una ruta de
  control (`/`), porque un fallo aquí quita cabeceras sin dar ningún error de build.
- **Aprendido en:** 2026-12-09 (`web/next.config.ts`, v0.35.0).

## GOTCHA-072 — Reutilizar `joinWindow` para otra ventana temporal devuelve «unavailable»

- **Contexto:** el panel lateral del add-on debía listar las sesiones con la pizarra
  abierta. Se reutilizó `joinWindow(status, meetLink, startAt, endAt)` de
  `web/lib/sessions.ts` filtrando por `=== "open"`.
- **Error observado:** 13 minutos antes de una sesión confirmada el panel decía «No
  tienes sesiones abiertas ahora». Ninguna reserva pasaba el filtro.
- **Causa:** `joinWindow` incluye **dos** condiciones: la ventana temporal **y** que
  exista `meetLink` (`if (status !== "Confirmed" || !meetLink) return "unavailable"`).
  Con Google Calendar deshabilitado no hay enlace, así que devolvía `unavailable` para
  todo. Esa función responde a «¿puedo mostrar el botón de Meet?», no a «¿está abierta
  la pizarra?».
- **Solución:** no reutilizar helpers de otra feature aunque la firma encaje. La pizarra
  tiene su propio `whiteboardWindow(status, startAt, endAt)` en el mismo módulo, espejo
  de `WhiteboardRoomService` (15 min antes, 2 h después), **sin depender** del enlace.
  Regla general: si el nombre del helper menciona una entidad (`join`, `meet`), no
  sirve para otra aunque los parámetros coincidan.
- **Aprendido en:** 2026-12-09 (`web/lib/sessions.ts`, `components/meet/side-panel.tsx`, v0.36.0).

## GOTCHA-073 — Exigir identidad de Firebase a *los dos* lados bloquea la sala del que sí la tiene

- **Contexto:** al abrir la pizarra, el API resolvía las dos identidades (estudiante y
  tutor) y exigía ambas para escribir el *grant*.
- **Error observado:** `POST /api/whiteboard/rooms` → **422** con
  `WHITEBOARD_ACCOUNT_NOT_LINKED` aunque quien abría era el estudiante, con cuenta de
  Google correcta. Inmediatamente después, la misma llamada devolvía **500**.
- **Causa:** (a) los tutores del seed no tienen `User.UserId`, así que su
  `ExternalSubject` es `null`; exigir el vínculo del otro participante rechazaba la
  petición por un lado que ni siquiera estaba pidiendo entrar. (b) El 500 era distinto:
  `RSA.ImportFromPem` lanza `ArgumentException` (no `CryptographicException`) cuando la
  clave no es PEM válida —el caso real de pegar el JSON con los `\n` mal escapados— y
  solo se capturaba la segunda, así que la excepción subía sin control.
- **Solución:** el **solicitante siempre entra** (ya se validó que es partícipe); el otro
  lado solo si tiene identidad vinculada. No debilita la autorización: `participants`
  solo contiene gente que el servicio ya confirmó. Y capturar
  `CryptographicException | ArgumentException | FormatException` al importar la clave,
  devolviendo `503 WHITEBOARD_STORE_UNAVAILABLE` en vez de un 500 opaco.
- **Regla:** un 422 significa «tu petición no es válida». Un fallo de credencial o de red
  del servidor **no** es 422; es 503. Mezclarlos hace que el cliente muestre el mensaje
  equivocado.
- **Aprendido en:** 2026-12-09 (`WhiteboardRoomService.ResolveParticipantsAsync`,
  `FirebaseRealtimeDatabaseClient.CreateAssertion`, v0.36.0).

## GOTCHA-074 — Una service account en variable de entorno llega con `\n` literales

- **Contexto:** pegar el JSON de la service account de Firebase en
  `Firebase__ServiceAccountJson` (proyecto `api` de Vercel).
- **Error observado:** el arranque registra
  `[auralearn] Pizarra realtime en https://… (proyecto tuthoras)` —parece correcto— pero
  al abrir una sala el endpoint devuelve `503 {"error":"WHITEBOARD_STORE_UNAVAILABLE"}`.
  Antes de capturar la excepción era un 500 sin mensaje.
- **Causa:** al copiar el JSON ya escapado, los saltos de línea quedan **doblemente
  escapados**: el valor contiene la secuencia literal `\` + `n` en vez de saltos reales.
  `RSA.ImportFromPem` lanza `ArgumentException` y la firma falla. La validación de
  arranque no lo detectaba porque solo comprobaba que el texto contenía
  «BEGIN PRIVATE KEY», que sigue siendo cierto.
- **Solución:** `NormalizePrivateKey` en `FirebaseRealtimeDatabaseSettings` convierte
  `\n` literales en saltos reales (un PEM válido siempre los tiene, así que el
  reemplazo es inocuo). Además el cliente RTDB recibe un `ILogger`: un 401 del canje
  OAuth o del `PUT` ahora deja el cuerpo de la respuesta en el log en vez de un 503 mudo.
- **Regla:** cualquier secreto multlínea (PEM, JSON con claves) debe normalizarse al
  leerlo, y el fallo debe dejar rastro. Un `503` sin log es un ticket de soporte.
- **Aprendido en:** 2026-12-09 (`FirebaseRealtimeDatabaseSettings.NormalizePrivateKey`,
  `FirebaseRealtimeDatabaseClient`, v0.36.0). Test:
  `Clave_con_saltos_doblemente_escapados_se_normaliza_y_firma`.

## GOTCHA-075 — La REST de Realtime Database exige **dos** scopes, no uno

- **Contexto:** firmar el JWT de service account para escribir en RTDB desde .NET
  (flujo «JWT bearer» contra `oauth2.googleapis.com/token`).
- **Error observado:** `POST /api/whiteboard/rooms` → `503
  WHITEBOARD_STORE_UNAVAILABLE`, con la clave ya normalizada y el canje aparentemente
  correcto.
- **Causa:** el claim `scope` pedía solo `https://www.googleapis.com/auth/firebase.database`.
  La documentación de *REST API authentication* lista **dos scopes requeridos**:
  `firebase.database` **y** `userinfo.email`. Con uno solo, el token no autoriza la
  escritura y el `PUT` responde 401. Adicionalmente `JwtSecurityToken` emite
  `nbf`/`exp` pero **no** `iat`, y el flujo JWT bearer de Google espera las tres.
- **Solución:** const `DatabaseScopes` con los dos scopes separados por espacio en un
  único claim `scope`, más `iat` explícito. Y **`ProbeAsync`** +
  `GET /api/whiteboard/diagnostics` (Admin): devuelve `NO_CONFIG`, `KEY_NOT_PEM`,
  `OAUTH_REJECTED` o `WRITE_REJECTED`, que es la diferencia entre depurar en 30 s o
  en 30 minutos.
- **Regla:** al integrar un servicio de Google por REST, copiar la lista de scopes de
  la sección «Generate an access token» **literal**, no deducir el mínimo.
- **Aprendido en:** 2026-12-09 (`FirebaseRealtimeDatabaseClient.DatabaseScopes`, v0.36.0).

## GOTCHA-076 — `createAddonSession` solo admite **una** sesión por frame

- **Contexto:** add-on de Meet con dos motivos legítimos para pedir la sesión en el
  mismo frame: montar la vista (para señalar que terminó de cargar) y actuar sobre ella
  (`startActivity` en el panel, `getActivityStartingState` en el escenario).
- **Error observado:** `Meet Add-on SDK error: The addon session has already been
  created. - Only instantiate the AddonSession once.` El panel quedaba inservible al
  pulsar «Abrir pizarra».
- **Causa:** `createAddonSession()` es de un solo uso por frame. React en modo estricto
  ejecuta los efectos dos veces, así que **incluso una sola llamada en un effect** puede
  duplicarse. No es un problema de «acordarse de no llamar dos veces».
- **Solución:** memoizar el *promise* en un módulo (`web/lib/meet-addon.ts`):
  `getAddonSession`, `getSidePanelClient`, `getMainStageClient`. La primera llamada crea
  y las demás reciben la misma promesa, lo que también cubre llamadas concurrentes.
  Cada frame (panel y escenario) es un iframe distinto con su propio bundle, así que la
  caché es por frame por construcción.
- **Regla:** ningún SDK con inicialización de un solo uso debe instanciarse desde un
  componente. Envolverlo en un accesor idempotente.
- **Aprendido en:** 2026-12-09 (`web/lib/meet-addon.ts`, v0.36.0).

## GOTCHA-077 — `mainStageUrl` debe salir de `window.location.origin`, no de una variable

- **Contexto:** `startActivity({ mainStageUrl })` en el panel lateral del add-on.
- **Error observado:** `Meet Add-on SDK error: Origin of the ActivityStartingState
  iframeURLs does not match the origin of the URLs provided in the Add-on manifest.`
  La actividad no abría.
- **Causa:** la URL se construía con `getSiteUrl()` (`NEXT_PUBLIC_SITE_URL`). El SDK
  exige que ese origen coincida **exactamente** con uno de `addOnOrigins` del manifest;
  la variable puede apuntar a `www.` mientras el manifest declara el apex, o faltar y
  caer al dominio por defecto. Cualquier desajuste rompe la validación.
- **Solución:** `getAddonOrigin()` = `window.location.origin`, y `getMainStageUrl()` =
  `` `${getAddonOrigin()}/meet/mainstage` ``. El frame **ya está incrustado**, así que
  su propio origen es por definición uno de los permitidos —Google no habría cargado
  el panel si no estuviera en `addOnOrigins`— y es la única fuente de verdad que no
  exige coordinar variables con la consola.
- **Regla:** cuando un SDK valide «mismo origen», derivarlo del frame en ejecución, no
  de configuración de despliegue.
- **Aprendido en:** 2026-12-09 (`web/lib/meet-addon.ts`, `side-panel.tsx`, v0.36.0).

## GOTCHA-078 — Un 400 vacío de `[ApiController]` es indepurable desde la UI

- **Contexto:** `POST /api/whiteboard/rooms` con un `record` de un solo campo
  (`Guid ReservationId`).
- **Error observado:** **400 Bad Request** con cuerpo vacío. La UI solo pudo mostrar
  «No se pudo completar la operación de la pizarra»: el código HTTP llegaba, la causa no.
- **Causa:** `[ApiController]` corta la petición antes de entrar al action cuando el body
  no enlaza —campo ausente o nombre distinto— y responde 400 sin detalle. Con un DTO de
  un único campo obligatorio, cualquier desajuste de nombre entre cliente y servidor se
  convierte en un fallo ciego, y diagnosticarlo cuesta un ciclo de deploy.
- **Solución:** DTO con **alias opcionales** (`ReservationId?`, `RoomId?` + `ResolveId()`),
  chequeo explícito de `ModelState` que devuelve `{ error, details[] }`, y el cliente
  envía los dos nombres a la vez. Un identificador ausente pasa a ser **422 con código**
  (`WHITEBOARD_INVALID_REQUEST`) en lugar de un 400 mudo.
- **Regla:** ningún endpoint nuevo con body debe depender del nombre exacto de un campo
  para dar un error legible. Si el fallo de enlace es posible, hay que hacerlo explícito.
- **Aprendido en:** 2026-12-09 (`WhiteboardController.Create`, `CreateWhiteboardRoomRequest`,
  v0.36.0).

### Revisión 2 (2026-12-09) — el 400 tenía dos causas y la segunda era silenciosa

Al añadir detalle al 400 aparecieron **dos** fallos distintos superpuestos:

1. **El `record` seguía siendo posicional.** Con `record (Guid? A = null, Guid? B = null)`
   System.Text.Json **no** enlaza por nombre: intenta convertir el objeto JSON entero en el
   valor del parámetro y falla con `The JSON value could not be converted to
   CreateWhiteboardRoomRequest. Path: $.reservationId`, además de marcar `request` como
   ausente. Un record con parámetros opcionales **no** es un DTO de enlace seguro.
2. **El formato del GUID.** El identificador estaba tipado `Guid?`, pero el `roomId` que
   emite el propio API es `reservation.Id.ToString("N")` (32 caracteres, sin guiones) y
   viaja así en el `additionalData` del add-on. El convertidor de `Guid` de System.Text.Json
   **solo acepta formato `"D"`**: `The JSON value is not in a supported Guid format`.
   Arreglar solo la aridad habría movido el 400 al siguiente deploy.

- **Regla nueva (la importante):** si el servidor **emite** un identificador, debe existir
  un test de **ida y vuelta** (serializar → deserializar) que lo vuelva a enlazar. Elegir
  `ToString("N")` por compactitud de la clave del transporte sin comprobar el *binder* es
  exactamente el hueco por donde entró este bug.
- **Regla:** los tests de controller/servicio **no** cubren el *model binding*: construyen
  el DTO ya materializado y se saltan System.Text.Json. Hace falta un test que deserialice
  JSON con `new JsonSerializerOptions(JsonSerializerDefaults.Web)`.
- **Regla:** DTO de entrada = `sealed class` con `{ get; init; }` + `string?` para
  identificadores, normalizados con `Guid.TryParse` (acepta `D`, `N`, `B`, `P`) y
  rechazando `Guid.Empty`.
- **Regla:** `InvalidModelStateResponseFactory` en `Program.cs` para que el 400 también
  respete el contrato `{ error }` del repo en lugar de devolver `ProblemDetails`.
- **Aprendido en:** 2026-12-09 (`WhiteboardDto.cs`, `Program.cs`,
  `WhiteboardRequestBindingTests.cs`, 500 tests).


## GOTCHA-079 — Un diagnóstico que solo mira una de dos cadenas miente por omisión

- **Contexto:** `GET /api/whiteboard/diagnostics` comprobaba la cadena
  service account → OAuth → escritura de RTDB, y respondía `status: "OK"`.
- **Síntoma:** con `status: "OK"`, dibujar funciona y **«Guardar pizarra» devuelve
  500**: falta la tabla `whiteboard_sessions`.
- **Causa:** el transporte realtime y la persistencia del cierre son **dos** cadenas
  independientes. Un diagnóstico que solo verifica una de ellas convierte un fallo
  real en un «todo bien».
- **Solución:** el endpoint reporta `persistence: "OK" | "TABLE_MISSING"` además del
  `status` del transporte, y la comprobación vive en
  `IWhiteboardSessionRepository.IsAvailableAsync` (`AnyAsync` con `catch` de
  `PostgresException` — `42P01` es un «no» legítimo, no un fallo).
- **Regla:** un endpoint de diagnóstico debe cubrir **todo** lo que el flujo necesita,
  incluidas las migraciones. Y si el chequeo puede fallar por estado esperado, el
  `catch` va dentro del puerto, no en el controller.
- **Regla (despliegue):** las reglas de RTDB **no** requieren la Firebase CLI: basta
  firmar un JWT RS256 con la service account del API y hacer `PUT` a
  `/.settings/rules.json`. `firebase/deploy-rules.mjs` lo hace y **relee** para
  comparar con el archivo, porque un `200` no garantiza que producción quedó igual.
- **Aprendido en:** 2026-12-09 (`WhiteboardController.Diagnostics`,
  `firebase/deploy-rules.mjs`, v0.37.0).

## GOTCHA-080 — `auth.currentUser` síncrono tras un salto de marco devuelve `null`

- **Contexto:** pizarra de Meet. El panel lateral (`sidepanel`) hace el login de
  Firebase; el escenario principal (`mainstage`) es **otro frame** y solo lee la
  sesión ya persistida.
- **Síntoma:** la pizarra se abre, el lienzo se ve, pero **no se puede dibujar**: no
  aparece ningún trazo y el contador se queda en «0 evento(s)». **Ningún error** en
  pantalla; la consola del iframe tampoco muestra `PERMISSION_DENIED`.
- **Causa:** `setUid(getAuth().currentUser?.uid)` se evaluaba **una vez, de forma
  síncrona**, al montar el frame. `currentUser` es `null` hasta que el SDK termina de
  restaurar la sesión persistida (IndexedDB) y esa restauración es **asíncrona**. El
  `uid` quedaba `null` para siempre. Como `send()` empezaba con
  `if (!db || !room || !uid) return;`, cada trazo se descartaba **en silencio**. El
  canvas solo pintaba lo que llegaba por `onChildAdded`, así que el fallo era
  indistinguible de «no estoy dibujando bien».
- **Pista que delata el diagnóstico:** la suscripción `onChildAdded` **sí** funciona
  (no hay error de reglas) porque cuando se ejecuta, la sesión ya está hidratada. Es
  decir: el transporte está bien y el único dato obsoleto es el `uid` capturado.
- **Solución:** `waitForFirebaseUid()` en `web/lib/firebase.ts`, basado en la
  **primera emisión** de `onAuthStateChanged` con timeout. El main stage hace `await`
  y, si no hay sesión, muestra un error accionable en vez de un lienzo inerte.
  Además `send()` devuelve `boolean` y publica el motivo; el canvas pinta el trazo
  **en local de forma optimista** para que el lápiz responda al instante.
- **Regla:** en un marco que no hizo el login, **nunca** leer `currentUser` de forma
  síncrona. La sesión se espera (`onAuthStateChanged`) o se propaga explícitamente.
- **Regla:** una guarda que hace `if (!dep) return;` en un camino de usuario debe
  **exponer** el motivo. Un retorno silencioso convierte un bug de 30 segundos en una
  sesión de diagnosis.
- **Regla:** un canvas colaborativo debe pintar en local antes de confirmar el envío.
  Si solo pinta el eco del servidor, cualquier fallo de escritura se ve como «no
  funciona el dibujo» y no como «no se está sincronizando».
- **Aprendido en:** 2026-12-09 (`web/lib/firebase.ts`, `main-stage.tsx`,
  `use-whiteboard.ts`, `whiteboard-canvas.tsx`, v0.37.1).

## GOTCHA-083 — `min-h-dvh` dentro de un iframe de Meet genera scroll

- **Contexto:** add-on de la pizarra. El layout de `/meet` declaraba `min-h-dvh` y el
  main stage usaba `flex flex-1 flex-col` sin `min-h-0`.
- **Síntoma:** la pizarra aparecía cortada y con barra de scroll dentro del marco de
  Meet; el lienzo no cabía en la ventana.
- **Causa:** cuatro eslabones de la misma cadena.
  1. `min-h-dvh` **crece** con el contenido: no fija la altura, solo pone un mínimo. El
     objetivo era «que llene el marco», no «que pueda crecer».
  2. En flexbox el tamaño mínimo de un hijo es su **contenido** (`min-height: auto`).
     Sin `min-h-0`, un `flex-1` con un canvas dentro no encoge: empuja.
  3. Un `<canvas>` es un elemento **inline** y deja un hueco de línea (~4 px) bajo él.
     Suficiente para desbordar un marco ajustado.
  4. La barra de herramientas con `flex-wrap` no cedía espacio: en una ventana
     estrecha ocupaba tres filas y aplastaba el lienzo.
- **Solución:** `h-dvh overflow-hidden` en el layout; `min-h-0` en cada contenedor flex
  intermedio; canvas `absolute inset-0 block` dentro de un padre `relative min-h-0
  flex-1`; barra compacta con `sm:` y enlaces que se ocultan en pantallas pequeñas.
  El panel lateral mantiene `overflow-y-auto` **interno** para no recortar sesiones.
- **Regla:** en un iframe, la altura se **fija** (`h-dvh`), no se deja como mínimo.
  Y todo `flex-1` que deba encoger necesita `min-h-0` en su padre **y** en sí mismo.
- **Regla:** un canvas dentro de un layout flex va `block` o `absolute inset-0`; nunca
  inline, porque el hueco de línea rompe el ajuste por unos píxeles que nadie ve.
- **Aprendido en:** 2026-12-09 (`app/meet/layout.tsx`, `main-stage.tsx`,
  `whiteboard-canvas.tsx`, `whiteboard-toolbar.tsx`, v0.38.1).

## GOTCHA-081 — Un canvas incremental no admite goma, deshacer ni resize

- **Contexto:** pizarra de Meet. El lienzo pintaba cada trozo **una sola vez** y lo
  anotaba en un `Set` para no repetirlo.
- **Síntoma:** al pedir goma y deshacer, no había forma de implementarlas; y al
  redimensionar la ventana el trazo se deformaba (el canvas tenía `width={1600}
  height={900}` fijos y el CSS lo estiraba).
- **Causa:** el canvas era el **almacén** del dibujo, no su proyección. Sin fuente de
  verdad no se puede despintar (goma), ni deshacer, ni repintar al cambiar el tamaño.
- **Solución:** **modelo de escena** (`web/lib/whiteboard-scene.ts`).
  `buildScene(log)` → objetos con flag `hidden`; `renderScene` limpia y dibuja. El log
  append-only es la única fuente de verdad y goma/deshacer son operaciones
  **aditivas** (`hide`/`show`), así convergen entre pares sin estado mutable.
- **Regla:** si el lienzo debe soportar goma, deshacer o cambio de tamaño, el bitmap
  es una **proyección**, nunca el estado. Pintado incremental solo vale para un
  lienzo de una sola pasada y sin edición.
- **Regla:** al acoplar el canvas al contenedor, el *backing store* va a
  `tamaño CSS × devicePixelRatio` y el contexto se escala con `setTransform`. Cambiar
  `canvas.width` borra el contenido **y reinicia la transformación**: hay que
  reaplicarla y repintar en cada resize.
- **Regla:** limpiar y dibujar son operaciones distintas. Con dos capas (escena +
  trazo en curso), una función que limpia dentro borra la capa anterior.
- **Aprendido en:** 2026-12-09 (`whiteboard-scene.ts`, `whiteboard-canvas.tsx`,
  `whiteboard-toolbar.tsx`, v0.38.0).

## GOTCHA-082 — La whitelist de campos en un evento descarta datos en silencio

- **Contexto:** `useWhiteboard.send()` enviaba a RTDB enumerando manualmente
  `strokeId`, `color`, `width` y `points`.
- **Síntoma (latente):** al añadir `opacity` y `targetIds` (goma, deshacer), el evento
  llegaba al otro participante **sin esos campos**: el trazo se dibujaba con opacidad
  por defecto y la goma no hacía nada en el par. Ningún error.
- **Causa:** la lista cerrada de campos convierte cada campo nuevo en un olvido
  silencioso en un punto del código que no se toca al añadir la funcionalidad.
- **Solución:** serializar el payload completo con spreads condicionales por campo
  opcional, no una whitelist.
- **Regla:** si un objeto se transporta a un sistema sin esquema (RTDB, JSONB), se
  envía **entero**. La validación de forma va en el receptor, no en la lista de
  campos del emisor.
- **Aprendido en:** 2026-12-09 (`use-whiteboard.ts`, v0.38.0).

## GOTCHA-084 — Cerrar la sala en el servidor parece «desconectar» en el cliente

- **Contexto:** pizarra de Meet. `WhiteboardRoomService.FinalizeAsync` persiste el log y
  luego llama a `store.MarkClosedAsync(roomId)`, que escribe
  `whiteboard_rooms/{roomId}/status = "closed"`.
- **Síntoma:** al pulsar «Guardar pizarra», la app avisaba «Se perdió la conexión con la
  pizarra». El usuario entendía que había fallado el guardado, cuando en realidad se
  había guardado bien.
- **Causa:** las reglas de RTDB exigen `status == 'open'` para escribir en
  `events/{seq}`. El cliente **seguía dibujando** después de guardar (nada lo
  desactivaba), el siguiente trazo recibía `PERMISSION_DENIED` y un `catch` único
  traducía *cualquier* fallo como problema de red. Un mensaje que miente en la
  dirección más cara: hace buscar un incidente de infraestructura inexistente.
- **Solución:** (1) clasificar el rechazo — `permission-denied` significa «la sesión ya
  se guardó», no «sin conexión»; (2) el lienzo pasa a **solo lectura** tras un cierre
  correcto; (3) botón **Reabrir pizarra**, que es simplemente volver a llamar a
  `EnsureRoomAsync` (idempotente: reescribe el grant como `open`).
- **Regla:** cuando el servidor cambia de estado por una acción del usuario, el cliente
  debe reflejar ese estado **en la misma transición**. Si el cliente puede seguir
  emitiendo después de un cierre, el primer rechazo se leerá como avería.
- **Regla:** un `catch` único sobre un transporte que tiene **varios** modos de fallo
  (red, permisos, validación) siempre elige el mensaje equivocado para alguno.
- **Aprendido en:** 2026-12-10 (`use-whiteboard.ts`, `main-stage.tsx`, v0.39.0).

## GOTCHA-085 — Releer un `jsonb` camelCase con el serializador por defecto da todo `null`

- **Contexto:** `GetStoredAsync` materializa `whiteboard_sessions.events_json` en
  `WhiteboardEventDto[]`.
- **Síntoma:** la vista previa de la pizarra guardada aparecía **vacía**, sin ningún
  error. Los objetos se deserializaban, pero con **todas** las propiedades en `null`.
- **Causa:** el log se escribió en **camelCase** (`seq`, `authorUid`…) y
  `JsonSerializer.Deserialize` **sin opciones** es *case-sensitive*
  (`PropertyNameCaseInsensitive = false`). No lanza excepción: los campos simplemente
  no enlazan. Es el mismo patrón que GOTCHA-078, pero en el sentido de lectura.
- **Solución:** `new JsonSerializerOptions(JsonSerializerDefaults.Web)` al releer.
- **Regla:** si un JSON se **escribió** con `JsonSerializerDefaults.Web`, se **lee**
  con las mismas opciones. El contrato es simétrico y hay que probar los dos sentidos:
  un test de ida y vuelta lo habría detectado al instante.
- **Regla:** deserializar no falla cuando los nombres no coinciden; falla en silencio.
  Un test que solo compruebe «no lanza» no prueba nada — hay que afirmar un valor.
- **Aprendido en:** 2026-12-10 (`WhiteboardRoomService.GetStoredAsync`, v0.39.0).

## GOTCHA-086 — `ctx.font` no acepta variables CSS (y falla en silencio)

- **Contexto:** texto en el lienzo de la pizarra (`drawObjects`, `case "text"`).
- **Síntoma:** el texto se dibujaba, pero **minúsculo** (10 px) ignorando el tamaño
  calculado. Ningún error en consola.
- **Causa:** `context.font = \`${size}px var(--font-sans, sans-serif)\``. La propiedad
  `font` del canvas exige **nombres de familia reales**, no variables CSS. Una cadena
  inválida hace que la asignación **se ignore**, y el contexto se queda con su fuente
  inicial (`10px sans-serif`).
- **Solución:** usar una familia concreta (`sans-serif`).
- **Regla:** dentro de un canvas no existen ni variables CSS ni cascada: cualquier
  estilo hay que resolverlo a un valor literal antes de asignarlo. Y como la asignación
  inválida no lanza, hay que **verificar visualmente** el resultado, no solo que compile.
- **Aprendido en:** 2026-12-10 (`web/lib/whiteboard-scene.ts`, v0.40.0).

## GOTCHA-087 — Un `switch` por forma obliga a un hit-test por forma (salvo que unifiques el contorno)

- **Contexto:** añadir línea, flecha, rectángulo, elipse y texto a la pizarra. La goma
  ya funcionaba con distancia punto-segmento sobre la polilínea del lápiz.
- **Riesgo evitado:** lo natural es escribir un hit-test por forma (ecuación de la
  elipse, caja del texto, segmento de la línea…). Son cinco implementaciones que hay que
  mantener sincronizadas con cinco `switch` de dibujo: en cuanto una diverja, la goma
  borra donde no se ve.
- **Solución:** `outlinePoints(object)` convierte **cualquier** objeto a una polilínea
  (rect: 4 vértices; elipse: 32 muestras; texto: su caja) y el hit-test sigue siendo el
  mismo de siempre.
- **Regla:** cuando el dibujo necesita un `switch` por tipo, la interacción también.
  Unifícalas en una representación común (contorno) antes de duplicar geometría.
- **Aprendido en:** 2026-12-10 (`whiteboard-scene.ts`, v0.40.0).

## GOTCHA-088 — Un `<input autoFocus>` montado desde `pointerdown` no recibe el foco

- **Contexto:** herramienta de texto del lienzo. `handlePointerDown` hacía
  `setDraft({x, y, value: ""})` y React montaba un `<input autoFocus>`.
- **Síntoma:** el campo aparecía y desaparecía al instante; era imposible escribir.
  Ningún error.
- **Causa:** el `pointerdown` sobre el canvas tiene una **acción por defecto** que mueve
  el foco al elemento pulsado. El orden es: handler de React → montaje del input con
  `autoFocus` (tiene el foco) → acción por defecto del navegador (se lo quita) →
  `blur` → `onBlur` confirma un texto vacío y cierra el campo.
- **Solución:** `event.preventDefault()` en el `pointerdown`. De paso evita la selección
  de texto y el arrastre fantasma de la imagen del canvas.
- **Regla:** si un `pointerdown` monta un elemento interactivo, hay que cancelar la
  acción por defecto. No basta `autoFocus`: el foco se pierde después del handler.
- **Regla:** confirmar en `blur` exige **idempotencia**. `setDraft(null)` desmonta el
  input, el desmontaje dispara `blur` y `blur` vuelve a confirmar → el objeto se crea
  dos veces. Guarda con `useRef` marcada **antes** de tocar el estado.
- **Aprendido en:** 2026-12-12 (`whiteboard-canvas.tsx`, v0.43.0).

## GOTCHA-089 — La herramienta nueva también hay que añadirla a las listas de comportamiento

- **Contexto:** se agregó `sqrt` a `ObjectKind` y al `switch` de dibujo.
- **Riesgo evitado:** `SHAPE_TOOLS` (y la lista equivalente del canvas) decide si el
  arrastre define un rectángulo o acumula una polilínea. Sin `sqrt` ahí, la raíz
  arrancaba con **un solo punto** y `finishStroke` la enviaba por la rama del lápiz: se
  dibujaba como un punto y la barra nunca aparecía.
- **Regla:** al añadir un valor a un tipo unión, buscar **todas** las listas y `switch`
  que discriminan por ese tipo (`grep` del `kind`, del `tool` y de los arrays de
  herramientas). TypeScript no avisa cuando la lista es un `Array<T>` y el valor nuevo
  es válido: el `includes` devuelve `false` y el comportamiento cambia en silencio.
- **Aprendido en:** 2026-12-12 (`whiteboard-canvas.tsx` `SHAPE_TOOLS`, v0.43.0).

## GOTCHA-090 — Un log append-only impide redimensionar lo ya dibujado

- **Contexto:** pizarra de Meet. Se quería «seleccionar un símbolo ya colocado y
  ajustar su tamaño».
- **Por qué no se hizo:** el log de eventos es **append-only** y no existe un evento de
  actualización; solo `stroke` (crea) y `hide`/`show` (oculta/muestra). Para cambiar el
  `fontSize` de un objeto habría que **ocultarlo y reinsertarlo**, lo que:
  1. le asigna un **`id` nuevo** (el `strokeId`),
  2. deja huérfanas las pilas de deshacer/rehacer (que guardan ids),
  3. duplica el objeto en el log (el oculto sigue ahí, contando para el tope de 20 000
     eventos).
- **Solución adoptada:** ajustar el tamaño **antes** de colocar (`stampSize` en la
  paleta), que cubre el caso real sin tocar el modelo.
- **Si algún día se necesita de verdad**, la vía limpia es un evento `update` con
  `targetId` + los campos nuevos, dejando el anterior como base: eso **sí** encaja en un
  log append-only sin cambiar ids. Cuesta: nueva regla de validación, `buildScene` con
  reducción por `targetId`, y un `objectId` estable separado del evento.
- **Regla:** antes de prometer «editar» algo, revisar si el modelo de persistencia es
  append-only. Editar exige o reescribir (rompe la inmutabilidad) o una operación de
  actualización explícita.
- **Aprendido en:** 2026-12-12 (`whiteboard-scene.ts`, v0.44.0).

## GOTCHA-091 — `tsc --noEmit` en un checkout limpio falla por `LayoutProps` generado

- **Contexto:** GitHub Actions `web-ci` fallaba **siempre** en *Type-check*, mientras en
  local pasaba sin problemas.
- **Causa:** `web/app/layout.tsx` tipa las props con `LayoutProps<"/">`, un tipo global que
  Next 16 genera en `.next/types/routes.d.ts` (incluido desde `next-env.d.ts`). Tanto
  `next-env.d.ts` como `.next/` están en `.gitignore`; en CI `npx tsc --noEmit` corría antes
  de cualquier generación → `TS2304: Cannot find name 'LayoutProps'`.
- **Solución:** script `npm run type-check` = `next typegen && tsc --noEmit` (el comando que
  documenta Next 16 en `03-api-reference/06-cli/next.md`); el workflow llama al script.
  **No** versionar `next-env.d.ts` ni quitar los tipos generados del código para «arreglarlo».
- **Regla:** si el gate de tipos depende de archivos ignorados por git, el CI necesita el paso
  de generación antes de `tsc`; reproducirlo borrando `web/.next` y `web/next-env.d.ts`.
- **Aprendido en:** 2026-12-14 (v0.48.0).

## GOTCHA-092 — El scaffolder de EF propone `DropColumn` antes de `AddColumn` sin backfill al renombrar una columna

- **Contexto:** cambiar `tutors.university` (`varchar(100)`) por `tutors.institutions` (`text[]`).
- **Qué generó EF:** `DropIndex`, `DropColumn("university")` y después `AddColumn("institutions",
  nullable: false)` sin default, más 12 `UpdateData` de seeds (drift ADR-012). En una tabla con
  filas, el add no-null sin default falla y, si se ejecutara, se perderían los valores.
- **Solución:** reescribir la migración a mano: `AddColumn` con `defaultValue: new List<string>()`,
  `Sql("UPDATE tutors SET institutions = ARRAY[university] WHERE ...")`, luego `DropIndex` y
  `DropColumn`. `Down()` hace el inverso reconstruyendo con `institutions[1]`. Bloque
  `// ROLLBACK MANUAL` con el backup de filas con más de una institución.
- **Regla:** al reemplazar una columna existente, nunca aceptar el orden del scaffolding;
  migrar datos **antes** de borrar la columna vieja y declarar `defaultValue` en el add.
- **Aprendido en:** 2026-12-16 (v0.49.0).

## GOTCHA-093 — `router.replace` por cada tecla invoca el RSC y consume Function en Vercel

- **Contexto:** `/tutores` sincronizaba la URL de filtros con `router.replace` en un `useEffect`
  dependiente de `JSON.stringify(filters)`. El buscador actualiza `filters` en cada `onChange`.
- **Causa:** una ruta dinámica con Server Component que lee `searchParams` no se sirve desde
  caché; cada `router.replace` pide el payload RSC al servidor y ejecuta la Function de Vercel
  (Fluid Provisioned Memory). El estado de los filtros ya vive en el cliente: el round-trip no
  aportaba datos.
- **Solución:** `window.history.replaceState(null, "", "/tutores" + query)` — History API
  nativa integrada con el router de Next 16 (sincroniza `usePathname`/`useSearchParams` sin
  petición RSC). Precedente para cualquier filtro/orden que se refleje en query string.
  Además, en `/tutores/[id]` se envuelve `fetchTutor` con `cache` de React para deduplicar
  `generateMetadata` + página.
- **Regla:** refrescar la URL con `router.replace` es una navegación (network); si el objetivo
  es solo hacer compartible un estado que ya existe en el cliente, usar `history.replaceState`.
- **Aprendido en:** 2026-12-18 (v0.49.1).
