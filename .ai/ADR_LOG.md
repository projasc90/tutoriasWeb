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

**Consecuencias:** Container Runtime está en **Beta**. Scale-to-zero (5 min en producción): cold start .NET de ~1-3 s tras inactividad. Flujo con dos proyectos Vercel sobre el mismo repo. Hobby no permite conectar repos de organizaciones Git (el repo es personal: no aplica). Sin Secure Compute ni Static IPs con imágenes propias. Los documentos siguen fuera de la BD y del repo; `LocalFileStorage` queda solo para desarrollo. Railway/Azure Container Apps/VPS siguen siendo alternativas documentadas en `infra.instructions.md`.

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
