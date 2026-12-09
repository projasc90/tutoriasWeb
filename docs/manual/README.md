# docs/manual — Manual de usuario de TutHoras

Manual de usuario de **`https://tuthoras.study`** con capturas reales, compilable a PDF.
Vive fuera de `web/` a propósito: no añade dependencias ni scripts al gate del frontend.

**Estado actual:** 28 capturas · `manual.pdf` de 46 páginas (3.4 MB) con índice
numerado · único hueco `/checkout/<id>` (la cuenta de prueba no tenía reservas
pendientes de pago).

| Archivo | Qué es |
|---------|--------|
| `manual.md` | **Fuente del manual.** Todo el texto; referencia las capturas de `imagenes/` |
| `manual.pdf` | Salida compilada (portada, índice, paginado) |
| `imagenes/*.png` | Capturas desktop a página completa, numeradas en orden de manual |
| `imagenes/MISSING.md` | Rutas que el manual documenta con texto porque no había datos reales |
| `scripts/lib/steps.mjs` | **Fuente única** de qué se captura, en qué orden y con qué sesión |
| `scripts/lib/actions.mjs` | Acciones interactivas (escribir en el buscador, abrir un modal) |
| `scripts/lib/redact.mjs` | Difumina correos, teléfonos y avatares antes de capturar |
| `scripts/capture.mjs` | Captura con Playwright y perfil persistente |
| `scripts/build-pdf.mjs` | `marked` → HTML autocontenido → `page.pdf()` |
| `scripts/lib/brand.mjs` | Deriva el monograma **sin fondo** desde `design/brand/` |
| `scripts/lib/slices.mjs` | Parte las capturas que no caben en una página A4 |
| `assets/tuthoras-mark.png` | Monograma derivado (RGBA, esquinas transparentes) |

## Requisitos

- Node 22 (`web/package.json` ya lo exige) y **Google Chrome** instalado: el flujo de
  OAuth de Google rechaza el Chromium empaquetado de Playwright.
- `npm install` en esta carpeta (Playwright, `marked`, `sharp`).

## Capturar

```bash
cd docs/manual
npm install
npx playwright install chromium      # navegador de respaldo

node scripts/capture.mjs --group public
node scripts/capture.mjs --group student
node scripts/capture.mjs --group tutor
node scripts/capture.mjs --group admin
```

Cada corrida abre **Chrome visible** con un perfil propio en `.auth/<grupo>`.

- **`public`** no necesita sesión.
- **`student` / `tutor` / `admin`** piden login **una vez**: el script avisa, tú entras
  con Google en la ventana abierta y el script continúa **solo** cuando detecta la
  sesión (sondea `localStorage["auralearn.auth"]`, máx. 10 min). El perfil
  persistente deja la sesión guardada para las siguientes corridas.
- Si la sesión guardada es de otro rol, el script lo advierte antes de seguir.

> **Google OAuth bloquea navegadores automatizados.** Por eso el script lanza
> Chrome con `ignoreDefaultArgs: ["--enable-automation"]` y
> `--disable-blink-features=AutomationControlled`. Si aun así aparece «No puedes
> acceder», usa `--cdp` con tu Chrome de siempre (ver más abajo).

Opciones:

```bash
node scripts/capture.mjs --only perfil-tutor            # una captura suelta
node scripts/capture.mjs --base http://localhost:3000   # contra el dev server
node scripts/capture.mjs --keep-open                    # no cerrar Chrome al terminar
```

### Reutilizar tu Chrome ya abierto (`--cdp`)

Si Google insiste en bloquear el navegador del script, lanza tu Chrome con el
puerto de depuración abierto, inicia sesión ahí y apunta el capturador a él:

```bash
"/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" \
  --remote-debugging-port=9222 --user-data-dir="$HOME/.cache/tuthoras-manual"

node scripts/capture.mjs --cdp http://127.0.0.1:9222 --group student
```

Con `--cdp` el script **nunca** cierra tu navegador: solo se desconecta.

Las capturas marcadas `redact: true` en `steps.mjs` (`/admin/pagos`, `/admin/usuarios`,
`/admin/liquidaciones`…) se difuminan **antes** de guardar el PNG.

Los pasos con `{tutorId}` / `{reservationId}` se resuelven contra el sitio real; si no
hay tutores o reservas, se omiten y quedan anotados en `imagenes/MISSING.md`.

## Compilar el PDF

```bash
node scripts/build-pdf.mjs              # manual.pdf (A4 vertical, índice numerado)
node scripts/build-pdf.mjs --landscape  # capturas más grandes
node scripts/build-pdf.mjs --html       # deja manual.preview.html para depurar
```

El PDF incrusta las imágenes en base64 (recomprimidas a 1400 px) y avisa por consola de
cualquier captura referenciada en `manual.md` que no exista.

### Cómo funciona el índice numerado

Son **dos pasadas**:

1. Se imprime el PDF con `—` en la columna de páginas.
2. Con `pdfjs-dist` se lee en qué página cayó cada encabezado y se vuelve a imprimir
   con los números reales.

La página se localiza por un **marcador ASCII invisible** (`[[0]]`, `[[1]]`… en
blanco y 5 pt) que el generador inyecta junto a cada título. Buscar por el texto
del título no es fiable: el extractor de `pdfjs` parte ligaduras («per fi l»,
«califi car») y varios títulos quedaban sin página.

> No cambiar el marcador a `opacity: 0` ni `display: none`: Chrome deja de pintar
> el texto y el PDF pierde la referencia (51/51 títulos fallaban).

### Capturas partidas

Una captura más alta que la caja útil de una A4 (182 × 245 mm) se empuja a la
página siguiente y deja un hueco enorme. `scripts/lib/slices.mjs` la parte en
tramos de alto `ancho × 1.2` con 24 px de solape; cada tramo es una figura con el
pie «Directorio de tutores · 1/2».

Hoy se parten cinco capturas: `01-portada` (3 tramos), `05-directorio`,
`07-perfil-tutor`, `15-estudiante-reservas` y `21-tutor-sesiones` (2 cada una).

## Añadir una captura

1. Añade el paso a `STEPS` en `scripts/lib/steps.mjs` (`id`, `group`, `title`, `path`,
   `kind`, y `redact` si muestra datos personales).
2. Captura su grupo: `node scripts/capture.mjs --only <id>`.
3. Inserta la figura en `manual.md`:

   ```md
   ![Descripción](imagenes/NN-<id>.png)
   ```

   El número es la posición del paso en `STEPS`; cópialo de la salida del script.
4. Regenera el PDF.

## Convenciones

- **Solo desktop.** El manual documenta la web; la app Flutter (`app/`) está fuera de alcance.
- **Idioma:** castellano de Costa Rica, tuteo, misma terminología que `web/app/ayuda/page.tsx`.
- **No prometer reglas que el backend no implemente.** Los valores por defecto (ventana de
  pago 60 min, cancelación con crédito a partir de 12 h, garantía de 15 min, comisión 10 %)
  salen de `api/` y del glosario, no de la imaginación.
- `.auth/` y `node_modules/` están en `.gitignore` local: nunca se versionan.
