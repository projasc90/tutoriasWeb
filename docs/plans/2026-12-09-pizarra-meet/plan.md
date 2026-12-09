# Plan — Pizarra colaborativa dentro de Google Meet (add-on)

Transporte: **RTDB**. Autorización: ***rules* + *grant***. Hosting: **Vercel** (`web/`).
Sin fase local: la validación es contra `https://tuthoras.study`.

## Fase 0 — Stub y desbloqueo del iframe (bloquea el resto)

| # | Cambio | Archivos |
|---|--------|----------|
| 0.1 | `proxy.ts` con matcher `/meet/:path*`: envía `Content-Security-Policy: frame-ancestors 'self' https://meet.google.com` **enforzada** y borra `X-Frame-Options`. El CSP es el mecanismo (V34); el borrado es limpieza | `web/proxy.ts` |
| 0.2 | Variables de entorno públicas del add-on, leídas **solo** por `lib/env.ts` | `web/lib/env.ts`, `web/scripts/check-env.mjs`, `web/.env.example` |
| 0.3 | Layout sin chrome + página del side panel (wrapper server) + vista cliente | `web/app/meet/layout.tsx`, `web/app/meet/sidepanel/page.tsx`, `web/components/meet/side-panel.tsx` |
| 0.4 | `/meet` fuera del índice de buscadores | `web/app/robots.ts` |
| 0.5 | **Verificación bloqueante** (manual, 1 min): `curl -sI https://tuthoras.study/meet/sidepanel` → CSP con `frame-ancestors` presente | `verification.md` |
| 0.6 | Manifest en Google Cloud (click-ops): Marketplace **SDK** + Workspace add-ons API; `sidePanelUrl`, `addOnOrigins: ["https://tuthoras.study"]`, `supportsScreenSharing: false`, logos claro/oscuro | Google Cloud Console |
| 0.7 | Criterio de salida: en Meet, *Actividades → Tus complementos → TutHoras* abre el panel y muestra el texto del stub | manual |

> Si el `curl` no muestra `frame-ancestors`, el Proxy no se está ejecutando en ese path: plan B es
> un matcher negativo `/((?!meet).*)` en `next.config.ts` con una regla explícita para `/meet`.

## Fase 1 — Backend (.NET)

| # | Cambio | Archivos |
|---|--------|----------|
| 1.1 | Cliente RTDB: JWT RS256 con la service account → `oauth2.googleapis.com/token` → `PUT` REST con `HttpClient`; caché del access token ~55 min | `Infrastructure/Integrations/FirebaseRealtimeDatabaseClient.cs` |
| 1.2 | `IWhiteboardRoomService`: valida participación en `Reservation` `Confirmed` dentro de la ventana y escribe el *grant* (`participants` desde `ExternalSubject`) | `Application/Services/WhiteboardRoomService.cs` |
| 1.3 | Endpoints `POST /api/whiteboard/rooms`, `GET /api/whiteboard/rooms/{reservationId}`, `POST /api/whiteboard/rooms/{roomId}/finalize` + rate limit | `Api/Controllers/WhiteboardController.cs` |
| 1.4 | `finalize`: autoría, `seq` monótono, tope ~4.5 MB, idempotente por `(roomId, closedAt)`; marca el *grant* como `closed` | ídem + repositorio |
| 1.5 | DI + fail-fast de `Firebase__ServiceAccountJson` fuera de Development (exento en modo migraciones) | `Api/Program.cs` |
| 1.6 | Tablas `whiteboard_sessions` + `whiteboard_events` con `// ROLLBACK MANUAL` | `Infrastructure/Migrations/*AddWhiteboardSessions*` |
| 1.7 | *Rules* de RTDB versionadas | `firebase/database.rules.json` |
| 1.8 | Cloud Function de barrido para grants vencidos sin `closed` | `firebase/functions/` |
| 1.9 | Tests: servicio, `finalize` y cliente RTDB (handler falso) | `api/tests/AuraLearn.Tests/*` |

## Fase 2 — Frontend en Meet

| # | Cambio | Archivos |
|---|--------|----------|
| 2.1 | Login Google en el side panel → `POST /api/auth/google` → `POST /api/whiteboard/rooms` → `startActivity({ mainStageUrl, additionalData: { roomId } })` | `components/meet/side-panel.tsx` |
| 2.2 | Main stage: lee `roomId` del *starting state*, **no** vuelve a loguear | `app/meet/mainstage/page.tsx`, `components/meet/main-stage.tsx` |
| 2.3 | Canvas con `seq`, throttle 30-60 ev/s, `onChildAdded`, checkpoint cada 60 s | `components/meet/whiteboard-canvas.tsx` |
| 2.4 | Cliente del API + `robots`/`sitemap` | `web/lib/api.ts` |
| 2.5 | Descubribilidad: nota «abre la pizarra en Actividades → TutHoras» | `web/components/sessions/join-session.tsx` |
| 2.6 | Fallback fuera de Meet (sin `meet_sdk`) con mensaje accionable | `components/meet/main-stage.tsx` |

## Fase 3 — Prueba real

1. Deployment «TutHoras DEV» con *Deployment Protection* desactivada (o asumir producción).
2. Login con **cuenta limpia**: una sola interacción de Google y `auth.uid == User.ExternalSubject`.
3. **Prueba negativa**: cuenta ajena a la reserva → `PERMISSION_DENIED` en RTDB y 404 en el API.
4. Manual con 2 participantes: trazo cruzado, clear, reapertura del panel y **cierre brusco**.
5. Presupuesto RTDB: MB reales por sesión × 100 contra los 10 GB/mes gratis.

## Cierre

`verification.md` y `summary.md` → ADR-026 (RTDB + *rules* como autorización) y ADR-027 (sala ligada a
reserva, identidad por ID token, transporte fuera de Postgres) → `STACK.md` (`@googleworkspace/meet-addons`),
`SECRETS.md`, `deploy-runbook.md` → `.ai/` en orden → bump `web` → limpieza de filas de prueba.
