---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla
> compacta.

## Sprint actual — PDF del manual: índice numerado y sin huecos (0.33.2)

**Periodo:** 2026-12-08 · sin plan (mejora acotada a `docs/manual/`)

### Qué motivó el cambio
El PDF salía con huecos de media página (capturas más altas que la caja A4
empujadas a la página siguiente), sin números en el índice, con el cuadrado claro
del lienzo de marca detrás del logo y con un texto demasiado esquemático.

### Hecho
- **`scripts/lib/slices.mjs`**: `sliceIfTall` parte las capturas con
  `alto/ancho > 1.2` en tramos con 24 px de solape. Se parten 5 capturas
  (`01-portada` en 3, las demás en 2); 11 figuras en total, todas ≤ 172 mm.
- **`scripts/lib/brand.mjs`**: deriva `assets/tuthoras-mark.png` (RGBA) desde
  `design/brand/tuthoras-icon.png` con flood fill + alpha fraccional +
  des-premultiplicado (misma técnica que `web/scripts/generate-icons.mjs`).
- **Índice numerado en dos pasadas**: `pdfjs-dist` mide la página de cada
  encabezado y se reimprime. La localización usa un marcador `[[n]]` en blanco
  5 pt inyectado en el `h2`/`h3`; buscar por texto dejaba 6 títulos sin número.
- **CSS de impresión**: `hr { display: none }`, marca del capítulo como
  `h2::before`, `figure img { max-height: 200mm }`, `tr`/`thead` sin cortes.
  Pasó de 49 a **46 páginas** y de 1 página en blanco a 0.
- **Contenido**: «Recorridos completos» (reservar y pagar; publicar perfil y
  cobrar), «Preguntas de facturación», «Mapa de pantallas» (ruta ↔ rol ↔ captura),
  tablas de desenlace de la ventana de pago y ejemplo numérico de comisión.

### Verificado
`51/51` títulos con página (ninguno en el índice) · 0 páginas en blanco ·
46 páginas, 3.4 MB · `web/` sin tocar (lint 0 errores + `tsc` limpio).

## Sprint anterior — Manual de usuario con capturas reales (0.33.1)

**Periodo:** 2026-12-08 · plan `docs/plans/2026-12-08-manual-usuario/`

### Qué motivó el cambio
No existía manual para usuarios ni para el equipo: toda la información vivía
dispersa entre `web/app/ayuda/page.tsx`, el glosario y los planes. Se necesitaba
un documento entregable (PDF) con capturas del **sitio publicado**, no del dev
server, excluyendo la app Flutter.

### Hecho
- **`docs/manual/`** es un paquete npm aislado (`playwright`, `marked`, `sharp`).
  **`web/package.json` no se tocó**: el gate del frontend no aplica.
- **`scripts/lib/steps.mjs`** es la fuente única: 29 pasos en 4 grupos
  (`public` 14, `student` 4, `tutor` 5, `admin` 6) con `kind` full/viewport,
  `redact`, `optional` y `maxHeight`.
- **`scripts/capture.mjs`**: `launchPersistentContext` en `.auth/<grupo>`,
  `ignoreDefaultArgs: ["--enable-automation"]` (Google rechaza navegadores
  automatizados), espera de login por sondeo de `localStorage["auralearn.auth"]`
  y opción `--cdp` para reutilizar el Chrome del usuario.
- **`scripts/lib/redact.mjs`**: difumina correos/cédulas/teléfonos y avatares
  antes del `screenshot`. En producción solo `/admin/usuarios` tenía datos.
- **`scripts/build-pdf.mjs`**: `marked` → figuras con pie → imágenes base64 a
  1400 px → `page.pdf()` A4 con portada, índice y paginado.
- **Entregado**: `manual.md` (13 capítulos), 28 PNG, `manual.pdf` de 49 páginas.

### Verificado
`node --check` de los 3 scripts · auditoría del HTML `{figures:28, captions:28,
missing:0, toc:41}` · portada y figuras revisadas a ojo · PDF 3.3 MB / 49 págs.
Único hueco: `/checkout/<id>` (la cuenta de estudiante no tenía reservas).

## Sprint anterior — Marca única en auth y solo Google (0.33.0)

**Periodo:** 2026-12-08 · sin plan (cambio acotado a `web/`)

### Qué motivó el cambio
`/login` y `/registro` pintaban un monograma «T» hardcodeado mientras el header
mostraba `brandLetter`/`brandName` de `landing_settings`. Cambiar la marca en
`/admin/landing` dejaba las pantallas de acceso desfasadas. Además, el acceso con
correo y contraseña ya no tenía sentido con Google como proveedor único.

### Hecho
- **`components/landing/brand-logo.tsx`** (nuevo): `BrandLogo` presentacional
  (sin `"use client"` ni hooks, usable desde server components) con `size`
  `sm` (32 px, nombre al lado) y `lg` (56 px, apilado).
- **Cuatro copias del markup de marca → uno**: `site-header.tsx` (se borra el
  `Logo` privado), `footer.tsx`, `login/page.tsx` y `registro/page.tsx`.
- **`/login`**: versión solo-Google. Se elimina el bloque «Usar correo y
  contraseña», el formulario, `email`/`password`/`errors`/`serverError`/
  `submitting`/`showPasswordForm`, `validate`, `handleSubmit`, `useRouter` y la
  llamada a `useAuth().login`. El título pasa a «Inicia sesión» (el nombre ya lo
  muestra el logo, apilado encima) para no repetirlo dos veces.
- **`opengraph-image.tsx`**: `async` + `getLandingContent()` para monograma y
  nombre; el dominio sale de `getSiteUrl()`. Si el API no responde usa defaults.

### Verificado
`npm run lint` 0 errores (8 warnings preexistentes) · `npx tsc --noEmit` limpio ·
`npm run build` 35 rutas · revisado en runtime con `next start`: `/login` y
`/registro?redirect=/tutores` muestran «T · TutHoras» y **ningún** formulario de
contraseña; header y footer siguen mostrando la misma marca; la tarjeta OG se
genera con la marca de la configuración.

### Pendiente
- Los iconos de la app Flutter siguen con el icono por defecto.
- `web/` sigue sin runner de tests (gate = lint + tsc + build).

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.32.0 | Favicon e iconos de app con la marca real | `design/brand/` + `npm run icons` |
| 0.31.1 | 500 al reservar: execution strategy de EF (`ReliableTransaction`) | `2026-12-06-ef-execution-strategy/` |
| 0.31.0 | Filtro de disponibilidad real, paginación y páginas legales | `2026-12-06-directory-completion/` |
| 0.30.0 | Cierre de configuración fail-fast | ADR-024 · `2026-12-06-config-closeout/` |
| 0.29.0 | App Flutter + catálogos servidos por API | ADR-023 · `2026-12-06-app-flutter/` |

> Entradas anteriores (≤ v0.28.0) en `.ai/archive/active-memory-historico.md`.
