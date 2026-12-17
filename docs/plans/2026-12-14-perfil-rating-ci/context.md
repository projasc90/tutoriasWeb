---
plan: 2026-12-14-perfil-rating-ci
status: in-progress
---

# Contexto — Perfil del estudiante, calificación real y arreglo del CI

## Solicitud

1. Checkout: el icono `%` de la fila del cargo debía ser más pequeño y concordar con el texto.
2. Estudiante: página de perfil para editar el nombre y añadir teléfono opcional.
3. `web-ci`: la fase *Type-check* fallaba siempre.
4. Portada: el badge «4.98 / 5.0 · 1,200+ evaluaciones» debía ser una calificación real y
   poder activarse/desactivarse desde el panel de Admin.

## Diagnóstico (verificado antes de editar)

- **Icono `%`**: `MaterialIcon` usa la fuente Material Symbols; el tamaño del glifo lo da la
  clase de texto (`text-[14px]`) y la fila del cargo es `text-label-sm` (0.6875rem = 11 px).
  El icono iba un escalón por encima del texto en `order-summary.tsx` y `booking-engine.tsx`.
- **CI**: `web/app/layout.tsx` usa el tipo generado `LayoutProps<"/">` (`.next/types`).
  `next-env.d.ts` y `.next/` están ignorados por git; en CI `tsc` corría antes de cualquier
  generación → `TS2304: Cannot find name 'LayoutProps'`. `next typegen` es el comando
  documentado en Next 16 para generar tipos en CI.
- **Perfil**: `users` no tenía teléfono (`tutors.phone` es del cobro del tutor, otro concepto).
  No existía página ni endpoint de edición del perfil propio; `/api/auth/me` era de solo lectura.
- **Badge**: `ratingValue`/`ratingCaption` eran texto libre del CMS (`landing_settings`),
  sin relación con `reviews`. No existía agregado global de reseñas.

## Decisiones confirmadas con el usuario

- Perfil **solo web** (app Flutter queda como follow-up).
- Calificación = **promedio global de todas las reseñas** (`AVG(reviews.stars)` + `COUNT(*)`).
- **0 reseñas ⇒ badge oculto** (nunca una calificación inventada).
- CI: **`next typegen && tsc --noEmit`**.
- Icono `%` se ajusta en **checkout y motor de reserva**.
