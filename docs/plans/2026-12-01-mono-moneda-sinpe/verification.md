# Verificación — Plataforma mono-moneda (₡ CRC) + SINPE Móvil único

**Fecha:** 2026-12-01 · **Versión:** 0.18.0

## Testing gate (obligatorio, `.ai/PROTOCOLS.md` §1)

| Comando | Resultado |
|---------|-----------|
| `cd web && npm run lint` | **0 errores**, 9 warnings preexistentes (`zonaLabel`, `state`, `ProfilePhotoCard`, `forwardRef`, `saving`, `saved`, `dirty`, 2× `no-page-custom-font`). **Desaparecieron** los de `currency-toggle.tsx` |
| `cd web && npx tsc --noEmit` | Limpio (exit 0) |
| `cd web && npm run build` | OK — 22 rutas compiladas (`/`, `/tutores`, `/tutores/[id]`, `/checkout/[id]`, paneles admin/tutor/estudiante, `/postular`…) |

Backend no se toca: `dotnet build`/`dotnet test` no aplican a este cambio.

## Verificación funcional

### 1. Contrato del backend intacto
`crcToUsdReference(priceCrc)` acota el entero a `1..100`, el mismo rango que validan
`TutorApplicationService.cs:25` y `TutorProfileService.cs:24`:

| `priceCrc` | `priceUsd` enviado | ¿Válido? |
|-----------|--------------------|----------|
| 0 | 0 | no se envía: el formulario valida antes |
| 1.000 | 2 | ✅ |
| 14.500 | 28 | ✅ |
| 50.000 (máximo del formulario) | 96 | ✅ |
| 60.000 | 100 (acotado) | ✅ |

Como el formulario limita `priceCrc` a **1000–50000**, el valor derivado cae siempre en
**2–96**: la validación `InclusiveBetween(1, 100)` no puede fallar por esta vía.

### 2. Sin superficie de dólares
```
grep -rn "priceUsd\|USD" --include="*.tsx" --include="*.ts" web/app web/components
```
Solo devuelve las **dos** líneas del payload del contrato
(`profile-form.tsx:116`, `onboarding-wizard.tsx:114`). Ningún render, ningún `~$`.

### 3. Sin tarjeta ni IBAN en la UI
```
grep -rn "IBAN\|Tarjeta Internacional\|Visa / Mastercard" --include="*.tsx" web/app web/components
```
Sin resultados. Los tabs de `PaymentMethodCard` y sus bloques «próximamente» ya no existen.

### 4. Integridad JSX del componente reescrito
`payment-method-card.tsx` → 14 `<div>` / 14 `</div>`, 1 `<section>` / 1 `</section>`;
`tsc` y `build` lo confirman.

### 5. Referencias colgando
```
grep -rn "CurrencyToggle\|IconBadge\|MiniTrustBadge\|StarGlyph" web/app web/components web/lib
```
Sin resultados (los 3 exports muertos se eliminaron, no se dejaron huérfanos).
`grep -rn "landing/currency-toggle"` → 0; `grep -rn "landing/site-header"` → 13.

## Riesgos residuales

| Riesgo | Estado |
|--------|--------|
| `PriceUsd` viaja en el JSON sin consumidor visible | **Deuda explícita documentada** en ADR-014 y en `version-changes.md` |
| Columna `tutors.price_usd` en BD | Intacta por decisión de alcance (sin migración) |
| El usuario que esperaba "solo colones" en el backend | El API sigue exponiendo `priceUsd`; el cambio es de producto visible, no de contrato |
| `Sinpe:ReceptorPhone` | Sin cambios: lo resuelve `appsettings.Development.json` |

## Notas de validación

- El trabajo quedó a medias por una reactivación de plan mode a mitad de la Fase 3; al
  retomar, el defecto real era **un solo import faltante** (`PAYMENT_METHOD_LABELS`), no un
  JSX desbalanceado (verificado con conteo de etiquetas antes de reescribir).
