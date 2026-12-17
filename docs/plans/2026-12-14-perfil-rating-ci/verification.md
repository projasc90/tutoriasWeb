---
plan: 2026-12-14-perfil-rating-ci
status: completed
---

# Verificación

## Automática

| Gate | Comando | Resultado |
|---|---|---|
| Tests backend | `cd api && dotnet build && dotnet test` | **592 superados**, 10 omitidos (sin `AURALEARN_TEST_POSTGRES`), 0 errores |
| Build backend | `dotnet build` | Compilación correcta |
| Migración | `dotnet ef database update` | `ALTER TABLE users ADD phone character varying(20)` aplicada |
| Lint web | `cd web && npm run lint` | 0 errores (8 warnings preexistentes) |
| Type-check | `cd web && npm run type-check` | `next typegen` + `tsc --noEmit` limpio |
| Build web | `NEXT_PUBLIC_API_URL=https://api.tuthoras.test NEXT_PUBLIC_SITE_URL=https://tuthoras.study npm run build` | OK, 40 rutas (nueva `/estudiante/perfil`) |

## Smoke del API local (`:5099`)

- `GET /api/landing/rating` → `{"average":0,"count":0}` (BD sin reseñas).
- `GET /api/landing` → `showcase.showRating: true`, sin `ratingValue`/`ratingCaption`.
- Registro de un usuario temporal → `GET /api/auth/me` con `phone: null`.
- `PATCH /api/auth/me` nombre + `"+506 8888 1234"` → `phone: "88881234"` normalizado.
- `PATCH` teléfono `"12345"` → `422 {"error":"PROFILE_PHONE_INVALID"}`.
- `PATCH {}` → `422 {"error":"PROFILE_UPDATE_EMPTY"}`.
- `PATCH {"phone":""}` → `phone: null` (borrado).
- Usuario temporal eliminado de la BD tras la prueba.

## Manual (pendiente en navegador)

- `/estudiante/perfil`: editar nombre, guardar y comprobar que el menú del header cambia sin re-login.
- Portada: con reseñas reales el badge muestra media y total; apagar el toggle en
  `/admin/landing` lo oculta en ≤60 s; con 0 reseñas no aparece.
- Checkout y motor de reserva: icono `%` alineado con el texto de 11 px.
