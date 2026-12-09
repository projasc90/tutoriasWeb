# Contexto — Pizarra colaborativa dentro de Google Meet (add-on)

**Fecha:** 2026-12-09 · **Versión de partida:** `web` 0.34.0 · `api` .NET 10

## Pedido del usuario

Una pizarra colaborativa **dentro de Google Meet**: el tutor y el estudiante dibujan en la reunión
misma. Se implementa como **Google Meet add-on** (side panel + main stage), no como página aparte.

Restricciones fijadas por el usuario:

1. La pizarra **debe** vivir en Meet; el add-on es requisito de producto, no un canal opcional.
2. La única identidad del producto es **Google** (se elimina cualquier idea de cuentas locales).
3. Plan **Blaze** de Firebase, con un máximo estimado de **100 sesiones al mes**.
4. **No hay fase local**: se prueba contra `https://tuthoras.study` publicado.

## Arquitectura elegida

| Pieza | Decisión |
|---|---|
| Canal | Meet Add-ons SDK (`@googleworkspace/meet-addons`), dos rutas dentro de `web/` |
| Transporte en vivo | **Firebase Realtime Database** (no SignalR, no Firestore) |
| Autorización | ***rules* de RTDB + *grant* escrito por el API**; sin token de sala propio |
| Hosting | **Vercel**, mismo proyecto `web`. Firebase no aloja el frontend |
| Persistencia | El API guarda el log de eventos al cerrar (`finalize`). El transporte **nunca** toca Postgres |

## Hallazgos de la verificación (corrigen el plan original)

| # | Hallazgo | Evidencia |
|---|---|---|
| V1 | Un WebSocket de 60 min en Vercel Container es inviable: `maxDuration` 300 s (máx. 800 s) + scale-to-zero. Por eso **no** hay hub propio. | docs Vercel «Configuring maximum duration» |
| V2 | `web/next.config.ts` emite `X-Frame-Options: DENY` y `frame-ancestors 'none'` para `/:path*` → el iframe de Meet se bloquea. | `web/next.config.ts:44,58` |
| V3 | `next.config.ts` es la **única** fuente de headers; `web/vercel.json` no los repite (regla viva del repo). | `web/next.config.ts` |
| V4 | El preflight CORS en prod lo contesta el edge de `api/vercel.json`; sin `AllowCredentials` (sesión por `Authorization`, ADR-009). | `api/vercel.json`, ADR-009 |
| V5 | `PORT` ya resuelto por `entrypoint.sh` + `ASPNETCORE_URLS`; `PORT=8080` es requisito de despliegue. **Cero cambios.** | `api/entrypoint.sh` |
| V6 | GOTCHA-050: un `page.tsx` con `"use client"` no puede exportar `metadata` → wrappers server + `components/meet/*`. | `.ai` GOTCHA-050 |
| V9 | `additionalData` ≤ 4096 caracteres; `mainStageUrl`/`sidePanelUrl` ≤ 512. `moduleResolution: "bundler"` ya está. | docs Meet, `web/tsconfig.json` |
| V10 | La skill `realtime-whiteboard` exige `seq` por evento, throttle 30-60 ev/s y nada de broadcast global. | `.github/skills/realtime-whiteboard/SKILL.md` |
| V13 | `startActivity({ additionalData })` se difunde a **todos** los participantes de la reunión → **jamás** un secreto ahí. | docs Meet «Collaborate» |
| V15 | Firestore descartado por **modelo de datos**, no por precio: 1 escritura/s por documento obliga a trocear los trazos. | docs Firestore |
| V16 | RTDB en Blaze mantiene 10 GB/mes de bajada gratis → 100 sesiones (~1.5 GB) salen a **$0**. | firebase.google.com/pricing |
| V18 | Blaze habilita Cloud Functions → red de seguridad para el cierre desde un iframe. | firebase.google.com/pricing |
| V20 | **`User.ExternalSubject` ya guarda el UID de Firebase** (claim `sub`). Las *rules* comparan `auth.uid` sin mapeos. | `Domain/Entities/User.cs:38`, `AuthService.cs:129` |
| V21 | **No existe credencial de service account en el repo** → variable nueva `Firebase__ServiceAccountJson` + fail-fast. | grep en `api/**` |
| V22 | Cliente RTDB sin NuGet nuevo: JWT RS256 con `System.IdentityModel.Tokens.Jwt` (ya presente) + `HttpClient`, patrón `VercelBlobFileStorage` (ADR-009). | `AuraLearn.Api.csproj` |
| V24 | Side panel y main stage comparten origen y *top-level site* → **misma partición de storage**: un solo login. | partición de storage de Chrome |
| V27 | `headers()` **no puede** habilitar el iframe: XFO no admite un valor que permita `meet.google.com` (`DENY`/`SAMEORIGIN` bloquean, `ALLOW-FROM` está deprecado). | docs Next + MDN XFO |
| V28 | En Next 16 `middleware.ts` está deprecado y se llama **`proxy.ts`**; el orden es `headers()` → `redirects` → **Proxy** → filesystem. | docs Next «proxy» |
| V34 | Según la especificación de CSP, **si la respuesta trae `frame-ancestors`, el navegador ignora `X-Frame-Options`**. Basta con enviar CSP **enforzada** en `/meet`; borrar XFO es limpieza, no el mecanismo. | CSP3 §«frame-ancestors and frame-options», MDN |
| V30 | Los previews de Vercel **sí** son origen válido (`https`, estable por rama); lo que bloquea el iframe es la *Deployment Protection*. | docs Vercel «generated URLs» |
| V33 | El Marketplace SDK admite **varias deployments** → «TutHoras DEV» y «TutHoras» pueden coexistir. | docs Meet «Deploy a Meet add-on» |

## Decisiones acordadas

1. **RTDB** como transporte; **no** se implementa `WhiteboardHub` ni backplane Redis.
2. La autorización son las ***rules***: `auth.uid ∈ participants` **y** `status == "open"`; escribir exige
   además `auth.uid == newData.authorUid`.
3. `participants` se llena desde `User.ExternalSubject`, nunca con el `Guid` del API.
4. No partícipe → **404** `{ error: "WHITEBOARD_ROOM_NOT_FOUND" }` (GOTCHA-034: nunca 403).
5. `finalize` es la **única** vía de escritura a Postgres: valida `seq` monótono, tope ~4.5 MB e
   idempotencia por `(roomId, closedAt)`.
6. El add-on vive en el `web/` de Vercel. **No** se migra el frontend a Firebase Hosting/App Hosting.
7. Rutas nuevas fuera de `robots.ts`/`sitemap.ts`; `/meet` no se indexa.

## Fuera de alcance (declarado)

- Pizarra en la app Flutter (queda solo en web).
- Apuntes en PDF y grabación (la skill los menciona; hoy solo se persiste el log de eventos).
- Edición vectorial del lienzo ya dibujado (solo añadir trazo y limpiar).
- Varias pizarras simultáneas por reserva (una sala por `reservationId`).
