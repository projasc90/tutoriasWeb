# Catálogo de errores — Backend (api/)

> Se llenará al implementar el proyecto .NET. Cada error nuevo resuelto se agrega automáticamente aquí.
> Formato: nombre · mensaje o síntoma observable · causa · solución · contexto/fecha.

---

## ERR-BE-001 — Migración sin rollback manual (reserva preventiva)

- **Nombre:** migración EF sin sección de rollback manual
- **Síntoma:** al necesitar revertir en producción, no hay pasos documentados y solo existe el `Down()` del tooling.
- **Causa:** asumir que el rollback automático de EF es suficiente.
- **Solución:** toda migración incluye al final `// ROLLBACK MANUAL` con los pasos inversos (SQL/comandos); ver template `.github/templates/migration-with-rollback.md`. Nunca asumir rollback automático.
- **Contexto:** 2026-09-27 — regla establecida en la gobernanza inicial; primer caso real en `20260928075820_InitialCreate.cs` (2026-09-28).

## ERR-BE-002 — PendingModelChangesWarning bloquea `dotnet ef database update` (EF 10)

- **Nombre:** `PendingModelChangesWarning` con seed `HasData` estático
- **Síntoma:** `dotnet ef database update` falla con: *"The model for context 'AuraLearnDbContext' changes each time it is built. This is usually caused by dynamic values used in a 'HasData' call"* — incluso con seed 100% estático (Guid.Parse, DateTime fijo) y migración recién generada.
- **Causa:** falso-positivo conocido de EF Core 10: el warning se dispara cuando el modelo en runtime difiere del snapshot por detalles internos (p. ej. orden de propiedades o mapeo de colecciones), no solo por valores dinámicos. `dotnet ef migrations has-pending-model-changes` lo confirma aunque el modelo sea estable.
- **Solución:** verificar primero con `dotnet ef migrations script --idempotent` que el SQL generado es correcto (el modelo real es estable). Si es falso-positivo, suprimir explícitamente en el DbContext:
  ```csharp
  protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
      => optionsBuilder.ConfigureWarnings(w =>
          w.Ignore(RelationalEventId.PendingModelChangesWarning));
  ```
  (requiere `using Microsoft.EntityFrameworkCore.Diagnostics;`). Si el warning es real (valores dinámicos en HasData), corregir el seed con valores estáticos.
- **Contexto:** 2026-09-28 — encontrado al aplicar `InitialCreate` del scaffold; el modelo era estable (script idempotente correcto con `created_at` mapeado).

## ERR-BE-003 — Migraciones duplicadas tras regeneración fallida

- **Nombre:** `CS0111: el tipo 'InitialCreate' ya define un miembro denominado 'Up'`
- **Síntoma:** el build falla con definiciones duplicadas de `Up`/`Down` en `Migrations/`; hay dos archivos `*_InitialCreate.cs` con timestamps distintos.
- **Causa:** regenerar la migración con `dotnet ef migrations add` cuando la anterior quedó a medias (snapshot desincronizado tras `migrations remove --force` + fallo de `database update`).
- **Solución:** limpiar **todos** los archivos de `Migrations/*.cs` (incluido `AuraLearnDbContextModelSnapshot.cs`) y regenerar una única vez: `rm -f Migrations/*.cs && dotnet ef migrations add <Nombre>`. Verificar con `dotnet build` antes de `database update`.
- **Contexto:** 2026-09-28 — durante el scaffold; tres generaciones de `InitialCreate` quedaron mezcladas.

## ERR-BE-004 — CS1705 mezcla de versiones de EF Core entre proyectos

- **Nombre:** `El ensamblado 'AuraLearn.Infrastructure' usa 'Microsoft.EntityFrameworkCore, Version=10.0.12.0' que tiene una versión superior a la referenciada (10.0.4.0)`
- **Síntoma:** el build del proyecto Api falla con CS1705 al consumir Infrastructure.
- **Causa:** `dotnet add package Microsoft.EntityFrameworkCore.Design` en Infrastructure trajo EF 10.0.12 transitivamente, mientras Api referenciaba EF 10.0.4 (versión base del runtime .NET 10.0.401).
- **Solución:** alinear las versiones añadiendo el mismo paquete `Microsoft.EntityFrameworkCore.Design 10.0.12` (con `PrivateAssets=all`) al proyecto Api, o fijar explícitamente la misma versión de EF en todos los csproj que la usen.
- **Contexto:** 2026-09-28 — durante el scaffold.

