---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.22.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.31.0 — 2026-12-06

- **fix(api):** el filtro **Disponibilidad** del directorio no filtraba nada:
  el parámetro no existía en `TutorSearchCriteria` ni en `TutorSearchParams`, así
  que la UI cambiaba el estado y el backend devolvía todo. Nuevo
  `AvailabilityWindow` (Application) traduce «Hoy», «Esta semana» y «Fines de
  semana» a una ventana UTC calculada en **hora de Costa Rica**;
  `TutorRepository.SearchAsync` filtra con `EXISTS` sobre slots libres y expone
  `?availability=` en `GET /api/tutors`.
- **fix(api):** `TutorSearchCriteriaValidator` estaba en DI pero nadie lo
  invocaba (no hay auto-validación de FluentValidation). El controller ahora
  valida: `pageSize>50` y valores de `availability` desconocidos devuelven 400.
- **fix(web):** el **sitemap** pedía `pageSize=500`, el API lo rechazaba y el
  sitemap se quedaba sin perfiles de tutor. Ahora pagina de 50 en 50.
- **fix(web):** el directorio no paginaba (`page: 1` fijo). Nuevo componente
  `Pagination` y reset a la página 1 al cambiar cualquier filtro.
- **fix(web):** `/tutores/[id]` pedía el tutor **dos veces** (la página y el
  componente cliente). Ahora la página lo resuelve y lo pasa como prop.
- **refactor(web):** se elimina el filtro **Nivel académico** de la UI: `Tutor`
  no tiene el dato y el filtro solo cambiaba un radio (`FilterState.level`).
- **feat(web):** páginas `/terminos`, `/privacidad` y `/ayuda` con metadata y
  `revalidate`; enlazadas desde el footer del directorio, el sitemap y el grupo
  «Legal y soporte» del editor del CMS. Seed del CMS actualizado
  (`landing-defaults.json` → `LandingContentDefaults.generated.cs`).
- **fix(web):** copy honesto. Se dejan de prometer «pizarra interactiva»,
  «bitácora PDF», «grabación en la nube», «garantía 100% con reembolso» y
  «soporte por WhatsApp 24/7» — ninguna existe. Se sustituyen por lo real:
  Google Meet, docentes verificados, cancelación con crédito al monedero.
- **test:** `AvailabilityWindowTests` (12 casos: límites en hora local, cambio de
  día cerca de medianoche, ventana rodante, próximo sábado) → **440/440**.

## v0.30.0 — 2026-12-06 · app 0.1.1

- **fix(api):** configuración crítica **fail-fast** fuera de Development
  (ADR-024, `docs/plans/2026-12-06-config-closeout/`). Sin credenciales de Vercel
  Blob, la API arrancaba y escribía comprobantes/documentos en el filesystem
  efímero del contenedor; ahora aborta con mensaje accionable. Igual con
  `Sinpe__ReceptorPhone` (antes publicaba el placeholder `88888888` a los
  estudiantes) y con `Cors__Origins` vacía (antes solo avisaba).
- **feat(api):** `ApiExceptionHandler` global que devuelve `{ error, traceId }`.
  Se conserva el contrato `{ error }` que ya consumen `web/lib/api.ts` y la app
  Flutter en lugar de adoptar `ProblemDetails`.
- **feat(api):** rate limiting por IP (ventana fija, 10 req/min) en
  `register`, `login` y `google`, con 429 `{ error: "RATE_LIMITED" }`.
  Prerrequisito: `UseForwardedHeaders` para leer la IP real del edge de Vercel.
- **feat(api):** `RequestContextMiddleware` (`X-Request-Id` + scope estructurado)
  y logging JSON en producción; `/health` y `/health/live` con writer JSON.
- **fix(api):** `[RequestSizeLimit]` + `IFormFile?` en los endpoints multipart de
  comprobante de reserva y de giro (los otros tres ya lo tenían). `Kestrel:Limits`
  a 6 MB.
- **fix(api):** EF Core con `EnableRetryOnFailure(3)` y `CommandTimeout(30)`
  (Neon se auto-suspende y la primera consulta tras el cold start puede fallar).
- **fix(web):** `lib/env.ts` + `scripts/check-env.mjs` en `prebuild`. Elimina los
  5 `process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5037"`; el build falla
  si la variable falta o apunta a localhost.
- **feat(web):** `next.config.ts` con 5 cabeceras de seguridad, CSP en
  `Report-Only`, `poweredByHeader: false` e `images.remotePatterns`.
