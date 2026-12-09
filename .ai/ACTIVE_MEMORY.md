---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla
> compacta.

## Sprint actual — Maquetación del índice y cabeceras del PDF (0.33.3)

**Periodo:** 2026-12-08 · sin plan (tres ajustes de CSS de impresión)

### Qué motivó el cambio
El índice salía plano (misma altura para capítulos y subsecciones), el separador
entre título y página era una línea continua en vez de `......`, y la marca del
capítulo ocupaba un renglón propio con el título debajo.

### Hecho
- **Subsecciones indentadas**: `.toc-list .toc-h3 { margin-left: 14mm }`. El
  selector necesita el contenedor: `.toc-list li { margin: 0 … }` anulaba el
  margen del hijo por especificidad. Ahora `h2` a 0 px y `h3` a 53 px.
- **Puntos guía reales**: nuevo `span.toc-leader` con `flex: 1 1 auto;
  overflow: hidden` y `::before` con una cadena larga de puntos, recortada al
  ancho disponible. Sustituye al `li::after` con `border-bottom: dotted`, que
  dibujaba una línea de 1 px y no puntos.
- **Marca y título en línea**: `h2 { display: flex; align-items: baseline;
  gap: 3.5mm }` y la marca como flex item en `::before`. Con `display: block`
  forzaba salto de línea.
- Sin cambios en `manual.md` ni en las capturas: solo maquetación.

### Verificado
51/51 títulos con página · 46 páginas · 0 en blanco · 3.4 MB · capítulos a 0 px
y subsecciones a 53 px medidos con `getBoundingClientRect` · revisión visual del
índice y de una cabecera · `web/` lint 0 errores + `tsc` limpio.

## Sprint anterior — PDF del manual: índice numerado y sin huecos (0.33.2)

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

## Entradas anteriores

| Versión | Tema | ADR / plan |
|---|---|---|
| 0.33.2 | PDF con índice numerado, icono sin fondo y paginación sin huecos | `docs/manual/` |
| 0.33.1 | Manual de usuario: 28 capturas del sitio publicado + PDF | `2026-12-08-manual-usuario/` |
| 0.33.0 | Marca única en auth y solo Google (`BrandLogo`) | ADR-018 · `web/` |
| 0.32.0 | Favicon e iconos de app con la marca real | `design/brand/` + `npm run icons` |
| 0.31.1 | 500 al reservar: execution strategy de EF (`ReliableTransaction`) | `2026-12-06-ef-execution-strategy/` |
| 0.31.0 | Filtro de disponibilidad real, paginación y páginas legales | `2026-12-06-directory-completion/` |
| 0.30.0 | Cierre de configuración fail-fast | ADR-024 · `2026-12-06-config-closeout/` |
| 0.29.0 | App Flutter + catálogos servidos por API | ADR-023 · `2026-12-06-app-flutter/` |

> Entradas anteriores (≤ v0.28.0) en `.ai/archive/active-memory-historico.md`.