## ERR-BE-005 — Ciclo remove→add de migraciones deja la migración vacía (EF 10)

- **Nombre:** migración `add` tras `remove` contiene solo `UpdateData` del seed (sin `CreateTable`/`CreateIndex`)
- **Síntoma:** el archivo `*_AddSlotsAndReservations.cs` (188 líneas) no tiene ninguna `CreateTable`; la BD migra pero no crea tablas. Además `dotnet ef migrations remove` reporta `Done` sin borrar los archivos `.cs`/`.Designer.cs`.
- **Causa:** en EF 10.0.12, `migrations remove` revierte el snapshot pero a veces no elimina los archivos; el siguiente `add` parte del snapshot ya revertido y solo genera el diff de datos seed. Combinado con `remove --force` sobre una migración ya aplicada, se producen residuos.
- **Solución:** ciclo canónico: (1) `dotnet ef migrations remove --force`; (2) verificar con `ls` que no queden archivos de la migración — borrar manualmente los residuos; (3) `git checkout -- *ModelSnapshot.cs` solo si el remove corrompió el snapshot; (4) un único `migrations add`; (5) auditar el archivo con `grep -c CreateTable` + índices esperados ANTES de `database update`. Nunca asumir que `Done` = archivos limpiados.
- **Contexto:** 2026-10-01 — regeneración de `AddSlotsAndReservations` (Fase 0 del cierre de reservas); docenas de ciclos residuales depurados.

## ERR-BE-006 — ExecuteDelete de slots viola FK de reservas terminales (23503)

- **Nombre:** `NpgsqlException 23503: update or delete on table "slots" violates foreign key constraint "fk_reservations_slots_slot_id"`
- **Síntoma:** `GET /api/tutors/{id}/slots` responde 500 tras definir franjas de disponibilidad (la purga del ensure-ahead borra slots fuera de franjas).
- **Causa:** la FK `reservations → slots` es `onDelete: Restrict`; el filtro de purga excluía solo los slots con reserva **activa** (status IN (1,2)), pero los slots con reserva **terminal** (Expired/Cancelled/Rejected) también referencian el slot y bloquean el `DELETE`.
- **Solución:** la purga solo elimina slots **sin ninguna reserva** (ni activa ni terminal): `Except(slotsConReserva)` sin filtrar status. El historial se conserva (auditoría); un slot con reservas termina de existir lógicamente — deja de ser reservable porque las terminales no bloquean, y el horario futuro lo repueblan las franjas del generador.
- **Contexto:** 2026-10-01 — smoke del honoring (Fase 4 del cierre de reservas); detectado al probar la UI con el API levantado.

## ERR-BE-007 — 42P01 `relation "tutors" does not exist` en el API desplegado

- **Nombre:** esquema ausente en la base a la que apunta el runtime
- **Síntoma:** `GET /api/tutors` responde 500 con `Npgsql.PostgresException 42P01: relation "tutors" does not exist`, mientras `/health` responde `200 Healthy`. El log de arranque dice `[auralearn] Conexión a PostgreSQL desde ConnectionStrings:Default`.
- **Causa:** `/health` solo ejecuta `SELECT 1`, así que valida la conectividad pero no el esquema. La base en uso no tenía migraciones aplicadas. Tres escenarios: (1) el comando manual de la guía corrió **sin** `ASPNETCORE_ENVIRONMENT=Production`, de modo que `dotnet run` cargó `appsettings.Development.json` y migró el Postgres **local** (`ConnectionStrings:Default` tiene prioridad sobre `DATABASE_URL_UNPOOLED`); (2) el job `migrate` no corrió o falló; (3) `ConnectionStrings__Default` en Vercel apunta a otra base/branch que la que se migra.
- **Solución:** ejecutar las migraciones con `ASPNETCORE_ENVIRONMENT=Production` y la URL **directa** de Neon, comprobando que el log diga `desde DATABASE_URL_UNPOOLED (<host>.neon.tech/<db>)`. En Vercel, **borrar** `ConnectionStrings__Default` para que gane `DATABASE_URL` de la integración (ADR-010). Verificar el esquema con `psql "<url>" -c '\dt'`. Desde 0.13.1 el arranque registra host/base y avisa si hay migraciones pendientes (`[auralearn] AVISO: N migraciones pendientes`).
- **Confirmación (2026-11-02):** con la integración de Neon conectada, el log pasó a `desde DATABASE_URL (ep-….neon.tech/neondb)` y el aviso `12 migraciones pendientes` señaló el problema sin esperar al 500. La causa restante fue que el job `migrate` no se había ejecutado: solo corre en `push` a `main` **con cambios en `api/**`**, así que un push que toca solo `web/` no lo dispara. Ahora el workflow tiene `workflow_dispatch` para lanzarlo a mano.
- **Contexto:** 2026-11-01 — primer despliegue real en Vercel Container.

