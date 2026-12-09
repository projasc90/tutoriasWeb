# Resumen — Renombre visual a TutHoras

**Fecha:** 2026-12-01 · **Versión:** 0.15.0 · **ADR:** ADR-011

## Resultado

La aplicación muestra **TutHoras** en toda la interfaz. El cambio es exclusivamente de marca visible; no se tocó la estructura técnica del repositorio.

## Archivos modificados (24)

**Código (`web/`)**

| Archivo | Cambio |
|---|---|
| `app/layout.tsx` | `title` y `openGraph.title` |
| `app/postular/page.tsx` | `metadata.title`, `description`, badge «Mentor TutHoras» |
| `app/login/page.tsx` | Monograma `T` + «Inicia sesión en TutHoras» |
| `app/registro/page.tsx` | Monograma `T` |
| `app/tutores/page.tsx` | Copyright |
| `app/admin/tutores/page.tsx` | Copyright |
| `app/admin/configuracion/page.tsx` | Copy de política de reserva |
| `app/admin/pagos/page.tsx` | Mensaje de acceso restringido |
| `app/tutores/[id]/page.tsx` | Sello «Verificado por TutHoras» |
| `app/tutor/disponibilidad/page.tsx` | Nota de reglas administradas |
| `app/estudiante/monedero/page.tsx` | Texto de uso del saldo |
| `app/globals.css` | Comentario de cabecera de tokens |
| `components/landing/currency-toggle.tsx` | Logo: monograma `T` + `TutHoras` |
| `components/landing/footer.tsx` | Logo, copyright `TutHoras, S.A.` |
| `components/landing/tutor-cta.tsx` | Badge «Mentor TutHoras» |
| `components/checkout/order-summary.tsx` | `TutHoras Costa Rica`, soporte WhatsApp |
| `components/checkout/payment-method-card.tsx` | Titular SINPE e IBAN |
| `components/tutor/booking-engine.tsx` | «Garantía 100% TutHoras» |
| `components/tutor/availability/save-action-bar.tsx` | «Guardando en TutHoras...» |
| `components/tutor/profile/profile-form.tsx` | Hint del campo Nombre |
| `components/onboarding/step-review.tsx` | Declaración legal |
| `lib/api.ts` | Comentario del cliente HTTP |
| `package.json` | `0.14.2` → `0.15.0` |

**Documentación:** `README.md`, `.ai/{CONTEXT_INDEX,CURRENT_STATE,ACTIVE_MEMORY,GLOSSARY,PROJECT_MAP,version-changes,ADR_LOG}.md`, `.github/copilot-instructions.md`, `.github/instructions/{frontend,ai-context,infra,testing}.instructions.md`, más `docs/plans/2026-12-01-rebrand-tuthoras/`.

## Decisiones clave

- **Nombres legales incluidos:** `TutHoras Costa Rica`, `TutHoras Centroamérica S.A.`, `© TutHoras, S.A.`
- **No se renombró nada técnico:** namespaces y proyectos `AuraLearn.*`, `AuraLearn.slnx`, carpetas, CI, Dockerfiles.
- **`AUTH_STORAGE_KEY` intacta** → sesiones activas siguen válidas, sin re-login forzado.
- **`metadataBase` intacto** (`https://auralearn.cr`) → hasta tener dominio definitivo.
- **Monograma `A` → `T`** solo en los cuatro puntos de marca reales; el avatar de tutor conservó su inicial dinámica.

## Validación

- `npm run lint` → 0 errores (10 warnings preexistentes).
- `npx tsc --noEmit` → limpio.
- `npm run build` → 22 rutas OK.
- HTML generado verificado: títulos, `og:title` y monogramas correctos; **0** ocurrencias de `AuraLearn` en `/`, `/login` y `/postular`.

## Seguimientos

1. ~~Sustituir `favicon.ico` (hoy el icono por defecto de `create-next-app`) cuando
exista el asset de TutHoras.~~ **Resuelto en v0.32.0** (2026-12-08) con
`design/brand/tuthoras-icon.png` + `npm run icons`.
2. Actualizar `metadataBase` al dominio definitivo.
3. Fase opcional: renombrar solución, proyectos, namespaces y CI de forma atómica.
