# Summary — Pizarra colaborativa dentro de Google Meet

**Periodo:** 2026-12-09 · **Versiones:** `web` 0.35.0 → 0.37.0 · **API:** sin bump
**ADRs:** [ADR-026](../../../.ai/ADR_LOG.md#adr-026) (RTDB + *rules* como autorización),
[ADR-027](../../../.ai/ADR_LOG.md#adr-027) (sala ligada a reserva, log fuera del transporte)

## Qué se entregó

| Fase | Estado | Resultado |
|---|---|---|
| 0 — Stub y desbloqueo del iframe | ✅ | `/meet/sidepanel` se carga dentro de Meet. CSP `frame-ancestors` **enforzada** solo en `/meet`; el resto del sitio conserva `X-Frame-Options: DENY`. Add-on instalado y visible: «Add-on cargado correctamente · SIDE_PANEL · 537291541236». |
| 1 — Backend | ✅ | `FirebaseRealtimeDatabaseClient` (JWT RS256 + REST, **sin NuGet nuevo**), `WhiteboardRoomService`, `WhiteboardController`, tabla `whiteboard_sessions` (`jsonb`), reglas de RTDB versionadas, `GET /api/whiteboard/diagnostics`. |
| 2 — Frontend | ✅ | `use-whiteboard` (transporte), `whiteboard-canvas`, `main-stage`, `side-panel`, pista de descubribilidad en la tarjeta de sesión. 38 rutas en build. |
| 3 — Prueba real con 2 participantes | ⏳ **pendiente** | Requiere dos cuentas en una reunión real. Guion en `verification.md`. |

**Tests:** `dotnet test` **501/501** (8 omitidos sin `AURALEARN_TEST_POSTGRES`) ·
`tsc` limpio · `npm run lint` 0 errores (8 warnings previos).

## Los 8 bugs que costó ponerla en pie

El patrón común: **asumir el comportamiento de la plataforma en vez de derivarlo del
estado observado**. Cada uno está en `verification.md` y en `.ai/TASK_PATTERNS.md`.

| # | Síntoma | Causa raíz |
|---|---|---|
| 1 | El plan original no era viable | `maxDuration` de 300 s en el contenedor de Vercel: un WebSocket no cabe → RTDB |
| 2 | `/meet` seguía con `X-Frame-Options` | `proxy.ts` no puede borrar cabeceras que fija `next.config.ts` (GOTCHA-070) |
| 3 | La regla `/meet/:path*` no aplicaba | path-to-regexp 8: hay que usar `"/meet"` + `"/meet/(.*)"` (GOTCHA-071) |
| 4 | El panel no listaba sesiones | `joinWindow` exige `meetLink`, y con Calendar deshabilitado siempre falta (GOTCHA-072) |
| 5 | 422 con reservas válidas | Se exigía identidad de Firebase a **ambos** participantes; los tutores del seed no tienen `UserId` (GOTCHA-073) |
| 6 | 503 con todo «bien» configurado | JWT con **un** scope; RTDB exige dos + claim `iat` (GOTCHA-074/075) |
| 7 | `The addon session has already been created` | `createAddonSession` dos veces; el SDK admite una por marco (GOTCHA-076) |
| 8 | 400 al abrir la sala | **Dos** causas: record posicional + `Guid` de STJ solo acepta `"D"` mientras el API emite `"N"` (GOTCHA-078 rev.2) |

El bug 8 es el más instructivo: la primera corrección añadió detalle al error sin
tocar la causa, y al escribir el test de regresión apareció la segunda causa —que
habría roto la apertura **desde el escenario principal en el deploy siguiente**—.
Los tests de controller y servicio no lo cubrían porque construían el DTO ya
materializado, saltándose el *model binding*.

## Decisiones que no se deben reabrir

- **RTDB, no SignalR** (`maxDuration`) **ni Firestore** (1 escritura/s por documento).
- **El transporte nunca toca Postgres.** El API escribe el *grant* al abrir y
  persiste el log al cerrar. Nada más.
- **`participants` es un mapa** `uid→true`, no un array: las reglas lo leen por clave.
- **El solicitante entra siempre** en el *grant*; el otro lado, solo si está vinculado.
- **Sin fase local**: el SDK exige `addOnOrigins` con `https` y Meet inyecta `meet_sdk`.

## Deuda y pendientes, por prioridad

1. **Purga de salas vencidas (riesgo operativo real).** Nada borra
   `whiteboard/{roomId}`. Con ~4 MB por hora de dibujo y 1 GB gratuito, son 2-3
   meses de uso normal antes de pagar almacenamiento. Debe purgar **solo** salas con
   `expiresAt` vencido — nunca al cerrar: reabrir una sala guardada debe conservar el
   lienzo, y `EnsureRoomAsync` vuelve a abrir el *grant* sin condición.
2. **Prueba con 2 participantes** (Fase 3): trazo cruzado, deshacer/limpiar,
   reapertura del panel y **cierre brusco** (recuperación desde el checkpoint).
3. **Presupuesto RTDB medido**: MB reales por sesión × 100 sesiones/mes contra el
   tramo gratuito de Blaze.
4. **La pista de descubribilidad depende de la ventana**: solo aparece con la
   reserva `Confirmed` dentro de los 15 min previos. Fuera de eso el usuario no ve
   que existe la pizarra. Si se quiere permanente, hay que decidir el copy para una
   sesión futura (sin prometer una sala que aún no abre).
5. **Desinstalación por cuenta**: no se puede revocar desde el servidor.

## Verificación ejecutada

```bash
cd api && dotnet build && dotnet test          # 0 errores · 501/501
cd web && npx tsc --noEmit && npm run lint     # limpio · 0 errores
cd firebase && node deploy-rules.mjs --dry-run # reglas activas == archivo
curl -sI https://tuthoras.study/meet/sidepanel | grep -iE 'x-frame|content-security'
```

Las reglas de RTDB **ya están desplegadas y verificadas** en producción (relectura
comparada con `database.rules.json`). La migración de `whiteboard_sessions` se aplica
con el job `migrate` del CI; `GET /api/whiteboard/diagnostics` ahora reporta
`persistence: "TABLE_MISSING"` si no llegó a aplicarse.
