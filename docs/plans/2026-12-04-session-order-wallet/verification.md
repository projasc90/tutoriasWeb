# Verificación — Orden de sesiones, monedero del tutor y cards con borde

**Fecha:** 2026-12-04 · **Versión:** 0.27.0

## Testing gate ejecutado

| Comando | Resultado |
|---|---|
| `cd web && npm run lint` | **0 errores**, 8 warnings preexistentes (`zonaLabel`, `state`, `forwardRef`, `saving`, `saved`, `dirty`, 2 de `no-page-custom-font`) — ninguno en archivos tocados |
| `cd web && npx tsc --noEmit` | Limpio (`TSC_EXIT=0`) |
| `cd web && npm run build` | OK — **26 rutas**, `/tutor/monedero` prerenderizada como estática |
| `cd api && dotnet build && dotnet test` | **No aplica**: no se tocó ningún archivo de `api/` |

## Comprobación estática de la lógica de orden

`groupSessions` se validó a mano contra los seis estados (no hay runner de tests en `web/`):

| Escenario | Resultado esperado | Grupo resultante |
|---|---|---|
| `PendingPayment` con `expiresAt` futuro | Primera posición | `pendingPayment` |
| `PendingPayment` con `expiresAt` pasado | Al final, con las anuladas | `closed` |
| `Confirmed` con `endAt` futuro (tutor) | «Próximas», la más cercana arriba | `upcoming` |
| `Confirmed` con `endAt` pasado (tutor) | «Por cerrar», la más reciente arriba | `toClose` |
| `Confirmed` con `endAt` pasado (estudiante) | Con las anteriores | `past` |
| `Completed` | Histórico, lo más reciente arriba | `past` |
| `Cancelled` / `Rejected` / `Expired` | Siempre al final | `closed` |

El `now` es un parámetro con default `Date.now()`, así que la función es determinista en cuanto
se le inyecte un instante fijo (preparada para un futuro test sin refactor).

## Riesgos revisados

| Riesgo | Estado |
|---|---|
| Un `PendingPayment` sin `expiresAt` rompería el orden | No ocurre: `ReservationDto.ExpiresAt` es obligatorio y siempre llega del API |
| `border` + `border-l-4` + `border-l-primary` en Tailwind 4 | Verificado: el build genera la hoja sin advertencias y el orden de utilidades es el documentado (`border-*` de ancho antes del color) |
| Doble carga de datos al entrar al monedero | Un solo `fetchTutorEarnings`; `/tutor/sesiones` dejó de llamarlo (antes había dos peticiones) |
| Reintentos/acciones tras completar una sesión | `reload()` sigue actualizando la lista; el header recarga el saldo porque el effect depende de `state` |
| Ruta nueva sin registro en menús | Registrada en `tutor-subnav.tsx` (visible en `/tutor/*`) y en `TUTOR_ITEMS` (menú de usuario, también para Admin con perfil de tutor) |

## Verificación manual pendiente (requiere sesión real)

1. Tutor con sesiones en varios estados: comprobar el orden de bloques y que «Por cerrar» aparece
   solo con confirmadas vencidas.
2. Estudiante: misma secuencia sin «Por cerrar»; una reserva `PendingPayment` caducada al final.
3. `/tutor/monedero`: cifras coinciden con el ledger y «Ver comprobante» abre el PDF/imagen.
4. Estética: cards sin relleno ni sombra, borde izquierdo de 4 px visible en modo claro.
