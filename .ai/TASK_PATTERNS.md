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

## GOTCHA-005 — Alinear rangos de slots por fecha local CR, no UTC

- **Contexto:** tests o lógica que construyen rangos de fechas para `SlotGenerationService` (o cualquier cálculo con zona CR).
- **Error observado:** `GenerateSlots_con_reglas_solo_genera_dentro_de_las_franjas` fallaba algunos días (Expected 8, Actual 4): una ventana de 8 días desde `hoy+7` no siempre contiene 2 jueves.
- **Causa:** el servicio itera por días LOCALES CR (`ConvertTimeFromUtc(fromUtc).Date`); medianoche UTC = 18:00 del día anterior en CR, así que alinear el inicio "en UTC" desplaza el día local uno hacia atrás.
- **Solución:** calcular la fecha local CR primero (`ConvertTimeFromUtc(DateTime.UtcNow, crZone).Date`), alinear ahí el día de la semana y convertir de vuelta con `ConvertTimeToUtc(fechaMedianoche, crZone)`. Test determinista en `SlotGenerationServiceTests`.
- **Aprendido en:** 2026-10-11 (plan tutor-profile-complete).

## GOTCHA-006 — Particularidades de Next 16 + lint react-hooks en web/

- **Contexto:** crear layouts anidados o componentes con estado que se re-sincroniza con props.
- **Error observado:** (a) `LayoutProps<"/tutor">` no compila (solo satisface `"/"`); (b) `react-hooks/set-state-in-effect` marca como error `setState` síncrono dentro de `useEffect`.
- **Causa:** los tipos generados de Next 16 en este repo solo tipan `LayoutProps<"/">`; el lint de react-hooks prohíbe el patrón effect-para-sincronizar-props.
- **Solución:** layouts anidados con `{ children: ReactNode }`; para re-sincronizar estado con props usar el patrón "adjust state during render" (guardar el valor previo en state y hacer `setState` condicional durante el render), como en `ProfileForm`.
- **Aprendido en:** 2026-10-11 (plan tutor-profile-complete).

## GOTCHA-007 — DbSet con el mismo nombre que la entidad oculta el tipo en el DbContext

- **Contexto:** agregar un DbSet cuyo nombre coincide exactamente con la entidad (p. ej. `public DbSet<BookingRules> BookingRules`).
- **Error observado:** `CS1061: "DbSet<BookingRules>" no contiene una definición para "SingletonId"` al usar `BookingRules.SingletonId` dentro de `OnModelCreating`.
- **Causa:** dentro de la clase del DbContext, el identificador `BookingRules` resuelve primero a la **propiedad** (DbSet), no al tipo.
- **Solución:** usar el nombre cualificado en ese scope (`AuraLearn.Domain.Entities.BookingRules.SingletonId`) o un local. Fuera del DbContext no hay problema.
- **Aprendido en:** 2026-10-12 (booking rules).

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

## GOTCHA-010 — DI: servicio nuevo sin registrar en Program.cs

- **Contexto:** crear un servicio de Application nuevo (p. ej. `AdminUserService`) con controller que lo inyecta.
- **Error observado:** `InvalidOperationException: Unable to resolve service for type 'X' while attempting to activate 'YController'` → 500 en runtime, aunque `dotnet build` y los tests pasen (los tests construyen el servicio a mano).
- **Causa:** `Program.cs` registra servicios explícitamente (`AddScoped`); el compilador no valida el grafo de DI.
- **Solución:** al crear un servicio/validador nuevo, añadirlo a la sección "Application (servicios + validadores)" de `Program.cs` en el mismo cambio; verificar con curl el endpoint antes de cerrar.
- **Aprendido en:** 2026-10-16 (`AdminUserService` olvidado en DI → 500 en smoke).

## GOTCHA-012 — El token de Blob impone su propio `maximumSizeInBytes`

