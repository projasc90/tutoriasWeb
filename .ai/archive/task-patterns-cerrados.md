# Archivo — Task Patterns: correcciones puntuales ya cerradas

> Movido desde `.ai/TASK_PATTERNS.md` el 2026-12-01 (GOTCHA-005, 007, 010, 011, 012,
> 013, 014, 015) para respetar el límite de 125 líneas. Los GOTCHA-007/010/014/015
> siguen siendo relevantes al crear entidades o servicios: se archivaron por
> frecuencia de consulta, no por obsolescencia. No es carga automática.

## GOTCHA-011 — Anclas de la landing en un header compartido (archivado)

- **Contexto:** tocar `SiteHeader` (`components/landing/currency-toggle.tsx`) o agregar secciones con `id` en `components/landing/`.
- **Error observado:** los ítems del menú principal "no hacían nada" o llevaban a un lugar inesperado: `#catalogo` no existía (el `id` vivía en el grid de `Mentors`, que solo se renderiza en estado success con tutores) y `#como-funciona` apuntaba a la `SearchCard` del hero, no a `Steps`.
- **Causa:** el header es global (se usa en `/tutores`, paneles, checkout, `/postular`), pero sus enlaces eran hash puros de la portada; además los `id` se colocaron en ramas condicionales del render.
- **Solución:** (a) `NAV_ITEMS` separa `href` (ruta real) de `hash`, resuelto con `usePathname()` → `#seccion` en `/` y `/#seccion` en el resto; (b) las rutas que existen como página usan `Link` a esa página (`/tutores`, `/postular`), no a un ancla; (c) el `id` de sección va en la `<section>` de todos los estados de carga/error/vacío; (d) `scroll-mt-24` en cada sección ancla por el header sticky (top ≈ 96 px); (e) sin `href="#"` (renderizar texto si la página no existe).
- **Aprendido en:** 2026-10-30 (fix de navegación del menú, 0.12.2).

## GOTCHA-013 — `addgroup`/`adduser` no existen en las imágenes slim de .NET (archivado)

- **Contexto:** crear un usuario no-root en el stage runtime de `api/Dockerfile` (build en Vercel Container Runtime con buildah).
- **Error observado:** `/bin/sh: 1: addgroup: not found` → `exit status 127` y `[BUILD_FAILED]`. El stage de build pasa; falla solo el `RUN addgroup ... && adduser ...` del stage final.
- **Causa:** `adduser`/`addgroup` son del paquete Debian **`adduser`**, que no viene en las imágenes *slim* (y no existe en Ubuntu noble ni en Mariner). Las imágenes oficiales de .NET no los usan.
- **Solución:** **no crear usuario**. Desde .NET 8 las imágenes `runtime-deps`/`runtime`/`aspnet` ya incluyen `app` (UID/GID **1654**, `APP_UID`), creado con `groupadd`/`useradd` en el template oficial. Basta `USER app` y `COPY --chown=app:app`. Si hiciera falta crear uno, usar `groupadd`/`useradd` (paquete `passwd`/`shadow-utils`), nunca `adduser`.
- **Aprendido en:** 2026-10-31 (primer deploy a Vercel Container).

## GOTCHA-007 — DbSet con el mismo nombre que la entidad oculta el tipo en el DbContext

- **Contexto:** agregar un DbSet cuyo nombre coincide exactamente con la entidad (p. ej. `public DbSet<BookingRules> BookingRules`).
- **Error observado:** `CS1061: "DbSet<BookingRules>" no contiene una definición para "SingletonId"` al usar `BookingRules.SingletonId` dentro de `OnModelCreating`.
- **Causa:** dentro de la clase del DbContext, el identificador `BookingRules` resuelve primero a la **propiedad** (DbSet), no al tipo.
- **Solución:** usar el nombre cualificado en ese scope (`AuraLearn.Domain.Entities.BookingRules.SingletonId`) o un local. Fuera del DbContext no hay problema.
- **Aprendido en:** 2026-10-12 (booking rules).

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

## GOTCHA-005 — Alinear rangos de slots por fecha local CR, no UTC

- **Contexto:** tests o lógica que construyen rangos de fechas para `SlotGenerationService` (o cualquier cálculo con zona CR).
- **Error observado:** `GenerateSlots_con_reglas_solo_genera_dentro_de_las_franjas` fallaba algunos días (Expected 8, Actual 4): una ventana de 8 días desde `hoy+7` no siempre contiene 2 jueves.
- **Causa:** el servicio itera por días LOCALES CR (`ConvertTimeFromUtc(fromUtc).Date`); medianoche UTC = 18:00 del día anterior en CR, así que alinear el inicio "en UTC" desplaza el día local uno hacia atrás.
- **Solución:** calcular la fecha local CR primero (`ConvertTimeFromUtc(DateTime.UtcNow, crZone).Date`), alinear ahí el día de la semana y convertir de vuelta con `ConvertTimeToUtc(fechaMedianoche, crZone)`. Test determinista en `SlotGenerationServiceTests`.
- **Aprendido en:** 2026-10-11 (plan tutor-profile-complete).