## ERR-BE-008 — `libgssapi_krb5.so.2` no encontrado al conectar con Npgsql

- **Nombre:** `Cannot load library libgssapi_krb5.so.2` en cada conexión nueva
- **Síntoma:** en el log del contenedor aparece `Error: libgssapi_krb5.so.2: cannot open shared object file: No such file or directory` repetido por request. **No es fatal**: las consultas se ejecutan correctamente.
- **Causa:** Npgsql negocia cifrado GSSAPI por defecto (`GSS Encryption Mode=Prefer`) y la imagen `mcr.microsoft.com/dotnet/aspnet:10.0` no incluye esa librería. Neon y cualquier Postgres gestionado usan TLS + SCRAM, así que GSS no aporta nada aquí.
- **Solución:** desactivar el valor por defecto en el resolutor de conexión (`DatabaseConnectionString.DisableUnusedGss`): `if (builder.GssEncryptionMode == GssEncryptionMode.Prefer) builder.GssEncryptionMode = GssEncryptionMode.Disable;`. Se respeta `Require` si alguien lo pide. No instalar paquetes Kerberos en la imagen.
- **Contexto:** 2026-11-01 — log del primer deploy; verificado en tests (`DatabaseConnectionStringTests`).

## ERR-BE-009 — El job `migrate` recibe el secret vacío

- **Nombre:** `El secret NEON_CONNECTION_STRING está vacío` en el job `migrate` de `api-ci`
- **Síntoma:** el job arranca, compila y falla en el último paso en ~1 s con `::error::Secret ausente` (antes: `Process completed with exit code 1` sin más pistas). El repo sí tiene las migraciones en `api/Migrations/`.
- **Causa más frecuente:** el secret no existe con ese nombre. Otras: está creado en la pestaña **Variables** (`secrets.X` no lee `vars.X`), o en otro repo, o es un *Environment secret* de un entorno distinto al declarado por el job.
- **Solución:** crear `NEON_CONNECTION_STRING` **o** `DATABASE_URL_UNPOOLED` como *Repository secret* (también vale *Environment secret* del entorno `production`, que el job declara) con la URL **directa** de Neon. Diagnosticar con `gh secret list --repo <owner>/<repo>`. Reintentar con *Actions → api-ci → Run workflow* (`workflow_dispatch`), sin necesidad de un commit.
- **Related:** el paso valida además que el host no contenga `-pooler.` y aborta antes de tocar la BD (ver ERR-BE-007). Alternativa siempre disponible: migrar en local con `ASPNETCORE_ENVIRONMENT=Production` + `ApplyMigrations=true`.
- **Contexto:** 2026-11-02 — primer run manual del job tras desbloquear la facturación de Actions.

## ERR-BE-010 — CORS: `Request header field authorization is not allowed` en Vercel