- **Contexto:** validar la subida directa a Vercel Blob (ADR-009) con archivos grandes.
- **Error observado:** `BlobFileTooLargeError: File is too large, the file length cannot be greater than 5242880 bytes` al intentar subir un PDF de 6 MB.
- **Causa:** el tope de **5 MB** (5242880 B) no es de Vercel: es el `maximumSizeInBytes` que devuelve `onBeforeGenerateToken` en `web/app/api/blob/upload/route.ts`, espejo de `TutorDocumentService.MaxSizeBytes`. El SDK lo aplica en el cliente **antes** de subir.
- **Solución:** no confundir el límite de la plataforma (**4.5 MB** por request en Vercel Functions) con el tope de negocio (**5 MB**). El rango que la subida directa desbloquea es **4.5–5 MB**; por encima de 5 MB la app rechaza por regla propia. Al verificar E2E usar un archivo de ~4.8 MB.
- **Aprendido en:** 2026-10-30 (E2E de subida directa contra el store real).

## GOTCHA-014 — Npgsql no acepta URIs y las variables PG* vienen incompletas

- **Contexto:** conectar el API a Neon usando las variables que inyecta la plataforma (`DATABASE_URL`, `PGHOST`, `PGUSER`, …).
- **Error observado:** (a) `ArgumentException: Format of the initialization string does not conform…` al pasar `postgresql://user:pass@host/db` a `UseNpgsql`; (b) con solo `PGHOST`/`PGUSER`/`PGPASSWORD` cae a `localhost` o al usuario del SO.
- **Causa:** Npgsql **solo** entiende `keyword=value;` (la URI es de libpq/psql) y del entorno solo respeta `PGUSER`, `PGPASSWORD`, `PGSSLCERT`…: **no** lee `PGHOST`, `PGPORT` ni `PGDATABASE`.
- **Solución:** pasar siempre por `DatabaseConnectionString.Resolve(...)` (`ConnectionStrings__Default` → `DATABASE_URL` → `POSTGRES_URL` → `PG*`), que normaliza URIs con `NpgsqlConnectionStringBuilder`. En migraciones, la URL directa (`DATABASE_URL_UNPOOLED`).
- **Aprendido en:** 2026-11-01 (ADR-010, plan `2026-11-01-env-vars-reuse`).

## GOTCHA-015 — `BLOB_STORE_ID` llega como `store_<id>`; el token puede traerlo también

- **Contexto:** construir la URL de un blob privado de Vercel (`https://<id>.private.blob.vercel-storage.com/...`) desde el API .NET.
- **Error observado:** con `token.Split('_')[3]` el store id resuelto era `store` y todas las lecturas daban 403/404; además `BLOB_STORE_ID` se ignoraba por completo.
- **Causa:** Vercel inyecta el id como `store_<id>` (el prefijo **no** forma parte del subdominio del store) y el token puede venir como `vercel_blob_rw_store_<id>_<secreto>`.
- **Solución:** `VercelBlobConfiguration.ResolveStoreId(token, storeId)` normaliza quitando `store_`, corta el token por el **último** `_` y falla si ambas fuentes discrepan. La validación se ejecuta en el arranque (la factory de DI es perezosa).
- **Aprendido en:** 2026-11-01 (ADR-010).

## GOTCHA-017 — En Vercel, los `OPTIONS` los responde el edge (no el contenedor)

- **Contexto:** configurar CORS de una API desplegada como **Container** en Vercel, con cabeceras también en ASP.NET (`AllowAnyHeader()`).
- **Error observado:** `Request header field authorization is not allowed by Access-Control-Allow-Headers in preflight response`. Las rutas públicas funcionan; solo fallan las que llevan `Authorization`.
- **Causa:** el preflight **no llega al contenedor**. Vercel lo intercepta en el edge y lo responde con las cabeceras de `vercel.json` (regla `headers`), así que el middleware CORS de la aplicación es código muerto en producción.
- **Cómo confirmarlo:** pedir un path que no matchee la regla (`OPTIONS /health` → `200` del contenedor) y otro que sí (`OPTIONS /api/tutors` → cabeceras del JSON). Si el path inexistente `OPTIONS /nope` devuelve `204` **sin** `Access-Control-Allow-Origin`, el edge está cortando ahí.
- **Solución:** declarar `Authorization` en `Access-Control-Allow-Headers` de `vercel.json` y usar `source: "/(.*)"` para cubrir todas las rutas (no solo `/api/`). Mantener `Access-Control-Allow-Origin` con el origen **exacto** si hay `Allow-Credentials: true` (con `*` el navegador rechaza). Cambiar el origen exige **redeploy**.
- **Aprendido en:** 2026-12-01 (panel admin contra el API real; ERR-BE-010).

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
