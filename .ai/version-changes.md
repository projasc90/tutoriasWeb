---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 90
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.31.0) vive en `.ai/archive/version-changes-historico.md`.

## v0.33.1 — 2026-12-08

- **docs(manual):** manual de usuario de la web publicada: `docs/manual/manual.md`
  (13 capítulos), **28 capturas** reales y **PDF de 49 páginas**. Sin cambios en
  `web/`, `api/` ni `app/`.
  - Motor propio en paquete npm aislado (`playwright` + `marked` + `sharp`):
    perfil persistente `.auth/<grupo>`, redacción de PII y `page.pdf()`.
    **`web/package.json` sin tocar**, así que el gate del frontend no aplica.
  - Copy verificado contra `web/app/ayuda/page.tsx`, `landing-defaults.json`,
    `.ai/GLOSSARY.md` y `BookingRulesDefaults` (12 h, 60 min, 60 min, 14 días,
    10 %). Única ruta sin captura: `/checkout/<id>` (sin reservas en la cuenta).
- Patrones nuevos: **GOTCHA-058** (Google rechaza navegadores de Playwright),
  **GOTCHA-059** (roles del JWT `Estudiante`/`Tutor`/`Admin`), **GOTCHA-060**
  (la portada publicada no tiene todos los `id` de `web/`; `/panel` redirige).
- Validado: `node --check` de los 3 scripts · HTML `28 figuras / 28 pies / 0
  faltantes / 41 entradas de índice` · PDF 3.3 MB con portada e índice.

## v0.33.0 — 2026-12-08

- **feat(web):** la marca de `/login` y `/registro` sale de `landing_settings`
  (`chrome.nav`), igual que el header, en lugar del monograma «T» hardcodeado.
  - **Nuevo `components/landing/brand-logo.tsx`** (`BrandLogo`, sin hooks, sirve
    en server y client) con `size` `sm` (32 px) y `lg` (56 px, apilado).
    Reemplaza **cuatro** copias del markup: header (se borra su `Logo` privado),
    footer, login y registro. Sin cambios visuales en header/footer.
  - **`/login` sin formulario de correo/contraseña:** Google es el único acceso
    de la UI; `loginUser`/`useAuth.login`/`LoginPayload` **se conservan** como
    contrato del API. `opengraph-image.tsx` pasa a `async` + `getLandingContent()`.
- Testing gate: lint 0 errores (8 warnings previos) · `tsc --noEmit` limpio ·
  `build` 35 rutas · `/login` y `/registro?redirect=/tutores` con «T · TutHoras».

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

> v0.31.0 y anteriores en `.ai/archive/version-changes-historico.md`.
