# Plan — Manual de usuario TutHoras

## Tareas atómicas

| # | Tarea | Archivos |
|---|-------|----------|
| 1 | Paquete aislado del manual (`playwright`, `marked`, `sharp`) | `docs/manual/package.json`, `.gitignore`, `README.md` |
| 2 | Inventario único de pasos y grupos de sesión | `docs/manual/scripts/lib/steps.mjs` |
| 3 | Redacción de PII en el DOM antes de capturar | `docs/manual/scripts/lib/redact.mjs` |
| 4 | Motor de captura con perfil persistente y pausas de login | `docs/manual/scripts/capture.mjs` |
| 5 | Capturar grupo `public` (sin sesión) | `docs/manual/imagenes/*.png` |
| 6 | Capturar `student`, `tutor`, `admin` con login manual | `docs/manual/imagenes/*.png` |
| 7 | Redactar el manual en Markdown con las capturas | `docs/manual/manual.md` |
| 8 | Generar el PDF autocontenido | `docs/manual/scripts/build-pdf.mjs`, `manual.pdf` |
| 9 | Cierre: summary + `.ai/` + version-changes | `docs/plans/.../summary.md`, `.ai/*` |

## Orden de captura (fuente única: `scripts/lib/steps.mjs`)

- **public** — portada (completa + 5 anclas), directorio y filtros, perfil del tutor y
  motor de reserva, postulación, `/login`, `/registro`, `/ayuda`, `/terminos`,
  `/privacidad`, 404.
- **student** — `/panel`, `/estudiante/reservas`, `/estudiante/monedero`, `/checkout/<id>`.
- **tutor** — `/tutor/perfil`, `/tutor/disponibilidad`, `/tutor/sesiones`,
  `/tutor/monedero`, `/tutor/documentos`.
- **admin** — `/admin/pagos`, `/admin/tutores`, `/admin/usuarios`,
  `/admin/liquidaciones`, `/admin/configuracion`, `/admin/landing`.

## Criterios de aceptación

1. `node scripts/capture.mjs --group public` termina sin abortar y produce un PNG por
   paso con tamaño > 40 KB.
2. Los grupos privados se capturan con la sesión del rol correcto (sin pantallas de
   "Acceso restringido" ni redirecciones a `/login`).
3. Cada captura tiene su sección en `manual.md` con texto explicativo en castellano.
4. `node scripts/build-pdf.mjs` genera un `manual.pdf` con portada, índice y todas las
   imágenes visibles; paginado en el pie.
5. Ningún dato personal legible en `/admin/usuarios`, `/admin/pagos` ni
   `/admin/liquidaciones`.
6. `web/` no se modifica (su testing gate no aplica); `git status` limpio de `.auth/`
   y `node_modules/`.

## Comandos

```bash
cd docs/manual
npm install
npx playwright install chromium
node scripts/capture.mjs --group public
node scripts/capture.mjs --group student   # pausa: iniciar sesión como estudiante
node scripts/capture.mjs --group tutor     # pausa: iniciar sesión como tutor
node scripts/capture.mjs --group admin     # pausa: iniciar sesión como admin
node scripts/build-pdf.mjs
```