- **Nombre:** preflight respondido por el edge de Vercel sin reenviarse al contenedor
- **Síntoma:** desde el dominio de `web` el navegador bloquea las llamadas autenticadas: `Access to fetch at 'https://<api>.vercel.app/api/...' ... has been blocked by CORS policy: Request header field authorization is not allowed by Access-Control-Allow-Headers in preflight response`. Las rutas públicas (`/api/tutors`) funcionan.
- **Causa:** el proyecto `api` desplegado como Container **no** es un proxy transparente para `OPTIONS`. Vercel intercepta el preflight en el edge y lo responde con las cabeceras de `api/vercel.json`; la petición nunca llega a ASP.NET. Por eso el `AllowAnyHeader()` de `Program.cs` no tiene efecto en producción y la lista de `Access-Control-Allow-Headers` del JSON es la única fuente de verdad. La plantilla por defecto no incluye `Authorization`.
- **Diagnóstico:** comparar la respuesta de un path que **no** matchea la regla con uno que sí. `curl -i -X OPTIONS https://<api>.vercel.app/api/tutors -H 'Origin: <web>' -H 'Access-Control-Request-Headers: authorization'` devuelve la lista exacta del JSON; si `access-control-allow-headers` no menciona `Authorization`, ahí está el error. Nota: `OPTIONS /health` (fuera de la regla `/(.*)`) responde **200** del contenedor, lo que confirma el reparto de responsabilidades.
- **Solución:** en `api/vercel.json` usar `"source": "/(.*)"` (todas las rutas, no solo `/api/(.*)`, para cubrir también fotos y documentos) y declarar `Authorization` en `Access-Control-Allow-Headers`. Mantener `Access-Control-Allow-Origin` **idéntico** al dominio exacto del frontend: con `Allow-Credentials: true` el valor `*` es inválido y el navegador bloquea.
- **Variante con varios dominios (2026-12-03):** al añadir `https://tuthoras.study` y `https://www.tuthoras.study` al lado del `.vercel.app`, cambiar solo `Cors__Origins` **no arregla nada**: `Access-Control-Allow-Origin` lleva un único valor por respuesta y el edge no consulta el contenedor para el preflight. Hace falta **una entrada `headers` por origen** con `has: [{ type: "header", key: "origin", value: { eq: "…" } }]` y su ACAO exacto. Síntoma del dominio sin regla: la petición sale pero el navegador la bloquea por *No 'Access-Control-Allow-Origin' header is present on the requested resource* (no por `authorization`, que es el síntoma original). Esquema completo en `docs/plans/2026-12-03-cors-multiorigen/`.
- **Contexto:** 2026-12-01 — panel admin de `web` contra el API desplegado.

## ERR-BE-011 — `invalid_token`: "The audience 'empty' is invalid" en todas las rutas autenticadas

- **Nombre:** tokens emitidos sin `aud` porque `Jwt__Issuer` está definida y vacía
- **Síntoma:** con un usuario (p. ej. `admin`) logueado, cualquier endpoint con `[Authorize]` responde `401` con `www-authenticate: Bearer error="invalid_token", error_description="The audience 'empty' is invalid"`. El login y el registro responden `200`/`201`, así que la sesión parece válida y el frontend muestra "tu sesión expiró".
- **Causa:** `Program.cs` leía el issuer con `builder.Configuration["Jwt:Issuer"] ?? "AuraLearn.Api"`. `??` **solo** cubre `null`: si la variable de entorno `Jwt__Issuer` existe pero está **vacía** (`""`), gana sobre `appsettings.json` y no dispara el default. `JwtSecurityToken` omite el claim cuando issuer/audience es nulo o vacío, de modo que el API emitía tokens sin `iss`/`aud` y luego los rechazaba por exigir audiencia. Verificado: `issuer is null: False | is empty: True`, y con `issuer=""` el payload sale con `iss=False aud=False`.
- **Diagnóstico rápido:** decodificar el payload del token devuelto por `/api/auth/login`; si faltan `iss` y `aud`, es esto. Comparar con `curl -i /api/auth/me -H "Authorization: Bearer <token>"`: si devuelve 401 con ese `error_description`, el token es del propio API.
- **Solución:** centralizar la configuración en `Infrastructure/Configuration/JwtSettings.cs` (`IsNullOrWhiteSpace`, no `??`), compartir la **misma** instancia entre emisión (`JwtTokenService`) y validación (`AddJwtBearer`) y validar la longitud de `Jwt:Key` al arrancar. El arranque registra `[auralearn] JWT issuer <valor>` y avisa si la variable está vacía.
- **Acción operativa:** borrar `Jwt__Issuer` vacía en Vercel (o darle valor), **redeploy** y **volver a iniciar sesión** — los tokens previos siguen sin `aud`.
- **Contexto:** 2026-12-01 — panel admin contra el API desplegado (`/api/admin/users` → 401). Plan `docs/plans/2026-12-01-jwt-audience-fix/`.

## ERR-BE-012 — `POST /api/auth/google` responde 500 al iniciar sesión con una cuenta solo-Google

