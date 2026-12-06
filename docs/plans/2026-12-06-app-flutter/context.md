---
id: app-flutter-context
plan: 2026-12-06-app-flutter
type: context
---

# Contexto — App Flutter TutHoras

## Alcance

Crear una app Flutter nativa (Android + iOS) en `app/` para **estudiantes y tutores**:

- Login con Google Sign-In (único método).
- Panel por rol: estudiante (`/student/*`), tutor (`/tutor/*`).
- Búsqueda de tutores con filtros, detalle con reseñas.
- Motor de reservas con bloques de 1–4 h y checkout SINPE (comprobante obligatorio).
- Reservas agrupadas, cancelación con política, reseña/edición.
- Monedero estudiante (saldo) y tutor (devengado, girado, historial, comprobante).
- Perfil y disponibilidad del tutor (sin wizard de postulación).

## Fuera de alcance

- Todo `/admin/*`. La app muestra "usa el web" si el rol es `Admin`.
- Wizard de postulación de tutor y gestión de documentos (se hace en `web/`).
- Landing pública / marketing, SEO, ISR.
- Pizarra realtime (no existe en el web todavía).
- Notificaciones push y correo.
- Edición de catálogos desde la app (solo lectura).

## Decisiones cerradas (2026-12-06)

| Tema | Decisión |
|------|----------|
| Catálogos configurables | **Endpoint nuevo** `GET /api/catalogs` sobre tabla singleton `platform_catalogs` (JSON). El web lo consume con fallback a sus constantes. |
| Plataformas | Android + iOS nativo. Sin Flutter Web → sin CORS, sin restricciones de Blob. |
| Auth | Solo Google Sign-In: `firebase_auth` + `google_sign_in` → `POST /api/auth/google`. |
| Arquitectura | Riverpod + go_router + dio + freezed/json_serializable. Feature-first. |
| Fase 1 del tutor | Tutor ya dado de alta; sin postulación. |
| Uploads | Endpoints multipart existentes (`/photo`, `/documents`, `/comprobante/file`), no Vercel Blob. |

## Restricciones técnicas descubiertas

1. **Sin refresh token**: JWT dura 8 h. La app re-emite sesión repitiendo `POST /api/auth/google` con idToken fresco.
2. **`403` puede llegar con body vacío** (`Forbid()` sin esquema de challenge). Mapear por status, nunca solo por body.
3. **Enums como string**, JSON camelCase, fechas UTC ISO-8601.
4. **`DateOnly`/`TimeOnly`** llegan como `"2026-12-25"` y `"08:00:00"` → parseo manual.
5. **Dinero es `int` en CRC** (₡ sin centavos).
6. **`idempotencyKey` es `varchar(100)`** → usar `block-<uuid4>` (36 + 6 = 42 chars).
7. **`subject` es obligatorio** y debe coincidir (case-insensitive) con `tutor.subjects`.
8. **Bloques**: 1–4 slots contiguos, mismo tutor, único comprobante por el total.
9. **`Application` no referencia `Microsoft.Extensions.Caching.Memory`** (GOTCHA-029).
10. **Servicio nuevo sin registrar en `Program.cs` → 500 en runtime** (GOTCHA-010).

## Referencias

- API: `api/AuraLearn.Api/Controllers/*` (19 controladores).
- Contratos web: `web/lib/api.ts`, `web/lib/types/*`.
- Lógica a portar (sin compartir código): `web/lib/session-order.ts`, `web/lib/reviews.ts`, `web/lib/time.ts`, `web/lib/reservation-status.ts`.
- Design tokens: `web/app/globals.css`.
- Mockups: `design/stitch/screens/01-directorio.png` … `05-panel-disponibilidad.png`.
