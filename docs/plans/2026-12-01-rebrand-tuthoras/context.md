# Contexto — Renombre visual a TutHoras

**Fecha:** 2026-12-01 · **Versión:** 0.15.0 · **ADR:** ADR-011

## Solicitud

> «Se debe cambiar el nombre de la app a nivel visual ya que se debe llamar TutHoras.»

El pedido delimita el alcance: **visual**. No se reestructura el repositorio.

## Estado encontrado

La marca `AuraLearn` aparecía en 31 puntos de la capa de presentación de `web/`:

| Área | Archivos |
|------|----------|
| Metadata/SEO | `app/layout.tsx`, `app/postular/page.tsx` |
| Header/footer/landing | `components/landing/{currency-toggle,footer,tutor-cta}.tsx` |
| Auth | `app/login/page.tsx`, `app/registro/page.tsx` |
| Checkout | `components/checkout/{order-summary,payment-method-card}.tsx` |
| Paneles | `app/tutores`, `app/admin/{tutores,configuracion,pagos}`, `app/tutores/[id]`, `app/tutor/disponibilidad`, `app/estudiante/monedero` |
| Flujos tutor | `components/tutor/booking-engine.tsx`, `components/tutor/availability/save-action-bar.tsx`, `components/tutor/profile/profile-form.tsx`, `components/onboarding/step-review.tsx` |
| Comentarios | `app/globals.css`, `lib/api.ts` |

Además aparecía en documentación (`README.md`, `.ai/`, `.github/`) y, de forma **no visual**, en namespaces .NET, `AuraLearn.slnx`, CI, Dockerfiles, workflows y la clave `localStorage` `auralearn.auth`.

## Restricciones detectadas

1. **`AUTH_STORAGE_KEY = "auralearn.auth"`** — renombrarla invalida la sesión persistida de todos los usuarios; es un logout masivo a cambio de cero cambio visible.
2. **Namespaces y proyectos .NET** — renombrar `AuraLearn.Api`/`.Application`/`.Domain`/`.Infrastructure`, la solución y las carpetas toca rutas de build, caché de CI y configuración de despliegue.
3. **`metadataBase = https://auralearn.cr`** — sin dominio definitivo, cambiarlo rompe OpenGraph/canonical.
4. **`favicon.ico`** — es el icono por defecto de `create-next-app` (no contiene la marca); sustituirlo requiere un asset de diseño real.
5. **Monograma del logo** — el cuadrado con la letra `A` es marca (header, footer, login, registro). Se distingue del avatar de tutor en `app/tutores/page.tsx:288`, que es la inicial del tutor.

## Decisiones confirmadas con el usuario

| Tema | Decisión |
|------|----------|
| Alcance | Solo capa visible de `web/` |
| Nombres legales | **Sí** se renombran (incluye razón social `S.A.`) |
| Identificadores internos | **No** tocar (`auralearn.auth`, namespaces .NET) |
| Dominio | Mantener `auralearn.cr` por ahora |
| Docs | **Sí**, actualizar `README.md`, `.ai/` y `.github/` |
