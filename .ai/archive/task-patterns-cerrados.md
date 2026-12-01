# Archivo — Task Patterns: correcciones puntuales ya cerradas

> Movido desde `.ai/TASK_PATTERNS.md` el 2026-12-01 para respetar el límite de
> 125 líneas. Son fixes puntuales de una sola vez: se conservan como referencia
> histórica, no como carga automática.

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
