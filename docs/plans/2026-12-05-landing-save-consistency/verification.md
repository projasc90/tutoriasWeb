# Verificación — Consistencia del guardado del CMS de landing

**Fecha:** 2026-12-05 · **Versión:** 0.28.1

## Testing gate

| Comando | Resultado |
|---|---|
| `cd api && dotnet build` | 0 advertencias, 0 errores |
| `cd api && dotnet test` | **405/405** (398 previos + 7 nuevos) |
| `cd web && npm run lint` | 0 errores (8 warnings preexistentes, ajenos) |
| `cd web && npx tsc --noEmit` | limpio |
| `cd web && npm run build` | OK, 26 rutas |

## Tests nuevos

`LandingImageServiceTests` (+5):
- `Confirm` acepta un blob que existe con el tamaño declarado.
- `Confirm` rechaza un blob inexistente (store privado / subida interrumpida).
- `Confirm` rechaza una ruta de otro usuario **sin consultar el storage**.
- `Confirm` rechaza un tamaño distinto al declarado.
- `Confirm` rechaza un blob que no es imagen.

`LandingContentServiceTests` (+2):
- Un documento con dos enlaces inválidos en lugares distintos devuelve **ambos** errores, cada uno
  con su `Property` y el mismo `Code`.
- Un `imagePath` inválido produce **un solo** error apuntando a `hero.showcase.imagePath`, no a los
  enlaces (regresión del síntoma 3).

## Corrección de la causa raíz (no cubierta por tests automáticos)

El estado del editor no tiene runner de pruebas en `web/`. Se verifica por inspección y de forma
manual:

- `grep "setContent({ ...content"` → sin resultados en `web/app/admin/landing/page.tsx`.
- Los once casos de `SectionEditor` usan `onChange(previous => ...)`.
- `ContentSidebar` y `restoreDefaults` usan la misma forma funcional.

## Verificación manual (obligatoria: es un bug de interacción)

1. Editar el titular del hero → cambiar al menú → añadir un enlace → volver al hero: los tres
   cambios siguen presentes antes de guardar.
2. Guardar una sola vez → recargar la página → los tres persisten.
3. Guardar → navegar a `/` sin recargar: el menú y el pie muestran ya lo nuevo.
4. Subir una imagen con Blob activo y con Blob desactivado: en ambos casos la imagen se ve en el
   recuadro y no aparece ningún error al guardar.
5. Forzar un `href` como `javascript:alert(1)` en un enlace del menú: el 422 nombra
   «Menú · enlace N» y no menciona los enlaces del pie.

## Riesgos revisados

| Riesgo | Estado |
|---|---|
| `fieldErrors` rompe el narrowing de `ApiResult` en otros consumidores | Campo opcional en la rama de error; `tsc` limpio |
| `refresh()` del hook dispara un GET extra por guardado | Una sola petición; el hook ya deduplica con `inflight` |
| El `attach` falla en dev sin Blob | Solo se llama cuando `isBlobEnabled()`; el camino multipart no lo usa |
| `Confirm` bloquea imágenes grandes legítimas | Compara contra el tamaño declarado por el cliente y el tope de 5 MB |
