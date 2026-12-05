# Summary — Orden de sesiones, monedero del tutor y cards con borde

**Fecha:** 2026-12-04 · **Versión:** 0.27.0 · **Estado:** completado

## Qué se pidió

1. Que las sesiones aparezcan con la más próxima primero, las activas antes que las cerradas y
   las canceladas al final.
2. El monedero y las liquidaciones recibidas del tutor en una opción de menú propia.
3. Las cards de saldos con color **solo en el borde**.

## Qué se hizo

### Orden de sesiones
Nuevo `web/lib/session-order.ts` con `groupSessions(sessions, { role, now })`, usado por
`/tutor/sesiones` y `/estudiante/reservas`. Produce hasta cinco bloques ya ordenados y descarta los
vacíos:

1. **Esperando pago** — por vencimiento de la ventana de 60 min (`expiresAt` ASC).
2. **Por cerrar** (solo tutor) — confirmadas cuya hora pasó y siguen sin completar (`endAt` DESC).
3. **Próximas sesiones** — confirmadas futuras (`startAt` ASC): la más cercana arriba.
4. **Completadas / Sesiones anteriores** — histórico (`endAt` DESC).
5. **Canceladas y expiradas** — `Cancelled`, `Rejected`, `Expired` y `PendingPayment` caducadas,
   siempre al final.

Antes el tutor recibía `OrderByDescending(Slot.StartAt)` (la sesión **más lejana** arriba) y el
estudiante se ordenaba por `CreatedAt`; ninguno de los dos era una agenda legible. El orden vive
ahora en el cliente: el API y sus `OrderBy` no se tocaron.

Se centralizaron también las etiquetas y tonos de estado en `web/lib/reservation-status.ts`. El
tutor tenía un ternario inline que pintaba **todos** los badges en gris y mandaba `Rejected` al
`else` final; ahora ambos roles comparten el mismo mapa.

### Monedero del tutor
Nueva ruta **`/tutor/monedero`** con las tres métricas (pendiente de girar, ya girado, saldo) y la
sección «Liquidaciones recibidas» con su comprobante descargable, más una nota sobre la comisión.
Se reutilizan `fetchTutorEarnings` y `openPayoutComprobante(..., "tutor")` sin cambios de contrato.

`/tutor/sesiones` queda **solo con las sesiones**: perdió el estado de ganancias, las cards, la
sección de liquidaciones y la llamada extra al API; su header cambió la métrica `HeaderMetric` por
un enlace con el saldo que lleva al monedero. La ruta aparece en el subnav del tutor
(`Perfil · Disponibilidad · Sesiones · Monedero · Documentos`) y en el menú de usuario.

### Cards con borde
`EarningsCard` se extrajo a `web/components/tutor/earnings-card.tsx` y pasó de bloque relleno a
fondo neutro con **acento solo en el borde**: `border border-outline-variant border-l-4` con
`border-l-primary` / `border-l-success` / `border-l-on-surface-variant`, icono en badge tonal,
valor con `font-numeric` y sin sombra. La card de saldo del estudiante (`/estudiante/monedero`)
adoptó el mismo criterio.

## Archivos

**Nuevos**
- `web/lib/session-order.ts`
- `web/lib/reservation-status.ts`
- `web/components/tutor/earnings-card.tsx`
- `web/app/tutor/monedero/page.tsx`
- `docs/plans/2026-12-04-session-order-wallet/` (context, plan, verification, summary)

**Modificados**
- `web/app/tutor/sesiones/page.tsx`
- `web/app/estudiante/reservas/page.tsx`
- `web/app/estudiante/monedero/page.tsx`
- `web/components/tutor/profile/tutor-subnav.tsx`
- `web/components/auth/user-menu.tsx`
- `web/package.json` (0.26.1 → 0.27.0)
- `.ai/CURRENT_STATE.md`, `.ai/ACTIVE_MEMORY.md`, `.ai/version-changes.md`, `.ai/PROJECT_MAP.md`

## Resultado del gate

`npm run lint` → 0 errores (8 warnings previos) · `tsc --noEmit` → limpio · `npm run build` → OK,
26 rutas con `/tutor/monedero` estática. Sin cambios en `api/`, el gate backend no aplica.

## Deuda y seguimiento

- `groupSessions` no tiene tests unitarios: `web/` carece de runner; introducir Vitest requiere un
  ADR propio (el util ya acepta `now` inyectable para facilitarlo).
- Verificación manual pendiente con un tutor y un estudiante reales (orden de bloques, cifras del
  monedero y contraste del borde).
- Sigue fuera de alcance cancelar una sola sesión de un bloque (deuda de ADR-021).