- **Nombre:** `VerifyHashedPassword` con `PasswordHash` nulo en el login clásico
- **Síntoma:** tras habilitar Google, un usuario creado por ese flujo (sin contraseña) que intenta entrar por `/login` con correo y contraseña recibe **500** en `POST /api/auth/login`; además el 500 permite enumerar cuentas de Google (existen las que fallan distinto).
- **Causa:** `User.PasswordHash` pasó a nullable (ADR-013) pero `AuthService.LoginAsync` seguía llamando `hasher.VerifyHashedPassword(user, user.PasswordHash, pwd)`, que lanza `ArgumentNullException` con hash `null`.
- **Solución:** guardar `if (string.IsNullOrEmpty(user.PasswordHash)) return Unauthorized();` **antes** de verificar, con la misma respuesta que una contraseña incorrecta. Al vincular Google con una cuenta existente se **conserva** el hash, así que la contraseña sigue funcionando.
- **Contexto:** 2026-12-01 — ADR-013, migración `AddExternalIdentityToUsers`.

## ERR-BE-013 — Login con Google rechaza siempre: JWT de Firebase de otro proyecto o `kid` rotado

- **Nombre:** ID token de Firebase mal validado (audiencia/rotación de llaves)
- **Síntoma:** `POST /api/auth/google` devuelve **401** incluso con un token recién emitido por el SDK. Al decodificar el token, `aud`/`iss` apuntan a un `projectId` distinto del configurado, o el `kid` del header no aparece en el JWKS servido por Google (rotación).
- **Causa:** (a) `Firebase__ProjectId` mal configurado o ausente → la audiencia esperada no coincide; (b) el verifier clasifica el `kid` desconocido como «token inválido» y no refresca las llaves cacheadas, así que el login falla hasta que vence el TTL de la configuración OIDC.
- **Solución:** `FirebaseSettings.Resolve` **deriva** emisor y audiencia del `ProjectId` y falla al arrancar si falta o tiene forma inválida (nunca aceptar `""`); `FirebaseIdTokenValidator` expone `IsSigningKeyNotFound` y `FirebaseTokenVerifier` hace **un** `RequestRefresh()` + reintento cuando aparece un `kid` desconocido. Mantener `TryAllIssuerSigningKeys = false` para no enmascarar la rotación.
- **Diagnóstico:** decodificar header/payload del token (`alg`, `kid`, `iss`, `aud`) y compararlos con `Firebase__ProjectId`. Si `kid` no está en `https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com`, es rotación.
- **Contexto:** 2026-12-01 — ADR-013, `docs/plans/2026-12-01-firebase-google-auth/`.

## ERR-BE-014 — `OutOfMemoryException` en `GET /api/tutors`: `TimeOnly.AddHours` envuelve a las 24 h

- **Nombre:** bucle infinito en `SlotGenerationService.GenerateSlots`
- **Síntoma:** el catálogo público (`GET /api/tutors`, anónimo) devuelve 500 y el contenedor muere por falta de memoria. El log muestra `System.OutOfMemoryException` con el stack `List.AddWithResize` → `SlotGenerationService.GenerateSlots ... line 116` → `SlotRepository.EnsureAheadInRangeAsync line 81` → `TutorService.SearchAsync line 48`. Se repite con cada petición porque el proceso reinicia y vuelve a intentarlo.
- **Causa:** el bucle de franjas era `while (slotStart.AddHours(1) <= franja.EndLocal)` sobre `TimeOnly`. `TimeOnly.AddHours` **da la vuelta** a las 24 h (`23:00.AddHours(1) == 00:00`), así que con `EndLocal = 23:00` la condición nunca se vuelve falsa y `slots.Add` crece hasta agotar la memoria. No hacía falta ningún dato corrupto: `AvailabilityService` **acepta** `EndLocal = 23:00` (exige minuto/segundo en 0 y `<= 23:59`), así que un horario nocturno 19:00–23:00 configurado desde el panel del tutor lo dispara con una sola petición anónima.
- **Solución:**
  - Recorrer la franja en **minutos enteros del día** (`minute + 60 <= endMinute`) y construir la hora con `TimeOnly.FromTimeSpan`: el tope es el propio día, así que el desbordamiento es imposible por construcción.
  - Fijar `EndAt = StartAt.AddHours(1)` en UTC en vez de convertir el fin desde la hora local (evita slots con `end < start` y duraciones de 0/2 h en los cambios de horario).
  - Usar `zone.IsInvalidTime(...)` antes de `ConvertTimeToUtc`: en el salto de primavera la hora local no existe y el BCL lanza `ArgumentException` (un tutor en `Europe/Madrid` con franja 02:00–04:00 tumbaba el catálogo).
  - Aplicar el mismo criterio en la purga de `SlotRepository` vía `SlotGenerationService.IsInsideAvailability` (tenía el mismo `AddHours` y nunca purgaba el slot de 23:00).
  - Acotar la ventana del ensure-ahead a `SlotGenerationService.MaxWindowDays` (56, espejo del validador de `booking_rules`): `GET /api/tutors/{id}/slots` es anónimo y acepta `?to=` arbitrario, así que `?to=3000-01-01` también producía un OOM sin autenticación.
