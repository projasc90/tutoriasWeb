---
id: active-memory
priority: 2
loadWhen: solicitudes-ambiguas-o-continuidad
maxLines: 120
---

# Active Memory — TutHoras

> Máximo 5 entradas. La más reciente arriba con detalle; las anteriores en tabla
> compacta.

## Sprint actual — Marca única en auth y solo Google (0.33.0)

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
