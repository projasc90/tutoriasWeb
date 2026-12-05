# Verificación — Menú con visibilidad, rutas sugeridas e imagen del hero

**Fecha:** 2026-12-05 · **Versión:** 0.28.0

## Testing gate ejecutado

| Comando | Resultado |
|---|---|
| `cd api && dotnet build` | **0 advertencias, 0 errores** |
| `cd api && dotnet test` | **398/398** (378 previos + 20 nuevos) |
| `cd web && npm run lint` | **0 errores**, 8 warnings preexistentes (ninguno en archivos tocados) |
| `cd web && npx tsc --noEmit` | Limpio (`TSC_EXIT=0`) |
| `cd web && npm run build` | OK — **26 rutas** |

## Cobertura nueva (backend)

`LandingContentServiceTests` (+9):
- URL `https://` aceptada en el menú.
- `javascript:`, `data:` y `//host` rechazados (teoría con 3 casos).
- Un enlace con `Hidden: true` se persiste y se normaliza a booleano.
- `Get` normaliza los dos interruptores a `true` en un documento antiguo.
- `imagePath` con `javascript:` y `data:` rechazado (teoría).
- `imagePath` con `https://` aceptado.

`LandingImageServiceTests` (+11):
- Sin documento / sin imagen / con URL externa → `null` **sin tocar el storage**.
- Rutas de `comprobante`, `identificacion`, `photo` y sin prefijo de dueño → `null` (teoría de 4).
  Es la guarda del endpoint anónimo.
- Ruta `{id}/landing/{archivo}` → sirve el stream con su `content-type`.
- Subida: rechaza PDF, rechaza > 5 MB, y devuelve la ruta del storage en el caso válido.

## Comprobaciones de seguridad

| Riesgo | Mitigación | Verificación |
|---|---|---|
| `javascript:` en un enlace del menú | `IsAllowedNavHref` exige `/`, `#` o `http(s)` | Test de teoría |
| `//evil.com` (open redirect) | Rechazo explícito de `//` antes de comprobar `/` | Test de teoría |
| Publicar un comprobante ajeno vía `imagePath` | `IsLandingImagePath` en el endpoint anónimo | Test de teoría de 4 rutas |
| Escritura en el store por un no-Admin | El route ya exige que el pathname cuelgue del JWT; el endpoint multipart es `[Authorize(Roles="Admin")]` | Código revisado |
| Subir un PDF como imagen del hero | Whitelist MIME + extensión coherente, ≤ 5 MB | Test de subida |

## Comprobaciones de accesibilidad

- Los interruptores son `<button role="switch" aria-checked>` con `aria-label`.
- El `HrefField` asocia `<label htmlFor>` al `<select>` y usa `optgroup` para agrupar.
- El input de archivo está en `sr-only` y se acciona por un botón real (no un div clicable).
- La vista previa usa `alt` con el título de la sesión; el marcador vacío lleva `aria-hidden`.

## Verificación manual pendiente

1. `/admin/landing` → bloque «Menú y pie de página»: el desplegable lista las rutas agrupadas, el
   interruptor atenúa el enlace, y «Otra ruta o URL…» abre el texto libre conservando el valor.
2. Guardar con un enlace `https://` y con uno oculto → `GET /api/landing` devuelve ambos campos.
3. `GET /api/landing/hero-image` → 404 sin imagen y 200 con el `content-type` correcto tras subir.
4. Portada: ocultar un enlace del menú no lo muestra; la imagen aparece en el recuadro; apagar la
   tarjeta deja la píldora flotando; apagar ambas deja solo la imagen.
5. Un `Tutor` logueado: `/postular` sigue filtrándose aunque esté visible en el documento.