- **Regla general:** no usar `TimeOnly.Add*` como condición de avance de un bucle; el tipo representa una hora del día y **envuelve**. Comparar en `TimeSpan`/minutos, o llevar el día en el `DateTime`.
- **Diagnóstico:** `psql "$DATABASE_URL" -f api/scripts/verify-slot-oom.sql` (solo lectura) lista las franjas con `end_local = '23:00'`, el volumen de slots por tutor y cualquier slot con `end_at <= start_at`.
- **Contexto:** 2026-12-04 — incidente en producción (`docs/plans/2026-12-04-slot-generation-oom/`); latente desde ADR-005.

## ERR-BE-015 — `INTERNAL_ERROR` (500) al reservar: la execution strategy rechaza transacciones manuales

- **Nombre:** `EnableRetryOnFailure` + `BeginTransactionAsync()` manual → `InvalidOperationException`
- **Síntoma:** `POST /api/reservations/block` (y la reserva suelta con monedero) responde 500 con el contrato `{ error: "INTERNAL_ERROR", message: "Error interno del servidor. Reporta el traceId…", traceId }`. El log de EF muestra la última consulta correcta (`SELECT … FROM reservations WHERE slot_id = … AND status IN (1,2)`) y después nada: la petición muere dentro mi.
- **Causa:** el commit que añadió resiliencia para Neon puso `EnableRetryOnFailure(3)` en `Program.cs`. Eso instala `NpgsqlRetryingExecutionStrategy`, y EF Core **prohíbe** ejecutar operaciones dentro de una transacción abierta a mano: `The configured execution strategy 'NpgsqlRetryingExecutionStrategy' does not support user-initiated transactions. Use the execution strategy returned by 'DbContext.Database.CreateExecutionStrategy()' …` (guard en `ExecutionStrategy.OnFirstExecution`; `SaveChangesAsync` pasa por él). Afectaba a **los seis** sitios con `BeginTransactionAsync`: reservar bloque, comprobante/decisión de bloque, completar sesión, débito del monedero, disponibilidad y giros.
- **Segundo defecto que quedaba oculto:** `CreateBlockAsync` debitaba **antes** de persistir las reservas, con un `reservation_id` inexistente. La FK `fk_wallet_entries_reservations_reservation_id` es `Restrict`, así que el `INSERT` fallaba; el 500 de la transacción lo enmascaraba. Los tests no lo veían porque `WalletRepository` estaba mockeado.
- **Solución:**
  - `Infrastructure/Persistence/ReliableTransaction.cs` envuelve cada bloque en `db.Database.CreateExecutionStrategy()` (`RunAsync`, `RunOnceAsync` con `verifySucceeded`, `RunAllowingRejectionAsync` para rechazos por constraint).
  - El débito del bloque ocurre **después** del insert y dentro de la misma transacción (`IReservationRepository.TryAddBlockAsync(..., afterInsert)` + `IWalletRepository.TryDebitInCurrentTransactionAsync`); desaparece la compensación muerta. El bloque sigue siendo todo o nada.
  - Tests de integración `EfTransactionStrategyTests` contra PostgreSQL real (CI levanta un servicio `postgres` y exporta `AURALEARN_TEST_POSTGRES`); sin servidor se omiten con motivo, no pasan en silencio.
- **Regla general:** con `EnableRetryOnFailure` **nunca** abrir `BeginTransactionAsync` a mano; usar siempre la estrategia. Y ninguna FK debe depender de un id que aún no existe.
- **Contexto:** 2026-12-06 — reporte de producción (`traceId f169386831544a1d917582cd6701bd72`); el defecto se introdujo en el commit `2955085`.

