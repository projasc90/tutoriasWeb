---
plan: 2026-12-04-content-editor-postular
status: completed
version: 0.26.0
---

# Summary — Editor de contenido con menú lateral y textos de `/postular`

## Qué se entregó

### 1. `/postular` deja de tener textos hardcodeados

`web/app/postular/page.tsx` pasa de componente estático a **server component `async`** que
lee `getLandingContent()` (ISR 60 s, igual que la portada). La columna izquierda —insignia,
titular, párrafo y ventajas— sale del nuevo nodo `postular` del documento, y el header recibe
`chrome={content.chrome.nav}` para no depender del hook cliente (sin parpadeo de marca).

**Eliminado:** el bloque «Ingresos promedio estimados / ₡380,000 / al mes impartiendo 6 horas
semanales». Era copy fijo en código y no debía estar en esa página.

### 2. El CMS gana un bloque global «Página Postular»

| Capa | Cambio |
|------|--------|
| Contrato C# | `LandingPostularDto(Badge, Title, Description, Perks)` + `LandingPostularPerkDto(Icon, Text)`, insertado **antes de `UpdatedAt`** |
| Servicio | `WithBlanks()` rellena el nodo ausente con los defaults en lectura **y** escritura |
| Validador | `ValidatePostular`: 1-6 ventajas; badges/título/párrafo obligatorios con las longitudes de siempre; iconos de las ventajas entran en la whitelist compartida |
| Seed | Nodo `postular` en `landing-defaults.json` → regenerado `LandingContentDefaults.generated.cs` |
| Tipos web | `LandingPostular` / `LandingPostularPerk`; `normalizeLandingContent()` cubre documentos antiguos también en el cliente |

**Sin migración:** el documento se guarda como JSON, así que un nodo nuevo es aditivo. Un
documento guardado antes del cambio se sirve completo porque `WithBlanks` lo completa.

### 3. Editor de contenido en dos columnas

Antes: una tarjeta «Secciones y orden» arriba, una fila de **píldoras** para elegir sección y
el chrome siempre visible al final — el mismo listado de secciones aparecía dos veces.

Ahora: `lg:grid-cols-[300px_minmax(0,1fr)]`.

- **Izquierda** (`content-sidebar.tsx`, controlado, sticky): las 10 secciones con su **número
  de orden**, flechas de reordenar y toggle de visibilidad (hero bloqueado), más un divisor y
  los dos bloques globales: «Página Postular» y «Menú y pie de página».
- **Derecha:** solo el formulario de la entrada seleccionada (`activeEntry`, 12 valores). El
  chrome ya no se pinta siempre, y el orden/visibilidad se opera donde se selecciona.

`section-list-editor.tsx` se eliminó: su lógica vive en el sidebar y así hay una sola fuente
del orden en pantalla.

## Impacto arquitectónico

- `landing_settings` sigue siendo **un** documento; el nombre del endpoint y del permiso no
  cambian (`GET /api/landing`, `PUT /api/admin/landing` con rol `Admin`).
- El contrato tiene ahora **tres espejos** (C# / TS / JSON). El script de export y el test de
  seed son la red de seguridad: si el JSON cambia y no se regenera, el test falla.

## Deuda / fuera de alcance

- No hay vista previa ni botón «Ver /postular» en el editor.
- `finalCta` (portada) y `postular` (página) mantienen copy **separado** a propósito: sirven
  mensajes distintos y unificarlos acoplaría dos rutas con audiencias diferentes.
- El `<OnboardingWizard />` sigue sin encabezado propio.
