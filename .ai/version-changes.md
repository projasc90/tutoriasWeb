---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 90
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.22.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.33.0 — 2026-12-08

- **feat(web):** la marca de `/login` y `/registro` sale de `landing_settings`
  (`chrome.nav`), igual que el header, en lugar del monograma «T» hardcodeado.
  - **Nuevo `components/landing/brand-logo.tsx`:** presentacional (sin hooks, sirve
    en server y client) con `size` `sm` (32 px, nombre al lado) y `lg` (56 px,
    apilado). Reemplaza **cuatro** copias del markup de marca: header (se borra su
    `Logo` privado), footer, login y registro. Sin cambios visuales en header/footer.
  - **`/login` sin formulario de correo/contraseña:** Google es el único acceso de
    la UI; se quitan `useRouter`, `useAuth().login`, la validación y `handleSubmit`.
    `loginUser`/`useAuth.login`/`LoginPayload` **se conservan** (contrato del API).
  - `opengraph-image.tsx` pasa a `async` + `getLandingContent()` para monograma y
    nombre, y el dominio sale de `getSiteUrl()`.
- Testing gate: lint 0 errores (8 warnings previos) · `tsc --noEmit` limpio ·
  `build` 35 rutas · verificado en runtime: `/login` y `/registro?redirect=/tutores`
  sin formulario, con «T · TutHoras».

## v0.32.0 — 2026-12-08

- **feat(web):** favicon e iconos de app con la marca real de TutHoras (antes el
  `favicon.ico` era el de `create-next-app` y `icon.tsx`/`apple-icon.tsx`
  generaban un monograma TH gris por código).
  - **Fuente versionada:** `design/brand/tuthoras-icon.png` (1480×1480). Nuevo
    script `web/scripts/generate-icons.mjs` (`npm run icons`) que recorta el tile
    azul, reconstruye alpha con flood fill desde el borde + cobertura fraccional
    y des-premultiplica el color (sin halo claro en el contorno del squircle).
  - **Salidas:** `app/favicon.ico` (ICO multi-tamaño 16/32/48 con payload PNG),
    `app/icon.png` (512), `app/apple-icon.png` (180 a sangre) y
    `public/icons/{icon-192,icon-512,maskable-512}.png`.
  - **`manifest.ts`:** iconos con URLs estables, variante `maskable` (tile al 80 %
    sobre azul plano) y `theme_color` `#3c59d5` (azul del tile en vez del gris
    `#111318`) para que el splash de Android combine con el icono.
  - **`layout.tsx`:** se elimina el bloque `metadata.icons` para no duplicar los
    `rel="icon"`/`rel="apple-touch-icon"` que Next ya emite desde los archivos de
    convención.
  - Se borran `app/icon.tsx` y `app/apple-icon.tsx`; `sharp` pasa a
    devDependency explícita (antes solo transitiva vía `next`).
- Testing gate: `npm run lint` 0 errores (8 warnings preexistentes) ·
  `npx tsc --noEmit` limpio · `npm run build` 35 rutas con `/icon.png` y
  `/apple-icon.png` estáticos.

## v0.31.1 — 2026-12-06

- **fix(api):** `POST /api/reservations/block` devolvía 500 `INTERNAL_ERROR`
  (`docs/plans/2026-12-06-ef-execution-strategy/`, **ERR-BE-015** / **GOTCHA-055**).
  - **Causa:** `EnableRetryOnFailure(3)` (commit `2955085`) instala
    `NpgsqlRetryingExecutionStrategy`, que **rechaza** cualquier operación EF dentro
    de un `BeginTransactionAsync()` manual: `does not support user-initiated
    transactions`. Afectaba a los **seis** sitios con transacción explícita.
  - **fix(transacciones):** nuevo `Infrastructure/Persistence/ReliableTransaction`
    (`RunAsync`, `RunOnceAsync` con `verifySucceeded`, `RunAllowingRejectionAsync`
    para constraints). Aplicado a reservas (alta de bloque, comprobante, decisión,
    completar sesión), monedero, disponibilidad y giros.
  - **fix(checkout):** el débito del bloque ocurría **antes** de persistir las
    reservas y violaba la FK `Restrict`. Ahora se cobra dentro de la transacción,
    con el `reservation_id` real (`TryAddBlockAsync(..., afterInsert)` +
    `TryDebitInCurrentTransactionAsync`); desaparece la compensación muerta.
  - **fix(contrato):** `ReservationDto.Subject` no se mapeaba (llegaba `null`).
  - **test:** primeros tests de integración del repo (`EfTransactionStrategyTests`,
    8 casos) contra PostgreSQL; servicio `postgres` en `api-ci.yml` y
    `AURALEARN_TEST_POSTGRES` en local. Sin servidor se **omiten** con motivo.
- Testing gate: `dotnet build` 0 warnings · `dotnet test` **448/448** con Postgres
  (440 + 8) · verificación manual del flujo real (201/204/200).


## v0.31.0 — 2026-12-06

- **fix(api):** el filtro **Disponibilidad** del directorio no filtraba nada (el
  parámetro no existía en `TutorSearchCriteria`/`TutorSearchParams`). Nuevo
  `AvailabilityWindow` traduce «Hoy»/«Esta semana»/«Fines de semana» a una ventana
  UTC en hora de Costa Rica; `TutorRepository.SearchAsync` filtra con `EXISTS` sobre
  slots libres. El controller ahora invoca `TutorSearchCriteriaValidator` (estaba en
  DI sin usarse): `pageSize>50` y `availability` inválidos → 400.
- **fix(web):** sitemap paginado de 50 en 50 (pedía `pageSize=500` y el API lo
  rechazaba), paginación real del directorio con reset al cambiar filtros, y
  `/tutores/[id]` deja de pedir el tutor dos veces.
- **refactor(web):** se elimina el filtro **Nivel académico** (el dato no existe).
- **feat(web):** `/terminos`, `/privacidad` y `/ayuda` con metadata y `revalidate`,
  enlazadas desde footer, sitemap y CMS.
- **fix(web):** copy honesto: ya no promete pizarra, bitácora PDF, grabación,
  reembolso 100 % ni WhatsApp 24/7.
- **test:** `AvailabilityWindowTests` (12 casos) → **440/440**.

> v0.30.0 y anteriores en `.ai/archive/version-changes-historico.md`.