## ERR-BE-016 — Build del API bloqueado: «repository has reached the maximum allowed number of images»

- **Nombre:** registro de contenedores de Vercel (VCR) lleno
- **Síntoma:** el build de `api/` en Vercel falla en el último paso con
  `writing manifest: uploading manifest … denied: repository has reached the maximum allowed number of images`,
  seguido de `Error: [BUILD_FAILED] Pushing vcr.vercel.com/<team>/<proyecto>/dockerfile:<sha> was denied.`
  Todo lo anterior compila bien: el fallo es de **push**, no de código.
- **Causa:** con Container Runtime (ADR-009) **cada build empuja una imagen nueva**
  al repositorio `dockerfile`, etiquetada con el SHA del commit. El plan **Hobby
  permite 50 imágenes por repositorio** (Pro 10.000). Al llegar al tope, ningún
  despliegue vuelve a subir: el error se repite en cada push aunque el código sea
  correcto.
- **Solución:** liberar imágenes viejas con el CLI. `vercel vcr` debe apuntar al
  proyecto del API (`--project tutoriasweb-api`):
  ```bash
  cd api
  npx vercel@latest vcr image ls dockerfile --project tutoriasweb-api
  npx vercel@latest vcr image delete dockerfile <image_id> --yes
  ```
  La forma JSON es `{ images: [{ id, createdAt, tags[], … }], pagination: { next } }`;
  `--format json` es lo que usa el prune automático. Alternativa sin CLI: panel del
  proyecto → **Images** → borrar. Mantenimiento definitivo:
  `.github/workflows/vcr-prune.yml` conserva las N más recientes (10 por defecto,
  diario + `workflow_dispatch` con `dry_run`) y borra el resto; requiere
  `VERCEL_TOKEN`, `VERCEL_ORG_ID` y `VERCEL_API_PROJECT_ID`.
- **Regla general:** el registro de un proyecto con Container Runtime crece **una
  imagen por build**. Cualquier plan con tope de imágenes necesita prune
  programado; y cada build de PR en la API consume una, así que las previews del
  API conviene limitarlas (`git.deploymentEnabled` en `api/vercel.json`) si el
  volumen de ramas es alto.
- **Contexto:** 2026-12-12 — build de producción bloqueado (`dockerfile:289a0ee6dac7`);
  aplica solo al proyecto del API, `web/` no usa contenedores.

## ERR-BE-017 — El `PUT` de una fila singleton responde 200 pero el `GET` siguiente devuelve el campo en `null`

- **Mensaje observable:** al guardar las reglas de reserva, la petición lleva el valor
  (`platformFeeCrc: 750`) y la respuesta lo devuelve, pero la recarga posterior
  (`GET /api/booking-rules`) lo trae en `null`. Ningún error en consola ni en logs.
- **Causa:** los repositorios de fila única (`BookingRulesRepository`, y el mismo patrón en
  `SinpeAccountRepository` / `CatalogsRepository` / `LandingContentRepository`) hacen el
  upsert copiando campo por campo sobre la entidad **rastreada** para evitar el conflicto de
  tracking. Al añadir `platform_fee_crc`/`platform_fee_description` (0.45.0) la lista no se
  actualizó: EF nunca marcó esas columnas como modificadas. El DTO de respuesta se construye
  con el objeto **en memoria**, que sí tenía los valores → 200 con datos correctos y base de
  datos intacta. Los tests del servicio no lo ven porque mockean `IBookingRulesRepository`.
- **Solución:** `db.Entry(existing).CurrentValues.SetValues(rules)` en lugar de enumerar
  propiedades: copia todas las escalares por nombre, así que un campo nuevo entra solo.
  Regresión cubierta por `BookingRulesRepositoryTests` (Postgres real, `AURALEARN_TEST_POSTGRES`;
  el CI usa `auralearn_ci`).
- **Regla general:** un "upsert" que enumera campos es una lista que se desactualiza en
  silencio. Si hay entidad rastreada, `SetValues`; si no, `ExecuteUpdate`/`SET` explícito.
  Y todo campo nuevo de una fila singleton necesita su test de ida y vuelta contra EF real.
- **Contexto:** 2026-12-13 — reportado como «primero va la info en el request y después
  aparece con esos campos nulos».
