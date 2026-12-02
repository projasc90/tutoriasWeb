# Plan — Plataforma mono-moneda (₡ CRC) + SINPE Móvil como único método

## Fase 0 — Decisión documentada
1. `docs/plans/2026-12-01-mono-moneda-sinpe/{context,plan,verification,summary}.md`.
2. `ADR-014` en `.ai/ADR_LOG.md` (índice + sección).

## Fase 1 — Configuración única (`web/lib/payments.ts`)
| Símbolo | Uso |
|---------|-----|
| `PLATFORM_CURRENCY = "CRC"` | Moneda única de la plataforma |
| `ENABLED_PAYMENT_METHODS = ["sinpe"]` + `PaymentMethod` | Métodos activos (el checkout los refleja) |
| `CRC_PER_USD`, `crcToUsdReference(priceCrc)` | Solo para el payload del contrato `1..100`; nunca se renderiza |

Reemplaza las 4 derivaciones locales con `/ 520` en `profile-form.tsx`,
`step-subjects.tsx`, `step-review.tsx` y `onboarding-wizard.tsx`.

## Fase 2 — Header sin toggle
1. Eliminar `CurrencyToggle` y su render en `SiteHeader`.
2. Eliminar exports sin consumidores (`IconBadge`, `MiniTrustBadge`, `StarGlyph`) y `IconBadgeProps`.
3. Renombrar el archivo a `web/components/landing/site-header.tsx` y actualizar los 13 imports.

## Fase 3 — Checkout con SINPE Móvil como único método
1. `payment-method-card.tsx`: fuera `type Tab`, el selector y los bloques `card`/`iban`;
   la tarjeta SINPE queda siempre visible, con el título «SINPE Móvil».
2. Docblock de `app/checkout/[id]/page.tsx`: «único método: SINPE Móvil».

## Fase 4 — Quitar montos en dólares de la UI

| Archivo | Cambio |
|---------|--------|
| `app/tutores/page.tsx` | fuera `/ hora (~${tutor.priceUsd})` |
| `components/landing/mentors.tsx` | fuera `/ hora (~${tutor.priceUsd})` |
| `components/admin/application-card.tsx` | fuera `(~${application.priceUsd})` |
| `components/tutor/subject-cards.tsx` | fuera prop `priceUsd` y «(~$X USD por hora)» |
| `components/tutor/booking-engine.tsx` | fuera prop `priceUsd`; métodos aceptados = SINPE Móvil |
| `components/checkout/order-summary.tsx` | fuera prop `priceUsd` y «Tipo de cambio ref» |
| `components/tutor/profile/profile-form.tsx` | fuera el hint «≈ $X USD» (usa el helper) |
| `components/onboarding/step-subjects.tsx` | fuera el hint «≈ $X USD» (usa el helper) |
| `components/onboarding/step-review.tsx` | fuera «(≈ $X)» de la fila Tarifa |
| `app/tutores/[id]/page.tsx` | fuera los 2 props `priceUsd` |
| `app/checkout/[id]/page.tsx` | fuera el prop `priceUsd` de `OrderSummary` |
| `app/layout.tsx` | comentario «(₡/$)» → «(₡)» |

## Fase 5 — Copy solo colones
`rigor.tsx`, `steps.tsx`, `footer.tsx`, `tutor-cta.tsx`, `app/postular/page.tsx`,
`availability/save-action-bar.tsx`, `availability/availability-chrome.tsx`.

## Fase 6 — Docs y skills
`README.md`, `Instrucciones.md`, `.ai/CONTEXT_INDEX.md`,
`.github/skills/sinpe-payments/SKILL.md`, `.ai/PROJECT_MAP.md`.

## Estado de ejecución — ✅ COMPLETADO (2026-12-01, 0.18.0)

| Fase | Estado |
|------|--------|
| 0 — ADR-014 + artefactos del plan | ✅ |
| 1 — `web/lib/payments.ts` | ✅ |
| 2 — Header sin toggle (13 imports) | ✅ |
| 3 — Checkout con SINPE como único método | ✅ |
| 4 — Sin `priceUsd` en la UI | ✅ |
| 5 — Copy solo colones | ✅ |
| 6 — Docs y skills | ✅ |
| 7 — Gates y cierre | ✅ lint 0 errores · tsc limpio · build OK · bump 0.18.0 |

Evidencia en [verification.md](./verification.md); alcance y deuda en [summary.md](./summary.md).

## Fase 7 — Verificación y cierre
1. `cd web && npm run lint && npx tsc --noEmit`.
2. `npm run build` (riesgo medio: se renombra un componente con 13 imports).
3. Bump `0.17.0` → `0.18.0`; `.ai/` (CURRENT_STATE → ACTIVE_MEMORY → version-changes).

## Criterios de aceptación
- [ ] Ningún componente renderiza `USD`, `$` ni «tipo de cambio».
- [ ] Checkout con un único método visible (SINPE Móvil); sin tabs ni IBAN.
- [ ] Header sin control de moneda.
- [ ] `/postular` y el perfil siguen enviando `priceUsd` válido (`1..100`).
- [ ] `lint` 0 errores nuevos · `tsc --noEmit` limpio · `build` OK.
