---
id: adr-log
priority: 3
loadWhen: decisiones-arquitectura
maxLines: 80
---

# ADR Log — TutHoras

## Índice rápido

| ADR | Título | Estado | Fecha |
|-----|--------|--------|-------|
| [ADR-001](#adr-001) | Configuración del sistema de memoria y gobernanza | Vigente | 2026-09-27 |
| [ADR-002](#adr-002) | shadcn/ui base-nova sobre @base-ui/react como sistema de componentes | Vigente | 2026-09-27 |
| [ADR-003](#adr-003) | Solución .NET Clean Architecture 4 proyectos + EF Core PostgreSQL | Vigente | 2026-09-28 |
| [ADR-006](#adr-006) | Pago de reservas con saldo del monedero (solo pago total) | Vigente | 2026-10-01 |
| [ADR-007](#adr-007) | Storage de documentos de verificación en disco local tras IFileStorage | Superado por ADR-009 | 2026-10-11 |
| [ADR-008](#adr-008) | Despliegue: API en contenedor (Railway) + Neon + frontend en Vercel | Superado por ADR-009 | 2026-10-16 |
| [ADR-009](#adr-009) | API .NET en Vercel Container Runtime + Vercel Blob para archivos | Vigente | 2026-10-30 |
| [ADR-011](#adr-011) | Marca visible TutHoras con nombres técnicos `AuraLearn.*` intactos | Vigente | 2026-12-01 |
| [ADR-012](#adr-012) | Colegio y universidad: contrato `institution` sobre columna `university` | Vigente | 2026-12-01 |
| [ADR-013](#adr-013) | Google (Firebase Auth) como único proveedor de identidad, con JWT propio | Vigente | 2026-12-01 |
| [ADR-014](#adr-014) | Plataforma mono-moneda (₡ CRC) con SINPE Móvil como único método de pago | Vigente | 2026-12-01 |
| [ADR-015](#adr-015) | Reseñas de tutores derivadas de sesiones finalizadas | Vigente | 2026-12-01 |
| [ADR-016](#adr-016) | Contenido de la landing configurable desde el panel (fila única con documento JSON) | Vigente | 2026-12-02 |
| [ADR-017](#adr-017) | Canal de sesión: evento de Google Calendar con Meet creado al confirmar el pago | Vigente | 2026-12-02 |
| [ADR-018](#adr-018) | Foto de Google del usuario en `users.photo_url` y menú de cuenta en el header | Vigente | 2026-12-03 |
| [ADR-023](#adr-023) | App Flutter nativa para estudiantes y tutores + catálogos de plataforma servidos por API | Vigente | 2026-12-06 |
| [ADR-025](#adr-025) | Config de pago editable por el Admin: `sinpe_account` como cuarta fila singleton | Vigente | 2026-12-08 |
| [ADR-026](#adr-026) | Pizarra colaborativa en Google Meet con RTDB como transporte y *rules* como autorización | Vigente | 2026-12-09 |
| [ADR-027](#adr-027) | Sala de pizarra ligada a la reserva, identidad por ID token y log fuera del transporte | Vigente | 2026-12-09 |

## ADRs supersedidas

Ninguna todavía.

---

## ADR-001

**Título:** Configuración del sistema de memoria y gobernanza
**Estado:** Vigente
**Fecha:** 2026-09-27

**Contexto:** El monorepo AuraLearn es multi-stack (web activo, api y portal reservados) y requiere continuidad de contexto entre sesiones del agente, reglas de ejecución verificables y conocimiento acumulado.

**Decisión:**
- Memoria externa versionada en `.ai/` (carga base: `CONTEXT_INDEX.md` + `CURRENT_STATE.md` + `AI_CONTEXT.md`).
- Punto de entrada del agente en `.github/copilot-instructions.md`, con instrucciones por `applyTo`, skills por dominio, agentes de revisión, prompts operativos, catálogo de errores y templates del stack.
- Metodología ligera por fases en `docs/plans/` para cambios grandes/transversales/riesgo medio-alto.
- Testing gate con comandos reales del repo y TDD escalado por riesgo.

**Consecuencias:** todo trabajo significativo termina con cierre de `.ai/`; los ADRs nuevos se agregan aquí y el índice se mantiene al día.

---

## ADR-002

**Título:** shadcn/ui base-nova sobre @base-ui/react como sistema de componentes
**Estado:** Vigente
**Fecha:** 2026-09-27

**Contexto:** `web/` usa componentes generados por `shadcn` (v4.21) con estilo `base-nova`, montados sobre primitivas de `@base-ui/react` (v1.8) y tokens Material 3 en `app/globals.css`.

**Decisión:** los componentes de `web/components/ui/` son la fuente única de primitivas. No se introduce otra librería UI (MUI, Chakra, etc.). El copy de producto usa Material Symbols; las primitivas usan lucide-react.

**Consecuencias:** para nuevos widgets usar `npx shadcn add <componente>`; extensiones por composición, nunca reescribiendo la primitiva.

---

## ADR-003

**Título:** Solución .NET Clean Architecture 4 proyectos + EF Core PostgreSQL
**Estado:** Vigente
**Fecha:** 2026-09-28

**Contexto:** `api/` estaba reservada. Se requiere un backend para reglas de negocio (SINPE, slots, verificación de tutores), persistencia PostgreSQL y emisión de JWT. El SDK disponible es .NET 10.0.401.

**Decisión:**
- Solución `api/AuraLearn.sln` con capas: `AuraLearn.Api` (webapi) → `AuraLearn.Application` → `AuraLearn.Domain`; `AuraLearn.Infrastructure` implementa puertos de Application.
- EF Core 10 (Npgsql 10.0.3) con migraciones en `AuraLearn.Infrastructure/Migrations/`; columnas snake_case; índices por filtros reales del catálogo.
- Seed del catálogo vía `HasData` estático (12 tutores); warning `PendingModelChangesWarning` suprimido explícitamente (falso-positivo de EF 10 con seed, ver `.github/errors/backend.md`).
- JWT bearer configurado desde `Jwt:Key` (appsettings, sin secretos commiteados); endpoints de auth llegan en tarea posterior.
- Tests xUnit en `api/tests/AuraLearn.Tests/`.

**Consecuencias:** todo nuevo código backend respeta la dirección de dependencias hacia Domain; los repositorios van en Infrastructure, los casos de uso en Application; el rollback manual es obligatorio en cada migración nueva.

---

## ADR-006

**Título:** Pago de reservas con saldo del monedero (solo pago total)
**Estado:** Vigente
**Fecha:** 2026-10-01

**Contexto:** el monedero acumula créditos por cancelaciones a tiempo (₡ completo con ≥12 h). Hasta v0.5.0 ese saldo era inerte: no se podía usar para pagar una reserva.

**Decisión:**
- Solo pago total: si `saldo >= precio` y el estudiante marca "pagar con monedero", la reserva pasa directamente a `Confirmed` con un débito negativo (`WalletEntryReason.WalletPayment`), sin comprobante SINPE ni revisión del Admin (el saldo ya fue acreditado por una decisión admin previa).
- Si el saldo es insuficiente, cae automáticamente al flujo SINPE normal (PaymentInfo + cola de pagos).
- El débito es atómico y race-safe: transacción con `SELECT id FROM users WHERE id = @u FOR UPDATE` + `SUM(AmountCrc)` dentro del lock; saldo insuficiente → rollback sin efectos.
- La reserva se persiste ANTES del débito (el `WalletEntry` lleva FK a la reserva; persistir después causaría FK 23503).
- Sin pago parcial (SINPE por el remanente): complica la validación de monto exacto; queda excluido por decisión del usuario.

**Consecuencias:** el índice único parcial sigue siendo el guardián de exclusividad (una reserva wallet-pagada es `Confirmed` y bloquea el slot); `GET /api/wallet` sirve a estudiantes y tutores; el ledger del tutor (liquidación) usará la misma tabla `wallet_entries` con nuevos reasons.

---

## ADR-007

**Título:** Storage de documentos de verificación en disco local tras IFileStorage
**Estado:** Vigente
**Fecha:** 2026-10-11

**Contexto:** La verificación de tutores exige subir documentos (título, certificaciones, identificación). Son PII: nunca en la BD ni en el repo; acceso de descarga restringido a rol Admin. No hay cuenta cloud configurada todavía (Azure/AWS).

**Decisión:**
- Puerto `IFileStorage` en Application (`SaveAsync/OpenAsync/DeleteAsync`); implementación `LocalFileStorage` en Infrastructure con root configurable `Storage:DocumentsRoot` (default dev `~/.auralearn/uploads/documents`, fuera del repo).
- El nombre físico en disco lo genera el servidor (`{tutorId}/{kind}/{Guid}.{ext}`); el nombre original del usuario solo es metadato en BD. Verificación anti path-traversal al resolver rutas.
- La BD guarda solo metadatos (`tutor_documents`: kind, file_name, content_type, size_bytes, storage_path, uploaded_at) con índice único parcial para los tipos upsert.
- Descarga exclusiva por `GET /api/admin/tutor-documents/{id}/file` con `[Authorize(Roles="Admin")]` (streaming `File()`); el tutor consulta metadatos, no contenido.

**Consecuencias:** migrar a Azure Blob/S3 en el futuro solo requiere otra implementación de `IFileStorage` (las rutas en BD son relativas al root); en prod definir `Storage:DocumentsRoot` (p. ej. `/var/lib/auralearn/uploads/documents`) con backup; los archivos huérfanos tras rollback manual de migración se limpian a mano.

---

## ADR-008

**Título:** Despliegue: API en contenedor (Railway) + Neon + frontend en Vercel
**Estado:** Vigente
**Fecha:** 2026-10-16

**Contexto:** el usuario pidió "contenedores para desplegar la API en Vercel". Vercel no soporta contenedores Docker ni .NET (solo runtimes serverless Node/Python/Go/Ruby). El usuario eligió explícitamente: BD Neon, frontend en Vercel, CI/CD con GitHub Actions, y Railway como host del contenedor de la API tras ver las alternativas.

**Decisión:**
- **API:** imagen Docker multi-stage (`api/Dockerfile`: SDK 10 build → aspnet 10 runtime, usuario no-root, `entrypoint.sh`). Despliegue en **Railway** (contenedor gestionado, HTTPS incluido).
- **BD:** **Neon** (Postgres gestionado); connection string pooled por `ConnectionStrings__Default` en Railway. Npgsql es Postgres estándar: sin cambios de código.
- **Frontend:** **Vercel** (Next.js nativo, `web/vercel.json`, env `NEXT_PUBLIC_API_URL`).
- **CORS:** configurable por entorno (`Cors:Origins` separado por `;`) con fallback localhost en Development.
- **PORT dinámico:** Railway inyecta `PORT`; el entrypoint fija `ASPNETCORE_URLS=http://0.0.0.0:$PORT` (verificado localmente).
- **Migraciones:** opt-in explícito (`ApplyMigrations=true` / `APPLY_MIGRATIONS=true` → `Database.Migrate()` one-shot y termina). El servidor nunca las aplica en silencio en cada arranque.
- **CI/CD:** `api-deploy.yml` (build+tests → GHCR → migraciones → redeploy Railway) y `web-ci.yml` (gate lint/tsc/build; deploy nativo de Vercel). Secretos solo en GitHub Secrets/Railway/Vercel.
- **Local:** `docker-compose.yml` (api + postgres 16) espeja el despliegue.

**Consecuencias:** `LocalFileStorage` requiere volumen en Railway (`/data`) — filesystem efímero sin él; para durabilidad fuerte migrar `IFileStorage` a object storage (ADR futuro). Neon free tier auto-suspende la BD tras inactividad (~1 s de cold start). Rotar `Jwt__Key` invalida sesiones (8 h). Guía operativa en `docs/plans/2026-10-16-deploy-containers/deploy-guide.md`. `infra.instructions.md` queda actualizado con esta topología (VPS/Azure/AWS siguen siendo alternativas válidas).

> **Superado por ADR-009 (2026-10-30).** La premisa de este ADR —"Vercel no
> soporta contenedores Docker ni .NET"— dejó de ser cierta: Vercel lanzó
> **Container Runtime** (OCI/Dockerfile, Beta en todos los planes) y publicó
> una guía oficial para ASP.NET Core. Railway deja de ser necesario.

---

## ADR-009

**Título:** API .NET en Vercel Container Runtime + Vercel Blob para archivos
**Estado:** Vigente (supersede ADR-007 y ADR-008)
**Fecha:** 2026-10-30

**Contexto:** el usuario quiere la API .NET y el frontend en un único proveedor (Vercel), con un repo personal en GitHub. Verificado contra la documentación oficial: `Container Runtime` ejecuta imágenes OCI construidas desde un `Dockerfile` (`x-api-version 13` en la API de Blob; `/docs/functions/runtimes/container`) y existe una guía oficial *Deploy ASP.NET Core on Vercel with Docker*. Dos restricciones de la plataforma chocan con el código previo: **4.5 MB de cuerpo máximo por request** (el límite de documentos y fotos era 5 MB) y **filesystem efímero** con solo `/tmp` escribible (ADR-007 persistía en disco).

**Decisión:**
- **Dos proyectos Vercel sobre el mismo repo:** `web` (Root Directory `web`, framework Next.js, deploy nativo) y `api` (Root Directory `api`, Framework Preset **Container**, construye `api/Dockerfile`). Sin `vercel.json` con `framework: container`: el `Dockerfile` en el root del proyecto basta.
- **Puerto:** el proyecto `api` define `PORT=8080`. Vercel enruta a 80 por defecto y la base ASP.NET escucha en 8080: sin esa variable todas las rutas devuelven 502. `EXPOSE` no influye en el routing.
- **Storage:** `VercelBlobFileStorage` implementa `IFileStorage` contra la **REST API de Blob** con `HttpClient` (no hay SDK oficial .NET; se replica el contrato del SDK JS para no añadir dependencias y permitir migrar a S3/R2 sin tocar Application). Store **privado**: la lectura siempre pasa por el API, así la autorización de PII sigue en .NET.
- **Selección en DI:** `Program.cs` usa Blob si hay `BLOB_READ_WRITE_TOKEN` (o `Storage:Provider=VercelBlob`); en caso contrario `LocalFileStorage`. Faltando el token en producción el arranque **falla explícitamente** en vez de degradar a un disco efímero.
- **Subida directa (rompe el límite de 4.5 MB):** `web/app/api/blob/upload/route.ts` emite tokens de cliente con `@vercel/blob/client`; el navegador sube el archivo directo al store y luego confirma con `POST /api/tutors/me/{documents,photo}/attach`. El API .NET **no confía en el cliente**: lee los metadatos reales (`GetInfoAsync`, GET `/?url=`), compara tamaño y tipo contra la whitelist y exige que el pathname cuelgue del `{userId}` autenticado.
- **Autenticación del endpoint de tokens:** `onBeforeGenerateToken` verifica el JWT contra `GET /api/auth/me` del API (fuente única de verdad, sin duplicar la firma ni añadir `jose`); el token viaja en `clientPayload` porque el SDK no reenvía cabeceras propias.
- **Degradación:** el frontend sondea `GET /api/blob/upload`; si no hay store (dev local) cae al multipart clásico contra `LocalFileStorage`.
- **Sin webhook `onUploadCompleted`:** no se dispara en localhost y añadiría un segundo camino de escritura en BD; la confirmación explícita lo reemplaza.
- **Migraciones:** Vercel no permite sobreescribir el comando de arranque, así que el modo one-shot (`ApplyMigrations=true`) corre en el job `migrate` de GitHub Actions contra Neon; el workflow `api-ci.yml` deja de publicar imágenes y de desplegar (Vercel construye desde Git).
- **CORS (ampliado 2026-12-03):** dos capas que deben coincidir, porque en el proyecto `api` el **preflight lo responde el edge**, no el contenedor. La fuente de verdad en producción es `api/vercel.json`, con **una entrada `headers` por origen** (`has` → header `origin` con `eq`) y su `Access-Control-Allow-Origin` exacto, porque esa cabecera admite un solo valor por respuesta y `www` es un origen distinto del apex. La capa de runtime (`CorsSettings`, sobre `Cors__Origins` separado por `;`) normaliza y valida al arrancar, y solo aplica si el contenedor se expone directamente. Sin `Access-Control-Allow-Credentials`: la sesión viaja en `Authorization` (localStorage), no en cookies. Un dominio nuevo se sincroniza en tres sitios: la variable, su regla en `vercel.json` y las *authorized domains* de Firebase.

**Consecuencias:** Container Runtime está en **Beta**. Scale-to-zero (5 min en producción): cold start .NET de ~1-3 s tras inactividad. Flujo con dos proyectos Vercel sobre el mismo repo. Hobby no permite conectar repos de organizaciones Git (el repo es personal: no aplica). Sin Secure Compute ni Static IPs con imágenes propias. Los documentos siguen fuera de la BD y del repo; `LocalFileStorage` queda solo para desarrollo. Railway/Azure Container Apps/VPS siguen siendo alternativas documentadas en `infra.instructions.md`. CORS: añadir un dominio cuesta ~1 KB de JSON repetido por origen en `vercel.json` (se lee una vez por despliegue) y, si algún día se necesitan cookies, habrá que volver a `Allow-Credentials: true` con ACAO exacto y `credentials: "include"` explícito en `web/lib/api.ts`.

---

## ADR-010

**Título:** Configuración por variables estándar del proveedor (Neon + Vercel Blob)
**Estado:** Vigente
**Fecha:** 2026-11-01

**Contexto:** la integración Neon ↔ Vercel ya inyecta `DATABASE_URL`, `DATABASE_URL_UNPOOLED`, `PGHOST`, `PGUSER`, `PGDATABASE`, `PGPASSWORD` y los alias `POSTGRES_*`; el store de Blob inyecta `BLOB_STORE_ID` y `BLOB_READ_WRITE_TOKEN`. El API exigía una copia propia (`ConnectionStrings__Default`) y derivaba el store del token, ignorando `BLOB_STORE_ID`. Dos problemas verificados: **Npgsql no acepta URIs `postgresql://`** (la guía de despliegue y el secret de CI usaban ese formato, que falla al arrancar) y **Npgsql solo lee `PGUSER`/`PGPASSWORD`** del entorno, no `PGHOST`/`PGDATABASE`.

**Decisión:**
- **Resolver en código, sin variables duplicadas.** `Infrastructure/Configuration/DatabaseConnectionString` resuelve por prioridad `ConnectionStrings__Default` (override de dev/compose/CI) → `DATABASE_URL` → `POSTGRES_URL` → `PGHOST`+`PGPORT`+`PGDATABASE`+`PGUSER`+`PGPASSWORD`, y normaliza todo a `keyword=value` con `NpgsqlConnectionStringBuilder`. En modo migraciones (`ApplyMigrations=true`) prefiere `DATABASE_URL_UNPOOLED` / `POSTGRES_URL_NON_POOLING` / `PGHOST_UNPOOLED`: el DDL a través de PgBouncer en transaction mode es frágil.
- **Mapeo explícito de la query de la URI:** `sslmode`, `channel_binding`, `connect_timeout`, `application_name`, `options`, `search_path`; los parámetros del proveedor (`pgbouncer`, `supa`…) se ignoran. La contraseña se decodifica con `Uri.UnescapeDataString` (Neon la URL-encodea).
- **TLS automático:** `SslMode=Require` si el host es `.neon.tech`; en local se mantiene `Prefer` para no romper compose.
- **Blob con los nombres de Vercel:** `VercelBlobConfiguration` lee `BLOB_READ_WRITE_TOKEN` + `BLOB_STORE_ID` (los mismos que `web/.env.local`), acepta el id con o sin prefijo `store_` y lo usa como fuente autoritativa; si discrepa con el del token el arranque falla nombrando ambos ids (no son secretos: aparecen en las URLs).
- **Fail-fast real:** la validación se ejecuta antes de `builder.Build()`, porque la factory de `AddSingleton<IFileStorage>` es perezosa y la configuración inválida solo aparecía en la primera subida (403 opacos en producción).
- **Observabilidad sin fugas:** el arranque registra solo el **nombre** de la variable de la que salió la conexión y el store id, nunca la cadena ni el token.

**Consecuencias:** en producción no hay que crear ni mantener variables de conexión: basta conectar la integración de Neon y el store de Blob. Dev local, `docker-compose` y CI siguen funcionando sin cambios (el override gana). Corrige un bug latente: la guía pedía pasar una URI a Npgsql. `VERCEL_OIDC_TOKEN` queda **fuera**: `handleUpload` y el cliente REST .NET necesitan credencial de escritura; migrar exigiría `handleUploadPresigned` + URLs firmadas emitidas desde .NET.


## ADR-011

**Título:** Marca visible TutHoras con nombres técnicos `AuraLearn.*` intactos
**Estado:** Vigente
**Fecha:** 2026-12-01

**Contexto:** el producto se comercializa como **TutHoras**, pero la base de código arrastra el nombre AuraLearn en la solución .NET (`AuraLearn.slnx`), los cuatro proyectos (`AuraLearn.Api`, `.Application`, `.Domain`, `.Infrastructure`), los workflows de CI, los Dockerfiles y los namespaces de C#. El pedido fue explícito: cambiar el nombre **a nivel visual**.

**Decisión:**
- **Renombrar solo la capa visible de `web/`:** `metadata` (título/OpenGraph), header y footer, landing, login, registro, checkout, paneles, onboarding y comentarios de tokens. El monograma del logo pasa de `A` a `T`.
- **Los nombres legales sí siguen la marca:** `TutHoras Costa Rica`, `TutHoras Centroamérica S.A.` y `© TutHoras, S.A.` (aparecen en checkout y footers).
- **Se conservan deliberadamente:** namespaces y proyectos .NET, `AuraLearn.slnx`, carpetas del repo, workflows y Dockerfiles. Renombrarlos cambia rutas de build, cache de CI y configuración de despliegue sin beneficio visible para el usuario.
- **Se conserva `AUTH_STORAGE_KEY = "auralearn.auth"`.** Renombrar la clave de `localStorage` invalidaría la sesión persistida de todos los usuarios activos (logout masivo) a cambio de cero cambio visual.
- **Se conserva `metadataBase = https://auralearn.cr`** hasta que exista el dominio definitivo; cambiarlo rompería OpenGraph/canonical sin un destino verificado.
- **`favicon.ico` no se toca:** es el icono por defecto de `create-next-app` (no contiene la marca). Sustituirlo requiere un asset de diseño real, fuera del alcance del renombre.

**Consecuencias:** el usuario ve TutHoras en toda la UI; el código, la infraestructura y las sesiones existentes siguen funcionando sin migración. La divergencia marca/código queda documentada aquí y en `.ai/CONTEXT_INDEX.md` para que futuras sesiones no la traten como deuda accidental. Una segunda fase, si se decide, renombraría solución, proyectos, namespaces y CI de forma atómica.

## ADR-012

**Título:** Colegio y universidad: contrato `institution` sobre columna `university`
**Estado:** Vigente · **Fecha:** 2026-12-01

**Contexto:** el producto nació como red de tutorías universitarias y el campo del tutor se llamaba `University` en entidad, 3 DTOs, criterio de búsqueda y query param. Ahora atiende también colegios, así que ese nombre miente sobre el dominio. La columna física es `university` con el índice `ix_tutors_university_rating`.

**Decisión:** renombrar el contrato a `Institution` (`?institution=`) y **conservar la columna y el índice** con `.HasColumnName("university")`; el nombre de columna es detalle de persistencia y renombrarlo exigiría DDL en producción sin beneficio para el usuario. **Sin migración**: se generó y descartó una, porque EF la llenaba con 24 `UpdateData` sobre `subjects` (drift de seed preexistente) que habría reescrito filas de `tutors`. Instituciones en una **fuente única** (`web/lib/data/institutions.ts`) usada por wizard (`<optgroup>`), perfil y filtro.

**Consecuencias:** contrato veraz, sin downtime ni migración; 201 tests en verde. Es **breaking**: `?university=` viejo devuelve resultados sin filtrar y el JSON ya no trae `university`. `web` y `api` salen del mismo push, así que la ventana es de segundos. Queda como deuda preexistente el drift de `subjects` en `HasData` vs snapshot.

## ADR-013

**Título:** Google (Firebase Auth) como único proveedor de identidad, con JWT propio emitido por el API
**Estado:** Vigente · **Fecha:** 2026-12-01

**Contexto:** el pedido fue «integrar Firebase para auth con Google, usar siempre solo Google». La app tenía registro/login propios con `PasswordHasher<User>` y `users.password_hash NOT NULL`. Dos caminos posibles: (a) aceptar el ID token de Firebase como credencial de la app, o (b) usarlo solo para identificar al usuario y seguir emitiendo el JWT propio.

**Decisión:**
- **El ID token de Firebase se canjea, no se usa como sesión.** `POST /api/auth/google` lo valida server-side y devuelve el **JWT propio de siempre** (HS256, claims `sub/email/role/name`, 8 h). Todos los guards, roles y paneles siguen sin cambios, y el frontend no puede forjar sesiones.
- **La validación es explícita, no delegada al SDK.** `FirebaseIdTokenValidator` exige `iss = https://securetoken.google.com/{projectId}`, `aud = {projectId}`, vigencia, **solo RS256** y `email_verified = true`. `FirebaseSettings` deriva emisor y audiencia del `ProjectId` y **falla al arrancar** si falta o es inválido: un `projectId` vacío produciría una URL de metadata malformada y uno de otro proyecto aceptaría tokens ajenos.
- **Rotación de llaves tratada como caso propio:** un `kid` desconocido se clasifica con `IsSigningKeyNotFound` (no «token inválido») y dispara **un** refresco del JWKS antes de reintentar. Sin esto, cada rotación de Google tumbaría el login hasta vencer el TTL de la configuración.
- **Resolución de cuenta en tres pasos:** `(external_provider, external_subject)` → email (**vincula** conservando rol y contraseña) → alta automática `Estudiante`. El vínculo real es el `sub` (estable), no el email (puede cambiar en Google); por eso se persiste aparte.
- **`password_hash` pasa a nullable** y `LoginAsync` responde 401 cuando no hay hash, en lugar de lanzar. Se mantiene el login clásico para cuentas existentes (decisión del usuario: no romper accesos).
- **Un único índice único parcial** (`external_provider, external_subject`) impone en BD que un subject externo pertenezca a una sola cuenta, sin afectar a las cuentas locales.
- **El cliente configura Firebase desde variables** (`NEXT_PUBLIC_FIREBASE_*`) con **init perezoso**: los componentes cliente se ejecutan también en el prerender del build, donde esas variables pueden faltar; inicializar a nivel de módulo rompía `next build`.

**Consecuencias:** alta sin fricción y sin contraseñas para cuentas nuevas, y los usuarios existentes conservan su acceso y su rol al entrar con Google. El diseño deja el punto de extensión listo para otro proveedor (`IExternalIdentityVerifier` + `external_provider`). Requiere configuración en dos sitios (`Firebase__ProjectId` en el API, `NEXT_PUBLIC_FIREBASE_*` en `web`) y dar de alta el dominio de producción en los *Authorized domains* de Firebase; sin lo segundo el popup falla con `auth/unauthorized-domain`. El cierre de sesión en Google no revoca el JWT propio hasta que expira (8 h), igual que antes.

---

## ADR-014

**Título:** Plataforma mono-moneda (₡ CRC) con SINPE Móvil como único método de pago
**Estado:** Vigente · **Fecha:** 2026-12-01

**Contexto:** el producto se lanzó mostrando dos monedas (toggle `CRC ₡ / USD $` en el header)
y tres métodos de pago (SINPE Móvil, Tarjeta, IBAN) de los que **solo uno existía**: el toggle
era decorativo (`aria-pressed` fijo, sin estado ni conversión) y las tabs de tarjeta e IBAN
solo mostraban «próximamente». El resultado era una promesa comercial que el sistema no podía
cumplir, y la tasa `520` estaba replicada en cuatro archivos como `Math.round(priceCrc / 520)`.

**Decisión:**
- **Moneda única `CRC`**, declarada en `web/lib/payments.ts` (`PLATFORM_CURRENCY`). Ninguna
  superficie de la UI convierte, muestra ni sugiere otra moneda.
- **Único método de pago activo: SINPE Móvil** (`ENABLED_PAYMENT_METHODS = ["sinpe"]`). El
  checkout deja de tener selector de método: una sola tarjeta SINPE visible. Tarjeta e IBAN
  se retiran de la UI (no quedan como tabs «próximamente»).
- **El contrato del backend no cambia.** `SubmitTutorApplicationRequest` y
  `UpdateTutorProfileRequest` siguen exigiendo `PriceUsd` (`InclusiveBetween(1, 100)`) y la
  columna `tutors.price_usd` permanece. Para no romperlos, el frontend envía el valor
  derivado de un **único helper documentado** (`crcToUsdReference`) que **nunca se renderiza**:
  es un requisito de contrato, no un tipo de cambio ofrecido al usuario.
- **`currency-toggle.tsx` pasa a llamarse `site-header.tsx`**: el archivo siempre exportó
  `SiteHeader`; el nombre describía un control que ya no existe.

**Consecuencias:** la promesa comercial coincide con lo implementado y desaparecen cuatro
copias de la tasa de cambio. Como el backend conserva `PriceUsd`, hay **deuda explícita**: el
campo viaja en el JSON sin consumidor visible y debe eliminarse del contrato (DTOs, servicios,
entidad, migración) cuando se aborde el backend; hasta entonces el helper es la única pieza que
depende de él. Habilitar tarjeta o IBAN en el futuro implica añadir su valor a
`ENABLED_PAYMENT_METHODS` y volver a introducir el selector en `PaymentMethodCard`.

---

## ADR-015

**Título:** Reseñas de tutores derivadas de sesiones finalizadas
**Estado:** Vigente · **Fecha:** 2026-12-01

**Contexto:** `tutors.rating` y `tutors.reviews` existían como columnas
denormalizadas desde el seed inicial, con valores ficticios (4.76-5.00 y 39-201)
que se mostraban en el directorio, la landing, el perfil y el checkout. El bloque
de «Reseñas Verificadas» del perfil era una sola reseña **literal en JSX**. No
había entidad, endpoint ni flujo para que un estudiante calificara la sesión que
acababa de recibir, pese a que el copy ya prometía «solo alumnos que completaron
sesiones pagadas pueden calificar».

**Decisión:**
- **Una reseña por reserva** (`reviews.reservation_id` único), con
  `Id`/`Stars (1-5)`/`Comment` opcional/`CreatedAt`/`UpdatedAt` y `TutorId`
  desnormalizado desde `Slot.TutorId` (la reserva no tiene FK directa al tutor).
- **Ventana de calificación:** `ReservationStatus.Completed` **o**
  `Slot.EndAt + 1 h`, lo que ocurra primero. El `Completed` es manual del tutor y
  no existe job de auto-completado, de modo que exigirlo dejaría al estudiante sin
  poder calificar; el reloj cubre ese hueco sin inventar un estado nuevo.
- **El rating del tutor se deriva solo de reseñas reales.** Los 12 tutores del
  seed bajan a `0/0` y la UI muestra la insignia «Nuevo» en vez de «0.00», para no
  comunicar una mala calificación donde no hay datos. El orden del catálogo pone
  primero a los tutores con reseñas.
- **Edición durante 24 h** desde la creación; después es inmutable. Sin
  moderación: una reseña válida se publica al instante.
- **Privacidad:** el contrato público expone solo `StudentDisplayName`
  («Mariana C.»), calculado en el servidor. El nombre completo nunca se serializa.
- **`ReservationService` y `ReservationDto` no se tocan**: la reserva no se
  auto-completa al reseñar y la liquidación (`TutorPayout`) sigue siendo del tutor.

**Consecuencias:** el rating deja de ser un dato de marketing y pasa a ser
observable. El catálogo arranca sin ratings (los tutores seed aparecen como
«Nuevo») hasta que se acumulen reseñas, lo que es deliberado y reversible
cargando reseñas por API o restaurando el seed. Deudas declaradas: (1) el alta de
la reseña y el recomputo del tutor son dos `SaveChanges` sin transacción
explícita —el recomputo es idempotente, así que la siguiente reseña corrige
cualquier desfase—; (2) `web/lib/reviews.ts` duplica la regla de 1 h solo para
decidir si se muestra el botón, con el servidor como autoridad
(`422 REVIEW_NOT_ELIGIBLE`); (3) `reservations` no tiene `CompletedAt`, por lo que
la ventana se calcula con `Slot.EndAt`.

---

## ADR-016

**Título:** Contenido de la landing configurable desde el panel (fila única con documento JSON)
**Estado:** Vigente · **Fecha:** 2026-12-02

**Contexto:** todo el copy de la portada —titular, franja de instituciones,
pilares, disciplinas, pasos, testimonios, bloque de captación de tutores, FAQ,
CTA final, footer y menú del header— vivía en **constantes de módulo** repartidas
en `web/components/landing/*`. Cambiar un texto o el orden de las secciones exigía
un commit, un build y un redeploy. Las instituciones de la franja tampoco eran
editables (siglas, color e icono fijos) y no existía forma de ocultar los
testimonios.

**Decisión:**
- **Fila única `landing_settings`** (id `00000000-0000-0000-0000-000000000002`)
  con el documento completo serializado en `content text` + `updated_at` +
  `updated_by_user_id`, el mismo patrón que `booking_rules`. Se descartaron
  tablas normalizadas por sección: la portada se edita como una unidad y el
  contrato tipado + la validación ya viven en Application, así que 3+ tablas y
  varios endpoints no aportaban nada a cambio de más migraciones.
- **`text` y no `jsonb`:** el documento nunca se consulta por dentro (siempre se
  lee y se escribe entero), así que `jsonb` solo añadiría un mapeo tipado de
  Npgsql sin beneficio.
- **Contrato tipado** `LandingContentDto` (Application) con una propiedad por
  sección + `Sections[] { key, enabled }`, donde **el índice es el orden**. Ocultar
  una sección nunca borra su contenido: se puede reactivar tal cual.
- **`LandingContentValidator`** es la única puerta de escritura: exige las 10
  claves exactamente una vez, hero no ocultable, conteos por lista, longitudes de
  texto, iconos y tonos contra **listas cerradas** y enlaces solo internos (`/…`)
  o anclas (`#…`).
- **Iconos y tonos como claves, nunca como clases Tailwind.** Se guarda
  `verified` o `tertiaryFixed`; el frontend los traduce en
  `web/lib/landing/tones.ts` e `icons.ts`. Así el panel no puede inyectar CSS
  arbitrario y Tailwind (JIT) siempre ve clases literales.
- **Los textos actuales son el seed y el fallback.** `web/lib/landing/landing-defaults.json`
  es la fuente única: el frontend la importa en build y
  `web/scripts/export-landing-defaults.mjs` la embebe en
  `LandingContentDefaults.SeedJson`. Si la fila no existe, `GET /api/landing`
  sirve ese documento; el build de Next nunca depende del API.
- **Publicación inmediata con caché corta:** `fetch(..., { next: { revalidate: 60 } })`
  en `web/lib/landing/server.ts`. No hay borrador/publicar separado.
- **Alcance del interruptor «mostrar reseñas»:** solo la sección de testimonios
  de la portada. Los ratings de los tutores y las reseñas del perfil siguen
  visibles (son datos reales, ADR-015).
- **Header fuera de la portada:** se usa en ~16 páginas, así que acepta una prop
  opcional y, sin ella, lee del hook `useLandingContent` (caché de módulo con los
  defaults de inmediato) para no bloquear ni provocar layout shift.

**Consecuencias:** marketing deja de necesitar deploy para cambiar textos,
instituciones, testimonios u orden de secciones. La portada pasa de estática a
ISR de 60 s (una entrada `revalidate` visible en el build). Mantener el seed
sincronizado exige ejecutar el script tras editar el JSON; el contrato está
duplicado en `web/lib/types/landing.ts` (TS) y `LandingContentDto.cs` (C#), con
tests que garantizan que el seed deserializa y valida. Fuera de alcance: subir
logos de instituciones a Vercel Blob, generar testimonios desde reseñas reales y
migrar el catálogo `INSTITUTIONS` del wizard/filtro (sigue en código para no
romper datos históricos de tutores).

**Ampliación 2026-12-04 (v0.26.0, `docs/plans/2026-12-04-content-editor-postular/`):**

- **El documento cubre más de una página.** Se añadió el nodo `postular` (insignia, titular,
  párrafo y hasta 6 ventajas con icono) para la columna izquierda de `/postular`. Se mantiene
  **un solo** documento, endpoint y validador: el nombre `landing_settings` es histórico y ya
  no significa «solo la portada».
- **Los nodos nuevos son aditivos.** Se insertan **antes de `UpdatedAt`** (el record es
  posicional) y el servicio los rellena con los defaults (`WithBlanks`) cuando la fila guardada
  no los tiene. Sin migración y sin romper el `PUT` del editor anterior.
- **El editor deja de duplicar el listado.** Las píldoras de sección y la tarjeta «Secciones y
  orden» desaparecieron: un `ContentSidebar` sticky concentra el orden, la visibilidad y la
  selección, con «Página Postular» y «Menú y pie de página» como bloques globales fijos.
- **El chrome es una entrada, no un pie de página.** Antes se pintaba siempre al final del
  editor; ahora solo aparece al seleccionarlo, para que el formulario de la derecha sea siempre
  el del bloque elegido.
- **El copy de la portada y el de `/postular` se mantienen separados** (`tutorCta` vs
  `postular`): son audiencias y momentos distintos; unificarlos acoplaría dos rutas.

---

## ADR-017

**Título:** Canal de sesión — evento de Google Calendar con Meet creado al confirmar el pago
**Estado:** Vigente · **Fecha:** 2026-12-02

**Contexto:** `docs/plans/2026-10-11-tutor-portal-phase2/gaps-analysis.md` marcaba como P1 más
crítico que «no existe cómo entrar a una sesión reservada», y el checkout ya prometía «el enlace
privado se sincroniza tras confirmar el pago». El login es Firebase y **solo devuelve el ID token**:
el `OAuthCredential.accessToken` se descarta y no se pide ningún scope de Calendar, así que la sesión
del usuario no sirve para agendar. Crear Meet sin más exige o bien un segundo consentimiento OAuth
por cada tutor, o bien una cuenta de plataforma con refresh token.

**Decisión:**
- **Cuenta de plataforma.** `GoogleCalendarSettings` guarda `ClientId` + `ClientSecret` +
  `RefreshToken` de una cuenta dedicada (p. ej. agenda@tuthoras). El backend acuña access tokens de
  ~1 h cacheados en memoria y los refresca con 2 min de margen. Cero fricción para el tutor.
- **Se crea al confirmar el pago, no al reservar.** Los dos caminos a `Confirmed`
  (débito del monedero y aprobación del Admin) invocan `ReservationMeetCoordinator`; una reserva
  `PendingPayment` puede expirar o rechazarse y dejaría reuniones huérfanas.
- **Fail-safe, nunca fail-closed.** El coordinador no lanza: persiste el diagnóstico en
  `reservations.meet_sync_error` y la confirmación del pago sigue adelante. `POST
  /api/reservations/{id}/meet` (Admin o tutor dueño, idempotente) reintenta.
- **Integración opcional.** Sin las tres variables el arranque registra `DisabledMeetingScheduler`;
  el endpoint responde 503 `MEET_NOT_CONFIGURED`. Con configuración **parcial** el arranque falla
  (mismo criterio que `FirebaseSettings`/`JwtSettings`).
- **Puerto `IMeetingScheduler`** en Application: ningún otro archivo conoce Google. Cambiar a Zoom
  o a Meet REST (`spaces.create`) es reemplazar una clase de Infrastructure.
- **Sin SDK.** `events.insert?conferenceDataVersion=1&sendUpdates=all` con
  `conferenceData.createRequest.conferenceSolutionKey.type = hangoutsMeet` y lectura de
  `entryPoints[entryPointType=video]` (la conferencia se materializa de forma asíncrona: se relee el
  evento hasta 4 veces). Mismo criterio que `VercelBlobFileStorage`: una dependencia menos.
- **Cancelar o rechazar borra el evento** con `sendUpdates=all`; las sesiones **completadas** se
  dejan como historial del organizador.

**Consecuencias:** el producto cumple la promesa del checkout y desaparece el P1 de gaps. Se
persisten cuatro columnas nullable en `reservations` (sin backfill; las reservas previas obtienen el
enlace por `POST /meet`). Riesgos declarados: (1) un refresh token de una app OAuth en «Testing»
**caduca a los 7 días** —hay que publicar el consent screen o regenerarlo—; (2) la llamada es
**inline** (~0.5-1.5 s) en el approve porque no hay worker; (3) los tutores del seed no tienen
`UserId`: el evento se crea sin invitarlos por correo; (4) la ventana de «Unirse» (15 min antes / 30
después) es solo UX en `web/lib/sessions.ts`, el enlace es válido fuera de ella.

---

## ADR-018

**Título:** Foto de Google del usuario en `users.photo_url` y menú de cuenta en el header
**Estado:** Vigente · **Fecha:** 2026-12-03

**Contexto:** Con Google como único proveedor (ADR-013) el ID token ya trae el claim `picture`,
pero el frontend descartaba `credential.user.photoURL` y el backend no leía el claim: el header
solo podía mostrar el nombre. Además el header tenía una CTA fija «Reservar un Tutor» a `/tutores`
duplicando el enlace «Buscar Tutores» del CMS, y el estado autenticado se reducía a un botón
«Mi Panel» + «Cerrar sesión» sin indicar quién estaba dentro.

**Decisión:**
- **La foto se persiste desde el servidor, no desde el cliente.** El claim `picture` del ID token
  **ya verificado** viaja en `ExternalIdentity.PhotoUrl`, se sanea en `FirebaseIdTokenValidator`
  (solo `http`/`https`, ≤500 caracteres) y se guarda en `users.photo_url` al hacer login. Un token
  sin `picture` **no borra** la foto existente ni provoca escrituras.
- **El JWT no transporta la foto.** `AuthResponse` y `GET /api/auth/me` la devuelven; `/me` pasó a
  leer de la base (de paso corrige que `email` no se mapeaba). Así una foto nueva no exige re-login
  ni invalida tokens.
- **Prioridad del avatar:** foto de perfil propia del tutor (`tutors.photo_path`) → foto de Google →
  iniciales. La primera la gestiona el producto y es la que el estudiante ve en el directorio.
- **El header no abre el popup de Firebase.** Sin sesión muestra un botón primario que navega a
  `/login`, donde ya vive el manejo de `auth/unauthorized-domain` y los errores del popup.
- **Se retira `chrome.nav.ctaLabel` del contrato del CMS.** Duplicaba «Buscar Tutores»; mantener el
  campo tras quitar el botón dejaría un control del editor sin efecto. `panelLabel` se reutiliza como
  `aria-label` del menú para no dejar otro campo huérfano.

**Consecuencias:** la tabla `users` gana una columna nullable (migración `AddUserPhotoUrl`) sin
backfill: las cuentas viejas caen a iniciales hasta su siguiente login con Google. Estudiantes y
admins no pueden subir foto propia; si se necesita, se replica el patrón de `TutorPhotoService`.
Los JSON de `landing_settings` ya guardados con `ctaLabel` siguen deserializando (se ignora) y se
limpian al guardar desde el editor.

## ADR-019

**Título:** Comisión de plataforma configurable y liquidación por lotes al tutor por SINPE
**Estado:** Vigente · **Fecha:** 2026-12-03

**Contexto:** El pago al tutor se acreditaba al completar la sesión como un `WalletEntry`
`TutorPayout` con **el 100 % de `PriceCrc`**, y no existía ninguna forma de **sacar** ese dinero:
ni endpoint, ni entidad, ni UI. El tutor veía un saldo creciente que no podía cobrar. Además el
acreditado se escribía en **dos `SaveChanges` sin transacción** y `wallet_entries` no tenía unique
por reserva, de modo que un doble clic en «Completar sesión» podía acreditar dos veces.

**Decisión:**

- **Comisión configurable en `booking_rules.platform_commission_percent`** (entero 0-50,
  `null` = sin definir → default **10 %**). Se aplica al **completar** la sesión, no al reservar:
  lo que importa es la comisión vigente al liquidar. **No hay recálculo retroactivo**: las
  sesiones ya completadas conservan el neto con el que se acreditaron.
- **El cierre de sesión y el crédito son una sola transacción**
  (`IReservationRepository.CompleteWithPayoutAsync`), con un **índice único parcial**
  `ux_wallet_entries_tutor_payout_reservation` (`WHERE reason = 3`) como guardián real en BD.
- **La liquidación es una entidad de lote**, no un movimiento suelto:
  `tutor_payout_batches` (total, `confirmation_number` **único**, monto declarado, teléfono,
  comprobante adjunto, notas, admin que lo registra) + `tutor_payout_items` (una reserva por lote,
  índice único). El débito del monedero es un `WalletEntry` con `Reason = PayoutTransfer` y
  `payout_batch_id`.
- **El total se calcula desde el ledger**, nunca desde `Reservation.PriceCrc`: un cambio posterior
  de tarifa o de comisión no puede alterar dinero ya devengado. El `AmountCrc` del comprobante debe
  **coincidir** con ese total; si no, 422 con `expectedAmountCrc`.
- **El comprobante se valida contra los metadatos reales del storage** (`GetInfoAsync`: tipo y
  tamaño), con el mismo patrón que los documentos de verificación (ADR-009). Categoría propia
  `comprobante` en la whitelist del blob, bajo el id del Admin que registra el giro.
- **Lote + líneas + débito en una transacción**, con `SELECT … FOR UPDATE` del usuario tutor
  (mismo mecanismo que `TryDebitAsync`, ADR-006).
- **Una sesión puede girarse sola o en grupo**; el panel agrupa por tutor porque un giro siempre
  es a un único destinatario (`PAYOUT_MIXED_TUTORS`).

**Consecuencias:** el tutor tiene ahora `GET /api/tutors/me/payouts` (pendiente, girado, saldo e
historial), cerrando el P1 documentado desde el análisis de gaps. La migración `AddTutorPayouts`
**falla a propósito** si existieran créditos duplicados por reserva: hay que deduplicar antes
(consulta en el `ROLLBACK MANUAL`). Persisten dos deudas: el comprobante **del estudiante** sigue
sin subida de archivo, y no hay worker que cierre sesiones automáticamente (el tutor debe pulsar
«Completar» para que exista algo que girar).

## ADR-020

**Título:** Cuentas desactivables con revocación de sesión y Admin con acceso al panel de tutor
**Estado:** Vigente · **Fecha:** 2026-12-03

**Contexto:** El panel Admin solo podía **leer** usuarios: no había forma de suspender una cuenta
sospechosa ni de corregir un dato. `User` no tenía estado. Además el menú del Admin era plano y no
incluía las rutas del tutor, aunque un administrador puede ser también tutor de la plataforma.

**Decisión:**

- **`users.is_active` (default `true`) + `deactivated_at` + `deactivation_reason`**, no borrado
  físico: el historial de reservas, reseñas y ledger debe sobrevivir.
- **Desactivar tiene cuatro efectos reales** y ninguno es cosmético:
  1. **Login bloqueado** con **403 `ACCOUNT_DISABLED`** (no 401, que significa «credenciales
     inválidas»). En el login local la contraseña se verifica **antes** que el estado para no
     revelar qué cuentas están suspendidas.
  2. **Revocación de sesiones**: `JwtBearerEvents.OnTokenValidated` consulta la BD con caché de
     **30 s** (`AccountStatusCache`). Sin esto, el JWT vigente seguiría válido hasta 8 h.
     El puerto `IAccountStatusInvalidator` vive en `Application` (que no depende del caché de
     ASP.NET) y lo implementa el API en memoria; al desactivar se invalida la entrada para que el
     efecto sea inmediato en la instancia que atendió la petición.
  3. **Catálogo**: el tutor desaparece de `GET /api/tutors` y su `/tutores/{id}` responde 404.
  4. **Reversible** desde el mismo panel, limpiando fecha y motivo.
- **Invariantes:** nadie puede desactivarse a sí mismo (`USER_CANNOT_DEACTIVATE_SELF`) y no se puede
  desactivar al **último Admin activo** (`USER_LAST_ADMIN_ACTIVE_REQUIRED`) — distinto de
  `USER_ROLE_LAST_ADMIN_REQUIRED`, que protege la degradación de rol.
- **El email no es editable** desde el panel: es la llave de vinculación con Google
  (`external_subject` es estable, el email no).
- **Admin como tutor:** `AvailabilityController` → `[Authorize(Roles = "Tutor,Admin")]`,
  `GetTutorSessions`/`Complete` aceptan `Admin`, y el guard de `/tutor/disponibilidad` también.
  El servicio sigue validando la propiedad con `Slot.Tutor.UserId`, así que un Admin sin perfil de
  tutor recibe 403. El grupo «Mi panel de tutor» del menú **solo aparece si el Admin tiene fila
  `Tutor`** (sonda `useHasTutorProfile`, cacheada por token).

**Consecuencias:** la revocación es por proceso: con varias instancias, el peor caso vuelve a ser
el TTL de 30 s, no la vida del token. Desactivar a un tutor **no** cancela sus reservas futuras
(queda como deuda explícita). El caché en memoria implica que reiniciar el API no tiene efecto
sobre el estado (se relee de BD).

## ADR-021

**Título:** Bloque de sesiones continuas con un solo comprobante SINPE
**Estado:** Vigente · **Fecha:** 2026-12-03

**Contexto:** el estudiante solo podía reservar **una hora** por compra
(`CreateReservationRequest` tiene un único `SlotId`, un `Reservation` un único
`Slot`) y la UI ofrecía un «Pack 4 Sesiones» deshabilitado que no existía en el
backend. Para una tutoría larga había que repetir el checkout N veces, con N
comprobantes y N aprobaciones del Admin. El obstáculo real era
`reservations.confirmation_number`: su índice único era **global**, así que dos
reservas no podían compartir el número de un mismo SINPE.

**Decisión:**

- **Grupo de reserva** (`reservations.booking_group_id`) compartido por las N
 sesiones de una compra. Null = reserva suelta, que conserva el comportamiento
  anterior.
- El único de `confirmation_number` pasa a **parcial** (`WHERE booking_group_id IS
  NULL`) y nace `ux_reservations_group_confirmation` (un bloque, un comprobante).
- **Horas consecutivas obligatorias** (`EndAt[i] == StartAt[i+1]`), mismo tutor y
  1..4 sesiones. Un bloque es una tutoría extendida, no un carrito de horas sueltas:
  por eso no se permiten huecos ni tutores mezclados.
- **Todo o nada al persistir** (`TryAddRangeAsync` en transacción). El índice
  único parcial `ux_reservations_active_slot` sigue siendo el guardián real; si
  otra reserva gana una hora entre la validación y el guardado, no se crea ninguna
  y se responde 409. Si ya se había debitado el monedero, se **compensa**.
- **Un comprobante por bloque**: `SubmitComprobanteAsync` valida el monto contra el
  **total** del grupo y escribe número/monto/teléfono en todas las reservas en una
  transacción. `DecideAsync` aprueba o rechaza el bloque entero.
- **Monedero como pago total, no parcial**: si el saldo cubre la suma se paga todo
  del monedero; si no, cae a SINPE del total. Nunca «parte y parte», que dejaría el
  bloque con dos comprobantes.

**Consecuencias:** el checkout muestra todas las sesiones y el monto total; una sola
hora también pasa por `/block` para tener un único camino de creación. Quedan dos
deudas explícitas: cancelar una sola sesión de un bloque no está contemplado (se
cancela sesión a sesión, generando créditos separados) y la compensación de una
carrera usa `CancellationCredit` como motivo prestado.

## ADR-022

**Título:** Comprobante de pago con archivo obligatorio y toasts globales
**Estado:** Vigente · **Fecha:** 2026-12-04

**Contexto:** el checkout mostraba un dropzone para adjuntar el comprobante SINPE, pero era
un `<div>` **sin handler**: no había `<input type="file">` ni endpoint. La validación real
era solo el número de referencia, y el propio copy lo admitía («el archivo adjunto se
habilita con el módulo de storage»). Al mismo tiempo, los errores de validación se mostraban
solo inline, y con el motor de reserva *sticky* el mensaje podía quedar fuera de pantalla en
móvil. Además, el incidente `22001 value too long` demostró que un error de validación podía
llegar al usuario como un 500 opaco.

**Decisión:**

- **El archivo es obligatorio** para enviar el comprobante. El número de referencia solo no
  prueba el pago; la evidencia es el documento (ADR-019 ya lo exige en el giro al tutor).
  Un único contrato, `ComprobanteAttachmentRequest`, sirve a los dos flujos.
- **El servidor valida los metadatos reales** (`GetInfoAsync`) y **exige que la ruta cuelgue
  del id del estudiante**. Confiar en el cliente habría permitido adoptar el comprobante de
  otro usuario conociendo su pathname (GOTCHA-037).
- **Validaciones de entrada en el servicio, no en la BD**: la clave de idempotencia y la
  materia se rechazan con 422 antes del INSERT. Un 500 de Postgres es un fallo nuestro, no
  un mensaje para el usuario (GOTCHA-035).
- **La materia se persiste** (`reservations.subject`) y se valida contra las materias del
  tutor. Antes se elegía y se descartaba, así que el tutor nunca sabía qué preparar.
- **Toasts con `@base-ui/react/toast`** (ya instalado, sin dependencias nuevas), montados una
  vez en el layout raíz. **No reemplazan** los mensajes inline: el inline da contexto del
  campo y el toast garantiza visibilidad global.
- **Mirar un día no reserva**: se separa `viewDayKey` (lo que el usuario mira) de
  `activeDayKey` (lo que tiene seleccionado). El auto-select anterior creaba selecciones
  invisibles al navegar por el calendario.

**Consecuencias:** el envío del comprobante requiere una subida previa al storage, así que el
CTA debe esperar (estado `uploading`). En dev sin Blob se usa el endpoint multipart nuevo.
Queda como deuda mostrar el comprobante al estudiante en `/estudiante/reservas` (hoy solo el
Admin lo ve) y el motivo `WalletEntryReason` prestado para compensaciones de carrera.

---

## ADR-023

**Título:** App Flutter nativa para estudiantes y tutores + catálogos de plataforma servidos por la API
**Estado:** Vigente · **Fecha:** 2026-12-06

**Contexto:** el producto solo tenía cliente web (`web/`). Se pide un cliente móvil
para los dos roles operativos (estudiante y tutor) que cubra login, panel por
perfil, búsqueda de tutores, reservas con pago SINPE y monedero. Al mismo tiempo,
la app necesita los catálogos que hoy viven **hardcodeados** en el cliente web
(`web/lib/data/institutions.ts`, `web/lib/data/tutors.ts`, `SUPPORTED_TIME_ZONES`
en `web/lib/api.ts`). Duplicarlos en Dart crearía una tercera fuente de verdad y
haría que añadir una institución exigiera dos despliegues.

**Decisión:**

- **Cliente Flutter nativo** en `app/`, solo Android + iOS. No Flutter Web en
  fase 1: evita CORS (`Cors__Origins`/`api/vercel.json`) y permite usar los
  endpoints **multipart** ya existentes en lugar de Vercel Blob.
- **Stack:** Riverpod + `go_router` + `dio` + `freezed`/`json_serializable`.
  El estado se modela como `idle | loading | error | success`, espejo de los
  hooks del web.
- **Auth solo Google Sign-In**: `firebase_auth` + `google_sign_in` →
  `signInWithIdToken` → `POST /api/auth/google`, el mismo contrato que usa el
  web. Se conserva el JWT propio de 8 h; **no hay refresh token**, así que la
  app re-emite sesión repitiendo el login con un idToken fresco.
- **Catálogos en la API, no en el cliente**: tabla singleton
  `platform_catalogs` con columna `content` JSON (mismo patrón que
  `landing_settings`, ADR-016) servida por `GET /api/catalogs` **anónimo**, con
  fallback a los defaults del código cuando la fila no existe. Contiene
  instituciones y sus grupos, niveles, disponibilidades, filtros de valoración,
  zonas horarias IANA, materias sugeridas, rango y paso de precio, máximo de
  sesiones por bloque y tipo de cambio de referencia CRC→USD.
- **El web adopta el endpoint con fallback** a sus constantes actuales, para no
  romper la build si la API no responde. La duplicación se elimina en una fase
  posterior con el editor en `/admin/configuracion`.
- **Fuera de alcance fase 1:** panel `/admin`, wizard de postulación de tutor,
  documentos de verificación, landing pública y pizarra realtime.

**Consecuencias:** un tercer gate de CI (`app-ci.yml`) y un tercer apartado en
`PROTOCOLS.md`. La app no puede introducir reglas de negocio: todo lo que sea
validación vive en `api/`. Los catálogos quedan en solo lectura hasta que se
construya su editor. Queda como deuda: editor de catálogos, notificaciones push
y publicar la app en las tiendas.

## ADR-024

**Título:** Configuración crítica con arranque fail-fast, contrato de error unificado y validación de entorno en el build
**Estado:** Vigente · **Fecha:** 2026-12-06

**Contexto:** una auditoría de configuración de `api/`, `web/`, `app/` e
infraestructura encontró fallos que degradaban **en silencio**:

- `CreateFileStorage` devolvía `LocalFileStorage` si faltaba
  `BLOB_READ_WRITE_TOKEN`. En Vercel el filesystem es efímero: los comprobantes
  de pago y los documentos de verificación se aceptaban y se perdían al reciclar
  la instancia. El propio comentario de `Program.cs` y ADR-009 decían lo
  contrario.
- `Sinpe:ReceptorPhone ?? "88888888"` publicaba un número de pago de prueba a
  los estudiantes si el despliegue olvidaba la variable.
- `Cors__Origins` vacía fuera de Development apenas imprimía un `AVISO`; la API
  arrancaba «sana» y el navegador bloqueaba todo.
- `POST /api/auth/login`, `/register` y `/google` no tenían límite de intentos.
- No había excepción global: un 500 devolvía body vacío sin correlación.
- En `web/`, cinco módulos hacían `process.env.NEXT_PUBLIC_API_URL ??
  "http://localhost:5037"`. Un deploy sin la variable desplegaba un bundle que
  apuntaba al localhost del desarrollador.

**Decisión:**

1. **Fail-fast fuera de Development** para Blob, `Sinpe__ReceptorPhone` y
   `Cors__Origins`. El proceso de migraciones (`ApplyMigrations=true`) queda
   exento: solo abre la BD y termina.
2. **Se conserva el contrato `{ error }`** en los 500 (con `traceId`) en lugar de
   migrar a `ProblemDetails`. `web/lib/api.ts` y el `ApiClient` de Flutter ya
   parsean ese shape; adoptar RFC 7807 habría roto dos clientes para ganar nada.
3. **Rate limiting nativo** (`AddRateLimiter`, sin NuGet nuevo): ventana fija de
   10 req/min por IP en los endpoints anónimos de auth, con `UseForwardedHeaders`
   delante para que la partición sea por la IP real del cliente.
4. **Validación de entorno en el build** del web (`scripts/check-env.mjs` en
   `prebuild`) y lectura única desde `lib/env.ts`. `localhost` es un error en
   producción, no un fallback.
5. **Cabeceras y SEO en `next.config.ts` y convenciones de metadata**, no en
   `vercel.json`: dos fuentes de cabeceras se desincronizan.
6. **CSP en `Report-Only`** hasta observar violaciones con Firebase Auth, Blob y
   Google Fonts; luego se endurece.

**Alternativas descartadas:**

- *Warning + fallback silencioso* (estado anterior): exactamente el origen de
  los tres incidentes de dinero/datos.
- *`ProblemDetails` en todo el API*: más estándar, pero incompatible con el
  contrato que ya consumen los dos clientes.
- *Serilog / OpenTelemetry / Sentry*: requieren ADR de librería y no eran
  necesarios para tener correlation-id y logs estructurados (el framework ya
  provee `AddJsonConsole` + scopes).
- *`proxy.ts` con cookie de sesión*: la sesión vive en `localStorage`; migrarla
  toca el flujo de auth completo. Queda como deuda.

**Consecuencias:**

- Un despliegue mal configurado ya no arranca: el error aparece en el log del
  contenedor con la variable exacta que falta.
- `docs/ops/SECRETS.md` pasa a ser la fuente única de la matriz de variables y
  `docs/ops/deploy-runbook.md` el checklist de consolas.
- Coste asumido: romper el arranque exige que el runbook esté completo antes del
  primer deploy (por eso se versiona en el mismo cambio).

---

## ADR-025

**Título:** La cuenta SINPE publicada al estudiante pasa a ser configuración editable por el Admin
**Estado:** Vigente · **Fecha:** 2026-12-08

**Contexto:** el checkout mostraba tres datos de pago al estudiante:

- el **número receptor**, que venía solo de `Sinpe__ReceptorPhone`
  (appsettings/env, ADR-024);
- el **nombre del titular**, escrito a mano en
  `components/checkout/payment-method-card.tsx` («TutHoras Centroamérica S.A.»);
- el **motivo** del pase, idéntico en JSX y en la app Flutter
  (`AURALEARN-TUTORIA`).

Cambiar cualquiera de los tres exigía un despliegue, y un cambio de cuenta
bancaria dejaba a los estudiantes pagando a un titular que ya no correspondía
con el número. Además, el `GET /api/reservations/{id}` no devolvía el número: el
checkout caía a `?? "88888888"` tras un refresco.

**Decisión:**

1. Nueva **fila singleton en BD** `sinpe_account` (`receptor_phone`,
   `receptor_name`, `payment_reason`, auditoría), mismo patrón que
   `booking_rules`, `landing_settings` y `platform_catalogs`. Es la cuarta vez
   que se resuelve igual: configuración operativa editable ⇒ tabla de una fila,
   no `appsettings`.
2. `GET api/sinpe-account` es **anónimo**: los tres valores se muestran al
   estudiante por diseño y no son PII de usuarios. `PUT api/admin/sinpe-account`
   exige rol Admin y devuelve 422 con `{ error }` (`SINPE_ACCOUNT_INVALID_*`).
3. El **fail-fast de arranque se conserva** (ADR-024): `Sinpe__ReceptorPhone`
   sigue validándose y actúa como seed y como fallback cuando la fila no existe,
   de modo que una BD recién migrada nunca publica un número vacío.
4. `PaymentInfoDto` publica `ReceptorName` y `PaymentReason` como propiedades
   `init` (el record posicional no cambia), y el checkout prioriza la respuesta de
   creación → la cuenta configurada → vacío. **Nunca** un número por defecto.

**Alternativas descartadas:**

- *Ampliar `SinpeConfig` con titular y motivo*: los hace consistentes pero no
  editables en runtime, que era el pedido concreto.
- *Meterlos en `booking_rules`*: mezcla dominios (pago vs. política de reserva) y
  obliga a que el editor de reglas valide un número de teléfono.
- *Un endpoint `/api/config` genérico*: solapa con `/api/catalogs` y no aporta
  nada mientras la cuenta SINPE sea lo único que necesita el checkout.

**Consecuencias:**

- `/admin/sinpe` es la fuente de verdad operativa; `SECRETS.md` sigue exigiendo
  la variable porque el arranque la valida.
- La app Flutter queda **desalineada**: `checkout_screen.dart` todavía hardcodea
  `88888888` y `AURALEARN-TUTORIA`. El contrato nuevo es aditivo, así que no
  rompe, pero es deuda con prioridad alta (un cambio de cuenta deja al móvil
  pagando a la anterior).
- `SinpeAccountService` necesita `UpsertAsync`+validador explícito: FluentValidation
  no valida por estar en DI (GOTCHA-052).

---

## ADR-026

**Título:** Pizarra colaborativa dentro de Google Meet con Firebase Realtime Database como transporte y *rules* como autorización
**Estado:** Vigente · **Fecha:** 2026-12-09

**Contexto:** el pedido fue la pizarra **dentro de la reunión**, no una página
aparte. El canal de sesión ya existe (Google Calendar + Meet, ADR-017), y la
plataforma ya tiene Firebase Auth como proveedor de identidad (ADR-013): cada
`User.ExternalSubject` es un UID de Firebase.

Se evaluaron tres transportes y los tres primeros se descartaron por límites de
la plataforma, no por preferencia:

| Opción | Por qué no |
|---|---|
| SignalR en el contenedor de Vercel | `maxDuration` de 300 s (800 s como máximo): un WebSocket persistente no cabe en el modelo de ejecución |
| Firestore | 1 escritura/s **por documento**: habría que trocear cada trazo en decenas de documentos |
| Postgres + polling | latencia inaceptable y presión constante sobre el *pooler* de Neon |
| **RTDB** | pensada para escrituras frecuentes por nodo; `onChildAdded` reconstruye el lienzo al entrar |

**Decisión:**

1. **RTDB es el transporte**, con un nodo por sala: `whiteboard/{roomId}/events/{seq}`
   y `whiteboard/{roomId}/checkpoint`.
2. **La autorización son las *rules*, no un token de sala.** `participants` es un
   **mapa** `uid→true` para que la regla se resuelva con
   `data.child('participants').child(auth.uid).exists()` (un array en RTDB se
   guarda como `{"0":…}` y obligaría a recorrer índices).
3. **El API escribe el *grant*** `whiteboard_rooms/{roomId}` con credenciales de
   administrador, que no pasan por las reglas. Los clientes solo leen ese nodo.
4. `events/{seq}` exige `authorUid == auth.uid`: nadie firma trazos como otra
   persona. `$other` deniega todo lo que no sea `whiteboard_rooms` o `whiteboard`.
5. El **add-on vive en el `web/` de Vercel**, no en Firebase Hosting: un solo
   despliegue, un solo dominio y el mismo `next.config.ts` que controla el
   encuadre.

**Alternativas descartadas:**

- *Servidor propio de WebSockets en un VPS*: resuelve el límite pero añade un
  proceso, un dominio y un punto de fallo para un requisito de dos participantes.
- *Token de sala firmado en lugar de reglas*: el token habría que validarlo en un
  servidor intermedio; RTDB no ejecuta código propio, así que sin *rules* no hay
  dónde validarlo.
- *Yjs/CRDT sobre WebRTC*: menos infraestructura, pero exige señalización y un
  servidor de apoyo igualmente, y no deja rastro consultable del cierre.

**Consecuencias:**

- **RTDB no se puede probar en local**: el SDK exige `addOnOrigins` con `https`
  y Meet inyecta `meet_sdk`. La validación es contra producción.
- La REST de RTDB exige **dos** scopes (`firebase.database` + `userinfo.email`) y
  el claim `iat`; con uno solo el canje devuelve un token que falla con 401
  (GOTCHA-075). `GET /api/whiteboard/diagnostics` (Admin) distingue el paso que
  falla.
- Las *rules* se despliegan con `firebase/deploy-rules.mjs` (service account,
  sin Firebase CLI) y el script **relee** lo aplicado para confirmar.
- El plan preveía una Cloud Function de barrido para *grants* vencidos; **no está
  implementada** y hoy nada purga `whiteboard/{roomId}`. Con ~4 MB por hora de
  dibujo y 1 GB de almacenamiento gratuito, son unos 2-3 meses de uso normal:
  hay que resolverlo antes de crecer, y la forma correcta es purgar solo salas
  con `expiresAt` vencido (nunca al cerrar: reabrir una sala guardada debe
  conservar el lienzo).

---

## ADR-027

**Título:** Sala de pizarra ligada a la reserva, identidad por ID token y log fuera del transporte
**Estado:** Vigente · **Fecha:** 2026-12-09

**Contexto:** con el transporte decidido (ADR-026) quedaba definir **quién** entra,
**cuándo** y **dónde vive el dato**. Un lienzo colaborativo puede filtrar
información entre reservas si la sala no está atada a algo que el servidor ya
valida.

**Decisión:**

1. **La sala es la reserva.** `roomId = reservation.Id.ToString("N")`: no hay
   tabla de salas ni identificador aleatorio. Abrir la pizarra exige ser
   partícipe de una reserva `Confirmed`.
2. **Ventana propia, más ancha que la de la reunión**: abre 15 min antes y vive
   **2 h después** del fin. `whiteboardWindow` en `web/lib/sessions.ts` es espejo
   del servidor; no depende de `meetLink` (que con Google Calendar deshabilitado
   puede no existir) y por eso el panel no usa `joinWindow` (GOTCHA-072).
3. **La identidad es el ID token de Firebase**, no el JWT del API: las reglas
   comparan `auth.uid`, así que el navegador se autentica con el mismo proveedor
   de ADR-013. Un solo login en el panel lateral sirve para ambos marcos (side
   panel y main stage comparten partición de storage).
4. **El *grant* incluye al solicitante siempre.** Los tutores del seed no tienen
   `UserId`, así que exigir identidad de Firebase a **ambos** devolvía 422 a
   reservas perfectamente válidas (GOTCHA-073). El otro lado solo entra si está
   vinculado; el que abre siempre entra.
5. **El transporte nunca escribe en Postgres.** El log se persiste **solo al
   cerrar**: `finalize` recibe el log completo (leído del nodo, no del estado
   local, para no perder los trazos del otro participante) y lo guarda como
   `jsonb` en `whiteboard_sessions`, una fila por sala. `finalize` es idempotente
   y acepta un log más completo (cierre brusco recuperado del checkpoint).
6. **Un fallo del transporte es 503, no 422.** La diferencia no es cosmética:
   422 afirmaría que la petición del usuario está mal cuando el problema es del
   servidor.

**Alternativas descartadas:**

- *Sala con ID aleatorio y token de invitación*: permite enlaces compartibles,
  que es justo lo que no se quiere en una tutoría privada.
- *Persistir cada trazo en Postgres*: convierte el *pooler* de Neon en cuello de
  botella y duplica el coste de escritura sin dar nada a cambio (el log ya está
  en RTDB hasta el cierre).
- *Guardar solo el log local del que cierra*: pierde los trazos del otro
  participante.

**Consecuencias:**

- `POST /api/whiteboard/rooms` acepta los alias `reservationId`/`roomId` y
  cualquier formato de GUID (`D`/`N`/`B`/`P`): el `roomId` que emite el API va en
  `"N"` y el convertidor de `Guid` de System.Text.Json **solo acepta `"D"`**
  (GOTCHA-078 rev.2).
- El diagnóstico comprueba **dos** cadenas: el transporte (RTDB) y la tabla
  `whiteboard_sessions`. Sin la migración, dibujar funciona y «Guardar pizarra»
  devuelve 500.
- Desinstalar el add-on es por cuenta: no se puede revocar desde el servidor.

## ADR-028

**Título:** Cancelación por el tutor — contrato propio, reembolso íntegro y una columna que dice quién canceló
**Estado:** Vigente · **Fecha:** 2026-12-10

**Contexto:** el tutor no tenía forma de cancelar. El único endpoint existente,
`PATCH /api/reservations/{id}/cancel`, está acotado con
`[Authorize(Roles = "Estudiante")]` y valida `reservation.StudentId`; además acredita
el monedero **solo** si faltan `cancellationNoticeHours` (default 12 h). Añadir el
tutor a ese endpoint exigía meter dos políticas de reembolso en el mismo método y
aflojar el rol y la propiedad a la vez.

**Decisión:**

1. **Contrato propio:** `PATCH /api/reservations/{id}/tutor-cancel` con `{ reason }`
   obligatorio (10–300). El `/cancel` del estudiante queda **intacto**. La propiedad
   se valida contra `Slot.Tutor.UserId` (Admin incluido si tiene perfil), no contra el
   rol — mismo criterio que `/complete` y `/meet`.
2. **Reembolso íntegro y sin ventana de anticipación** cuando la reserva estaba
   `Confirmed`: la causa del incumplimiento es del tutor y el estudiante no debe
   perder el pago. `PendingPayment` no acredita nada (nunca salió dinero).
3. **`WalletEntryReason.TutorCancellationRefund = 5`** en lugar de reutilizar
   `CancellationCredit`: la auditoría del monedero debe distinguir un reembolso por
   culpa del tutor de un crédito por cancelación propia.
4. **Una `Confirmed` vencida no se cancela, se completa** (422
   `SESSION_ALREADY_ENDED`). Cancelarla dejaría al tutor sin cobrar una sesión que ya
   dio, que es peor que el problema que resuelve.
5. **`reservations.cancellation_reason` nullable, sin enum de autor:** la presencia
   del texto significa «canceló el tutor». Un enum obligaría a un `UPDATE` de datos
   históricos y a mantener dos fuentes para el mismo hecho.
6. **En un bloque se cancela el grupo entero** (ADR-021), salvo las sesiones ya
   vencidas, que quedan para completar.

**Alternativas descartadas:**

- *Relajar `/cancel` a `Tutor | Estudiante` y distinguir por `StudentId`*: dos
  políticas de reembolso y dos mensajes de error en un método, y el día que un Admin
  sea además tutor la propiedad se vuelve ambigua.
- *Reutilizar `decision_reason` para el motivo del tutor*: es el motivo del **rechazo
  del Admin**; mezclarlos haría ilegible la auditoría de la cola de pagos.
- *Reembolsar solo con ≥12 h, como el estudiante*: castiga al estudiante por una
  cancelación que no provocó.

**Consecuencias:**

- El estudiante ve «Cancelada por el tutor: {motivo}» en su panel; no hay email
  todavía (deuda registrada en el `summary` del plan).
- La UI del tutor gana un modal con motivo obligatorio; el botón «Completar sesión»
  pasa a una fila de acciones con `pt-4` en lugar de quedar pegado a la card de la sala.
- `migrations has-pending-model-changes` sigue respondiendo «Changes…» por el drift de
  los tutores semilla (ADR-012), no por esta columna: verificarlo con
  `migrations script`.

## ADR-029

**Título:** Perfil propio del usuario y calificación del hero derivada de reseñas reales
**Estado:** Vigente · **Fecha:** 2026-12-14

**Contexto:** dos huecos distintos convergieron en la misma entrega. (1) El estudiante no
tenía dónde editar su nombre ni un teléfono de contacto: `users` no tenía columna de teléfono
(`tutors.phone` es el número de cobro SINPE del tutor, otro concepto) y `/api/auth/me` era de
solo lectura. (2) El badge de la portada («4.98 / 5.0 · 1,200+ evaluaciones») era texto libre
del CMS sin relación con la tabla `reviews`; podía afirmar una calificación inexistente.

**Decisión:**

1. **`users.phone` nullable** (varchar 20), opcional, normalizado con `TutorPhone` (8 dígitos
   CR). Es el teléfono de **contacto del usuario**; no sustituye a `tutors.phone`.
2. **`PATCH /api/auth/me`** con semántica PATCH explícita: `null` = no tocar, `""` = borrar el
   teléfono, sin campos ⇒ 422 `PROFILE_UPDATE_EMPTY`. Devuelve el perfil canónico
   (`MyProfileResponse`), igual que `GET /api/auth/me` (que ahora también expone `phone`).
3. **`AuthResponse.Phone` opcional al final** del record para no romper `new(...)` existentes.
4. **La calificación del hero no vive en el documento editable**: endpoint anónimo
   `GET /api/landing/rating` (`AVG(stars)` a 2 decimales + `COUNT(*)` global, cada reseña pesa
   igual; `ResponseCache(60)`). Se eliminan `ratingValue`/`ratingCaption` del DTO, del seed y
   del editor; se añade `ShowRating` (`WithBlanks` → `true`) como único control del Admin.
5. **0 reseñas ⇒ badge oculto.** Nunca se muestra una calificación sin datos reales.
6. **Solo web** en esta entrega; el perfil en la app Flutter queda como follow-up.
7. **CI**: `type-check` = `next typegen && tsc --noEmit`; no se versiona `next-env.d.ts`.

**Alternativas descartadas:**

- *Reutilizar `tutors.phone` para estudiantes*: la tabla es del perfil de tutor y el número
  tiene semántica de cobro; mezclarlos filtraría datos entre conceptos.
- *Un `PUT /api/profile` nuevo*: duplicaría el contrato de `/api/auth/me`; un `PATCH` sobre la
  misma ruta mantiene un solo recurso.
- *Guardar la media en la landing settings*: volvería a ser un número escrito a mano que se
  desactualiza con cada reseña. La media es un dato derivado y se consulta como tal.
- *Fallback a texto del CMS cuando no hay reseñas*: permitiría publicar de nuevo una cifra
  inventada; el usuario decidió ocultar el badge.

**Consecuencias:**

- El editor de `/admin/landing` pierde dos campos de texto y gana un toggle.
- Documentos antiguos con `ratingValue`/`ratingCaption` siguen deserializando (STJ ignora
  claves desconocidas) y `WithBlanks` resuelve `ShowRating` a `true`.
- La portada refleja el toggle tras la ventana ISR de 60 s.
- El nombre editado no se sincroniza con `tutors.name` si la cuenta tiene perfil de tutor.

## ADR-030

**Título:** Varias instituciones por tutor, número de comprobante opcional y piso de tarifa ₡7.000
**Estado:** Vigente · **Fecha:** 2026-12-16

**Contexto:** el tutor solo podía declarar un centro educativo (`tutors.university`, con índice
compuesto con rating). El checkout exigía un «número de comprobante» aunque la evidencia real del
pago es el archivo comprobante. Y el rango de precio del directorio y la tarifa mínima del tutor
partían de ₡0 y ₡1.000 respectivamente, dejando entrar tutores por debajo del piso de negocio.

**Decisión:**

1. **`Tutor.Institutions` como `text[]`** (1-5 elementos, 2-100 caracteres, sin duplicados sin
   distinguir mayúsculas), gestionada por `InstitutionList`. Migración `AddTutorInstitutions`
   con backfill `ARRAY[university]` y eliminación de `university` y su índice.
2. **Contrato dual compatible con Flutter**: los DTOs mantienen `Institution` (primera) y
   añaden `Institutions` (`{ get; init; }`); los requests aceptan la lista (prioritaria) o el
   campo heredado. El filtro del directorio busca en `Institutions.Contains(...)`.
3. **Número de comprobante opcional**: `ConfirmationNumber` nullable en request y DTO; el
   validador solo exige 3-100 caracteres si viene y el servicio omite la idempotencia por número
   cuando es `null` (la evidencia es el archivo).
4. **Piso de precio ₡7.000** en una constante (`CatalogsJson.PriceMinFloorCrc`): default del
   catálogo, normalización de filas guardadas con valor inferior en `CatalogsService`, piso del
   filtro web (`parseFilters`/input) y tarifa mínima del tutor en los validadores de alta,
   perfil y Admin. El parámetro `institution` del filtro y la opción «Todas» no cambian; solo
   el título visible («¿De dónde prefieres que el tutor sea egresado?»).

**Alternativas descartadas:**

- *Mantener `university` y añadir una tabla puente `tutor_institutions`*: más normalización de
  la que el dominio necesita (son etiquetas del catálogo, igual que `subjects`), y añade joins
  en el catálogo.
- *Romper `institution` en el contrato*: la app Flutter lo usa y no se actualiza en esta
  entrega; el contrato dual permite desplegar el API sin romper clientes.
- *Migrar las tarifas existentes por debajo de ₡7.000*: decisión del usuario no tocar datos;
  el piso se aplica al guardar y el filtro por defecto los oculta.

**Consecuencias:**

- La app Flutter sigue funcionando; al guardar desde ella una lista multi-institución se
  reduce a un solo centro (deuda aceptada hasta actualizarla).
- Tutores existentes con tarifa < ₡7.000 deberán subirla al editar su perfil.
- La migración elimina `ix_tutors_university_rating`; el filtro sobre `text[]` no lo necesita
  para el tamaño actual del catálogo.
