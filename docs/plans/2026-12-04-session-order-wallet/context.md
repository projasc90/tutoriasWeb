# Contexto — Orden de sesiones, monedero del tutor y cards con borde

**Fecha:** 2026-12-04 · **Versión:** 0.27.0

## Petición

1. En las listas de sesiones debe aparecer primero la sesión más próxima; las activas antes que las cerradas, y las canceladas al final.
2. El monedero y las liquidaciones recibidas del tutor, en una opción de menú propia.
3. Las cards de saldos, con color solo en el borde (sin relleno).

## Decisiones del usuario

| Tema | Decisión |
|------|----------|
| Alcance del orden | Tutor **y** estudiante |
| Criterio | `PendingPayment` primero (urgencia de 60 min) → próximas ASC → pasadas DESC → canceladas/rechazadas/expiradas al final |
| Confirmadas ya vencidas | Para el tutor, arriba en un bloque «Por cerrar» (son accionables) |
| Página nueva | `/tutor/monedero` con monedero + liquidaciones; se quita de `/tutor/sesiones` |
| Header de sesiones | La métrica «Monedero» pasa a ser un enlace a la página nueva |
| Cards | Ambas (tutor y estudiante): fondo neutro + borde de color |
| Implementación | Orden en el **cliente** con util compartido, sin cambios en el API |
| Detalle del giro | Solo listado + comprobante (sin endpoint nuevo) |

## Estado de partida (verificado en código)

- `ReservationRepository.GetByStudentAsync` → `OrderByDescending(r => r.CreatedAt)`.
- `ReservationRepository.GetByTutorUserAsync` → `OrderByDescending(r => r.Slot.StartAt)` : la sesión **más lejana** primero.
- Ningún orden ni agrupación en el cliente (`web/app`, `web/hooks`, `web/lib`).
- Estados: `PendingPayment=1`, `Confirmed=2`, `Rejected=3`, `Expired=4`, `Cancelled=5`, `Completed=6`.
- Monedero y liquidaciones incrustados en `/tutor/sesiones` (`EarningsCard` local + sección «Liquidaciones recibidas»).
- Cards rellenas: `bg-primary`, `bg-success`, `bg-inverse-surface` con texto `on-*`.
- Mapas de estado duplicados: estudiante `STATUS_LABEL`/`STATUS_TONE` tipados; tutor un ternario inline donde todo caía en gris y `Rejected` caía en el `else`.
- No existe runner de tests en `web/`: el gate es lint + tsc + build.

## Restricciones aplicadas

- `frontend.instructions.md`: tokens MD3 solo, `MaterialIcon`, sin librerías nuevas, gate obligatorio.
- Los `OrderBy` del repositorio se conservan (no se rompe ningún contrato ni test del backend).
