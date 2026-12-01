# Plan — Renombre visual a TutHoras

**Versión objetivo:** 0.15.0 · **ADR:** ADR-011

## Enfoque

Reemplazo quirúrgico de la cadena de marca en la capa de presentación y cambio del monograma del logo (`A` → `T`). Sin cambios de rutas, contratos ni configuración de build.

## Fases

### 1. Metadata y SEO
- `web/app/layout.tsx`: `title` y `openGraph.title`.
- `web/app/postular/page.tsx`: `metadata.title` + `metadata.description`.
- `metadataBase` **sin cambios**.

### 2. Header, footer y landing
- `components/landing/currency-toggle.tsx`: `Logo()` → monograma `T` + `TutHoras`.
- `components/landing/footer.tsx`: monograma, texto y `© TutHoras, S.A.`.
- `components/landing/tutor-cta.tsx`: badge `Mentor TutHoras`.

### 3. Autenticación
- `app/login/page.tsx`: monograma `T` + «Inicia sesión en TutHoras».
- `app/registro/page.tsx`: monograma `T` (el avatar de tutor **no** se toca).

### 4. Checkout y pagos
- `components/checkout/order-summary.tsx`: `TutHoras Costa Rica` + soporte WhatsApp.
- `components/checkout/payment-method-card.tsx`: titular SINPE `TutHoras Centroamérica S.A.` + texto de IBAN.

### 5. Paneles y flujos
- `app/tutores/page.tsx`, `app/admin/tutores/page.tsx` (copyright).
- `app/admin/configuracion/page.tsx`, `app/admin/pagos/page.tsx`.
- `app/tutores/[id]/page.tsx` (sello de verificación).
- `app/tutor/disponibilidad/page.tsx`, `app/estudiante/monedero/page.tsx`.
- `components/tutor/booking-engine.tsx`, `.../availability/save-action-bar.tsx`, `.../profile/profile-form.tsx`, `components/onboarding/step-review.tsx`.

### 6. Comentarios
- `app/globals.css` (cabecera del bloque de tokens).
- `lib/api.ts` (comentario del cliente HTTP, conservando la referencia a `AuraLearn.Application/Dto/...`).

### 7. Cierre documental
- `README.md`: título y licencia.
- `.ai/`: `CONTEXT_INDEX`, `CURRENT_STATE`, `ACTIVE_MEMORY`, `GLOSSARY`, `PROJECT_MAP`, `version-changes`, `ADR_LOG` (ADR-011).
- `.github/`: `copilot-instructions.md` y `instructions/{frontend,ai-context,infra,testing}.instructions.md` (solo menciones de marca; rutas `AuraLearn.*` intactas).
- `web/package.json`: `0.15.0`.

## Fuera de alcance

Renombrar proyectos .NET, solución, carpetas, workflows y Dockerfiles; `AUTH_STORAGE_KEY`; `design/stitch/**`; `web/.next/**`; `favicon.ico`.

## Verificación

- `grep -rn "AuraLearn" web/app web/components web/lib` → solo los 6 casos intencionales.
- `cd web && npm run lint && npx tsc --noEmit`.
- Revisión visual de `/`, `/login`, `/registro`, `/postular`, `/tutores`, `/panel`.
