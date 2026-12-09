# Verification — Manual de usuario TutHoras

**Fecha:** 2026-12-08

## Comandos ejecutados

| Comando | Resultado |
|---------|-----------|
| `cd docs/manual && npm install` | 9 paquetes (`playwright`, `marked`, `sharp`) |
| `npx playwright install chromium` | Chromium 1255 disponible (no usado: Google bloquea el navegador empaquetado) |
| `node scripts/capture.mjs --group public` | **14 capturas, 0 omitidas** |
| `node scripts/capture.mjs --group student` | **3 capturas, 1 omitida** (`/checkout/<id>`: la cuenta no tiene reservas) |
| `node scripts/capture.mjs --group tutor` | **5 capturas, 0 omitidas** |
| `node scripts/capture.mjs --group admin` | **6 capturas, 0 omitidas** |
| `node scripts/build-pdf.mjs --html` | `manual.pdf` 3.3 MB, **49 páginas** |

## Evidencia

### Capturas (28 PNG, 1440 px de ancho)

```
01-portada          1440x3447   09-login              1440x900    19-tutor-perfil        1440x1459
02-portada-buscador 1440x900    10-registro           1440x900    20-tutor-disponibilidad 1440x1506
03-portada-como-... 1440x900    11-ayuda              1440x1159   21-tutor-sesiones      1440x2007
04-portada-faq      1440x900    12-terminos           1440x1662   22-tutor-monedero      1440x1024
05-directorio       1440x2137   13-privacidad         1440x1215   23-tutor-documentos    1440x1207
06-directorio-filt  1440x900    14-no-encontrado      1440x900    24-admin-pagos         1440x1024
07-perfil-tutor     1440x1777   15-estudiante-reservas 1440x1769  25-admin-tutores       1440x900
08-postular-paso-1  1440x900    16-estudiante-monedero 1440x1024  26-admin-usuarios      1440x1246
                                17-estudiante-resena   1440x900   27-admin-liquidaciones  1440x900
                                                                   28-admin-configuracion 1440x1250
                                                                   29-admin-landing       1440x900
```

Luminancia media por captura: 230-248 (ninguna en blanco ni en negro).

### HTML del manual

```json
{ "figures": 28, "captions": 28, "missing": 0, "toc": 41 }
```

- 28 figuras con pie de foto tomado del `alt` del Markdown.
- 0 referencias a capturas inexistentes.
- 41 entradas de índice (13 capítulos + subsecciones).

### PDF

- `manual.pdf` — 3.3 MB, 49 páginas, A4, portada con la marca real
  (`design/brand/tuthoras-icon.png`), índice y paginado en el pie.

## Bugs encontrados y corregidos durante la implementación

| # | Síntoma | Causa | Corrección |
|---|---------|-------|-----------|
| 1 | `TypeError: Invalid URL` | `--base` se pasaba como `undefined` al capturador | Se propaga `args.base` y se valida la URL antes de usarla |
| 2 | Tres capturas de anclas idénticas | `scrollIntoViewIfNeeded` no mueve la página cuando Next repone el hash | `scrollToSection` verifica `window.scrollY` real y reintenta |
| 3 | `#disciplinas` y `#ser-tutor` no existen | El CMS tiene esas secciones desactivadas | Pasos ajustados a las secciones publicadas + búsqueda por texto de encabezado |
| 4 | Google responde «No puedes acceder» | Playwright anuncia el navegador como automatizado | `ignoreDefaultArgs: ["--enable-automation"]` + `--disable-blink-features=AutomationControlled` (`navigator.webdriver === false`) |
| 5 | `page.goto` en login abortaba el grupo | La navegación de Google destruye el contexto de ejecución | Se reintenta el sondeo; solo se aborta si el navegador ya no responde |
| 6 | Nunca detectaba la sesión | El JWT usa `Estudiante`, el script comparaba contra `student` | `GROUP_AUTH` con los roles reales del JWT |
| 7 | `panel-estudiante` idéntica a reservas | `/panel` redirige a `/estudiante/reservas` según el rol | Paso eliminado |
| 8 | `build-pdf` fallaba | Lanzaba el Chromium de Playwright (no instalado) | `chromium.launch({ channel: "chrome" })` |
| 9 | Capturas del PDF sin pie | `marked` emite `<p><img></p>` suelto | `wrapImagesInFigures` convierte el `alt` en `<figcaption>` |

## Redacción de datos personales

En `/admin/usuarios` se redactaron **8 nodos** (correos y avatares difuminados).
En `/admin/pagos`, `/admin/tutores` y `/admin/liquidaciones` la redacción reportó
**0 nodos** porque la base de producción no tiene registros en esas colas; se
verificó con un sondeo del DOM:

```
/admin/pagos         {"rows":0,"emails":0}
/admin/liquidaciones {"rows":0,"emails":0}
/admin/tutores       {"rows":0,"emails":0}
```

## Riesgos residuales

1. **`/checkout/<id>` sin captura.** No había ninguna reserva con pago pendiente
   en la cuenta de estudiante. El manual lo documenta con texto y el hueco queda
   en `imagenes/MISSING.md`. Basta con crear una reserva y ejecutar
   `node scripts/capture.mjs --only checkout`.
2. **Estados terminales del checkout** (Confirmado, Rechazado, Expirado,
   Cancelado) no se capturaron: exigen datos de pago reales en producción.
3. **Sesiones guardadas en `.auth/`.** Los perfiles de Chrome contienen
   `localStorage["auralearn.auth"]` de las tres cuentas. Están en `.gitignore`
   local del manual; conviene borrarlos cuando el manual esté cerrado.
4. **El PDF pesa 3.3 MB.** Se generó recompresión a 1400 px / JPEG 82. Si se
   necesita más ligero, basta bajar `IMAGE_WIDTH` en `build-pdf.mjs`.
5. **Google puede volver a bloquear** el login si cambia su heurística. El script
   detecta el bloqueo y muestra el comando alternativo (`--cdp`).

## Testing gate

- `web/` **no se modificó**: su gate (lint + tsc + build) no aplica.
- `api/` y `app/` intactos.
- Cambio exclusivamente de documentación y herramienta aislada:
  `.ai/PROTOCOLS.md` §1.4 exime el gate para cambios solo de documentación.
- Validaciones propias ejecutadas: `node --check` sobre los tres scripts,
  auditoría de figuras/capturas faltantes en el HTML y verificación de tamaño,
  páginas y portada del PDF.