- **feat(web):** SEO completo — `metadataBase` desde `NEXT_PUBLIC_SITE_URL`
  (adiós `auralearn.cr`), OG con imagen, canonical, twitter, `viewport`;
  `robots.ts`, `sitemap.ts`, `manifest.ts`, `icon.tsx`, `apple-icon.tsx`,
  `opengraph-image.tsx`, `error.tsx`, `global-error.tsx`, `not-found.tsx`,
  `loading.tsx`.
- **refactor(web):** `/tutores` y `/tutores/[id]` pasan a server components con
  metadata propia (vistas cliente movidas a `components/tutores/` y
  `components/tutor/`); un tutor inexistente ahora responde 404.
- **fix(web):** el route handler de Blob distingue sesión inválida (400) de API
  mal configurada (502) en lugar de devolver «No autenticado» en ambos casos.
- **feat(ci):** `dependabot.yml` (nuget/npm/pub/gradle/actions), `security.yml`
  (CodeQL C# + TS y gitleaks con historial), `smoke.yml` + `scripts/smoke.sh`.
  `web-ci` ejecuta `env:check`; `app-ci` falla si `APP_API_BASE_URL` está vacía.
- **docs:** `docs/ops/SECRETS.md`, `docs/ops/deploy-runbook.md`; `README.md`,
  `.ai/STACK.md` y `docker-compose.yml` corregidos (Railway → Vercel Container).
- **fix(app):** `AppConfig` lanza en `kReleaseMode` si falta `API_BASE_URL` en
  lugar de apuntar en silencio a `10.0.2.2:5037`.
- **test:** `SinpeSettingsTests` (7 casos) → **428/428** en el backend.

## v0.29.0 — 2026-12-06 · app 0.1.0

- **feat(app):** nueva app Flutter nativa (Android + iOS) para estudiantes y tutores
  (ADR-023, `docs/plans/2026-12-06-app-flutter/`). Feature-first con Riverpod +
  go_router + dio; guarda declarativa por rol (`Estudiante` → búsqueda, `Tutor` →
  sesiones, `Admin` → aviso de usar el web).
- **feat(app):** login **solo Google** (`google_sign_in` → `firebase_auth` →
  `POST /api/auth/google`). La API no emite refresh token: ante un 401 se repite el
  login silencioso con semáforo de un solo vuelo. Si faltan
  `google-services.json`/`GoogleService-Info.plist` la app arranca igual y el login
  explica qué falta.
- **feat(app):** búsqueda con filtros, detalle con reseñas, motor de reserva (bloques
  1–4 h contiguas, materia obligatoria, monedero), checkout SINPE con comprobante
  multipart y polling 3 s, reservas agrupadas, reseñas, monedero del estudiante,
  sesiones/disponibilidad/ganancias/perfil del tutor.
- **feat(api):** `GET /api/catalogs` anónimo sobre la fila única `platform_catalogs`
  (documento JSON, patrón `landing_settings`). Sirve instituciones y grupos, niveles,
  disponibilidades, filtros de valoración, zonas horarias, materias sugeridas, rango
  y paso de precio, `maxBlockSessions` y `crcPerUsd`. Fallback a `CatalogsJson.Defaults`
  si no hay fila o el JSON está corrupto.
- **db:** migración `AddPlatformCatalogs` (tabla `platform_catalogs`, sin HasData)
  con bloque `// ROLLBACK MANUAL`. Se eliminaron 24 `UpdateData` espurios sobre el seed
  de `tutors` que EF arrastraba por drift del snapshot.
- **feat(web):** `lib/catalogs.ts` (`normalizeCatalogs` + `CATALOGS_FALLBACK`) y
  `hooks/use-catalogs.ts`; el sidebar del directorio toma las listas y el rango de
  precio del endpoint, con fallback local si la API no responde.
- **test:** 7 tests nuevos de catálogos en `AuraLearn.Tests` (**420/420**); 49 tests
  de Flutter (contrato con respuestas reales, agrupación de sesiones, slots por día,
  reglas de cancelación, mapeo de errores con Dio falso, parseo de `DateOnly`/`TimeOnly`).
- **docs/chore:** ADR-023, `.github/instructions/app.instructions.md`, skill
  `flutter-mobile`, gate de Flutter en `PROTOCOLS.md` §1, `.github/workflows/app-ci.yml`,
  nomenclatura Dart en `CONVENTIONS.md` y desambiguación `app/` vs `web/app/`.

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

