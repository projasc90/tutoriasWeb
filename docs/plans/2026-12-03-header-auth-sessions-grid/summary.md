# Summary — Header con sesión + rejilla de sesiones

**Fecha:** 2026-12-03 · **Versión:** 0.22.0 · **ADR:** ADR-018

## Qué cambió

### 1. Header: se va el CTA, llega la cuenta

- **Eliminado** el botón «Reservar un Tutor» del header y **todo su contrato**: `chrome.nav.ctaLabel` sale de `landing-defaults.json`, del seed generado, de `LandingNavDto`, de `LandingContentValidator`, de `web/lib/types/landing.ts` y del editor `/admin/landing`.
- **Sin sesión:** un solo botón **relleno primario** «Iniciar sesión» con icono, visible también en móvil (antes el login se ocultaba bajo `sm`).
- **Con sesión:** nuevo `UserMenu` (`web/components/auth/user-menu.tsx`) con avatar + nombre. El desplegable muestra nombre, correo, rol, las rutas del portal según el rol y **«Cerrar sesión» al final**. Cierra con Escape, clic fuera y al navegar (estado modelado como «abierto en esta ruta», sin `setState` en efectos).
- El antiguo `PanelMenu` y su botón de logout suelto desaparecen: `nav.panelLabel` se reutiliza como `aria-label` del disparador, así no queda ningún campo del CMS sin efecto.

### 2. Foto de Google persistida

- `users.photo_url` (`varchar(500)`, nullable) + migración `AddUserPhotoUrl`.
- El claim `picture` del ID token **ya verificado** se lee en `FirebaseIdTokenValidator`, se sanea (solo `http`/`https`, ≤500 caracteres) y viaja en `ExternalIdentity.PhotoUrl`.
- `AuthService` la persiste en el alta, en la vinculación por email y la refresca si cambió; **un token sin `picture` no borra** la foto existente ni provoca escrituras.
- `AuthResponse` y `GET /api/auth/me` la exponen. `/me` pasa a leer de la base, lo que de paso corrige la deuda de `email` no mapeado.

### 3. Avatar del header

`useUserAvatar` (`web/hooks/use-user-avatar.ts`) resuelve la foto con prioridad **foto de perfil del tutor → foto de Google → iniciales**, usando el `Avatar` de base-nova (que hasta ahora no se usaba en el proyecto).

### 4. Paneles en rejilla

`/estudiante/reservas`, `/tutor/sesiones` y `/admin/pagos` pasan de `flex flex-col gap-4` a `grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3`, con tarjetas `h-full flex-col` y acciones al pie (`mt-auto`) para filas parejas. Los contenedores suben a `max-w-7xl`, alineados con `StudentSubnav` y `TutorPageHeader`. La tarjeta de pagos reorganiza su `dl` a 2 columnas y sus botones a fila.

### 5. Arreglo colateral

`ProfilePhotoCard` estaba importado en `/tutor/perfil` pero **no se renderizaba**: la foto de perfil del tutor no se podía subir desde la UI. Ahora aparece en la columna lateral junto a la tarjeta de verificación.

## Qué no cambió

- El popup de Google sigue ocurriendo en `/login` (ahí vive el manejo de `auth/unauthorized-domain`); el header solo navega.
- El JWT **no** transporta la foto: se resuelve por `/me` o la sesión, evitando tokens obsoletos.
- Se mantiene la clave de `localStorage` (`auralearn.auth`) y las sesiones ya guardadas funcionan sin migración.
- `mentors.cardCtaLabel`/`errorCtaLabel` (campos distintos del CMS) intactos.
- No se toca `portal/` ni se añade subida de foto para estudiantes/admin.

## Deuda y próximos pasos

1. **Manual:** aplicar la migración (`dotnet ef database update`) y definir `Firebase__ProjectId` para el smoke real del popup.
2. La foto de estudiante/admin solo existe si entra con Google; sin `picture` se muestran iniciales. Si se quiere foto subible para todos, hace falta endpoint propio (patrón `TutorPhotoService`).
3. Si `/admin/pagos` se ve comprimido a 3 columnas en ~1280 px, bajar esa página a `xl:grid-cols-2`.
4. El avatar del tutor se actualiza al navegar (header remontado), no en el instante de subir la foto.
