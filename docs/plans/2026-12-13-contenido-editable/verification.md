---
plan: 2026-12-13-contenido-editable
status: completed
version: 0.46.0
---

# Verificación — Iconos de contacto, logout y páginas legales editables

## Gates

| Gate | Comando | Resultado |
|---|---|---|
| Backend build | `cd api && dotnet build` | ✅ 0 errores |
| Backend tests | `cd api && dotnet test` | ✅ **547 superados**, 10 omitidos, 557 total |
| Web tipos | `cd web && npx tsc --noEmit` | ✅ limpio |
| Web lint | `cd web && npm run lint` | ✅ 0 errores (8 warnings previos) |
| Web build | `next build --webpack` con URL pública simulada | ✅ incluye `/terminos`, `/privacidad`, `/ayuda` con `revalidate 60` |
| Seed | `node web/scripts/export-landing-defaults.mjs` | ✅ 27 207 bytes |

## Verificación funcional contra el API real

| Caso | Resultado |
|---|---|
| `GET /api/landing` | `legal.terms` (10 secciones), `legal.privacy` (7, con 5 viñetas), `help` (8 preguntas) |
| Fecha del seed | `2026-12-06T06:00:00Z` (medianoche de Costa Rica) → se muestra **«6 de diciembre de 2026»** |
| `PUT` editando **solo el hero** | términos y privacidad conservan la fecha del seed |
| `PUT` editando **solo términos** | términos pasan a la fecha del guardado; privacidad intacta |
| `/terminos` renderizado | 10 secciones numeradas por el render + fecha en es-CR |
| `/privacidad` renderizado | viñetas con etiqueta en negrita + «7. Cookies» |
| `/ayuda` renderizado | 8 preguntas en `<details>` + bloque de contacto |
| Editor `/admin/landing` | 5 entradas globales; guardar desde el formulario → «¡Contenido guardado!» y el `GET` refleja el cambio |
| Pie de página | «Centro de Ayuda» → `/ayuda` |
| **Logout desde `/admin/pagos`** | aterriza en `/`; `localStorage` vacío; «atrás» muestra «Acceso restringido», no la vista autenticada |

## Pendiente de verificación manual

1. Logout desde `/tutor/sesiones` y `/estudiante/reservas` (mismo hook, mismo resultado esperado).
2. Los tres iconos nuevos (`mail`, `call`, `smartphone`) aplicados en `hero.badges`,
   `postular.perks` y `chrome.footer.badges` y visibles en la portada.
