# Context — Header con sesión + rejilla de sesiones

**Fecha:** 2026-12-03 · **Versión:** 0.22.0 · **ADR:** ADR-018

## Solicitud

1. Quitar del header el botón «Reservar un Tutor» que aparece junto a «Inicio de sesión».
2. Hacer más llamativo el inicio de sesión y, tras iniciar sesión, mostrar quién está logueado (con su foto de Google si existe).
3. En el panel de sesiones, mostrarlas en horizontal (máximo 3 por fila) en lugar de una lista vertical.

## Decisiones cerradas con el usuario

| Tema | Decisión |
|------|----------|
| CTA «Reservar un Tutor» | Eliminarlo **por completo**: header + campo del editor + DTO/validador + seed JSON |
| Estilo del login | Botón **relleno primario** que navega a `/login` |
| Estado logueado | Avatar + nombre; al desplegar, opciones del portal + «Cerrar sesión» **al final** |
| Foto | Backend: `users.photo_url` desde el claim `picture` del ID token |
| Rejilla | Estudiante, tutor **y admin** (hasta admin) |
| Tutor | Prioridad a su foto de perfil propia sobre la de Google |

## Alcance

**Dentro:** contrato del CMS de la landing (`ctaLabel`), header, `users.photo_url`, `AuthResponse`/`/me`, tres paneles con listas de tarjetas, tarjeta de foto del tutor en `/tutor/perfil`.

**Fuera:** subida de foto para estudiantes/admin, portal `portal/`, `mentors.cardCtaLabel`/`errorCtaLabel` (campos distintos), apertura del popup de Firebase desde el header.

## Restricciones

- Next.js 16 (verificar APIs en `web/node_modules/next/dist/docs/`), React 19, Tailwind 4 con tokens MD3: no colores crudos.
- Backend: migraciones EF con `// ROLLBACK MANUAL` obligatorio; el scaffolder añade `UpdateData` espurios que se deben revisar.
- Contrato CMS: `landing-defaults.json` es la fuente única; `LandingContentDefaults.generated.cs` se regenera con `web/scripts/export-landing-defaults.mjs`, nunca a mano.
- ESLint react-hooks v6 rechaza `setState` síncrono dentro de efectos.

## Hallazgos relevantes

- El header ya tenía dos ramas (`authenticated`/`anonymous`) y un `PanelMenu` propio con las rutas por rol; no había avatar ni nombre.
- `web/lib/firebase.ts` descartaba `credential.user.photoURL`; el backend no leía el claim `picture`.
- Los tutores ya tenían foto (`tutors.photo_path`); `ITutorRepository.GetByUserIdAsync` existe pero el header no lo usaba.
- `GET /api/auth/me` devolvía claims y no mapeaba `email` (deuda documentada en `web/lib/api.ts`).
- `ProfilePhotoCard` estaba importado en `/tutor/perfil` pero **no renderizado** (la única forma de subir foto era inexistente en la UI).

## Riesgos

| Riesgo | Mitigación |
|--------|-----------|
| Sesiones ya guardadas sin `photoUrl` | `photoUrl` es opcional en el tipo; cae a iniciales |
| `/me` ahora consulta BD | `IUserRepository` ya está registrado; sin camino extra en `/me` autenticado |
| `/admin/pagos` a 3 columnas puede comprimirse | `dl` en 2 columnas y botones en fila; se valida en el smoke |
| Avatar del tutor desactualizado tras cambiar la foto | Sin caché de módulo: el header reconsulta al montarse |
