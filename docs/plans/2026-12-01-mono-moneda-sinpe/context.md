# Contexto — Plataforma mono-moneda (₡ CRC) con SINPE Móvil como único método de pago

**Fecha:** 2026-12-01 · **Versión:** 0.18.0 · **ADR:** ADR-014

## Solicitud

> «Se debe configurar solo para colones, y solo SINPE Móvil por el momento».

## Decisión de alcance (confirmada con el usuario)

**Frontend only.** No se toca ningún DTO, servicio, entidad ni migración del API. La
columna `tutors.price_usd` permanece en la base de datos y `PriceUsd` sigue en el
contrato JSON del backend.

## Estado encontrado

| Superficie | Situación previa |
|------------|------------------|
| Header | `CurrencyToggle` en `components/landing/currency-toggle.tsx`: dos botones `CRC ₡` / `USD $` con `aria-pressed` **fijo** y sin estado — no convierte nada, es decorativo |
| Precios | `Tutor.PriceUsd` en el DTO; el frontend derivaba `Math.round(priceCrc / 520)` en 4 archivos y renderizaba `~$X USD` en 9 componentes |
| Checkout | `payment-method-card.tsx` con 3 tabs: SINPE Móvil / Tarjeta / IBAN; los dos últimos solo mostraban «próximamente» |
| Copy | Landing (`rigor`, `steps`, `footer`, `tutor-cta`), `/postular` y el chrome del tutor prometían «tarjeta internacional», «IBAN» y «USD» |
| Config | No existía ninguna constante de moneda ni de métodos de pago; la tasa `520` estaba duplicada |

## Restricciones detectadas

1. **El backend exige `PriceUsd`.** `SubmitTutorApplicationRequest` y
   `UpdateTutorProfileRequest` lo validan con `InclusiveBetween(1, 100)`
   (`TutorApplicationService.cs:25`, `TutorProfileService.cs:24`). Dejar de enviarlo
   —o enviar `0`— hace que `/postular` y el guardado de perfil respondan **400**.
   Como el contrato queda intacto, el wizard y el perfil deben **seguir enviando** un
   valor válido, aunque no se muestre en ninguna parte.
2. **Sin estado compartido de moneda.** El toggle no estaba conectado a nada: no hay
   conversión real que retirar, solo UI y textos.
3. **`currency-toggle.tsx` es en realidad el header.** El nombre del archivo es
   engañoso: exporta `SiteHeader` y lo importan 13 rutas de `web/app`.

## Decisiones

| # | Decisión | Motivo |
|---|----------|--------|
| 1 | Moneda única `CRC` y métodos activos `["sinpe"]` en un módulo compartido (`web/lib/payments.ts`) | Una sola fuente de verdad; evita que reaparezca un `÷520` disperso |
| 2 | El helper `crcToUsdReference()` existe **solo** para cumplir el contrato `1..100` y nunca se renderiza | El backend no cambia, pero los dólares desaparecen de la UI |
| 3 | `currency-toggle.tsx` → `site-header.tsx` | El nombre antiguo describía un control que ya no existe |
| 4 | El checkout pierde las tabs: una sola tarjeta SINPE Móvil | Un único método activo no necesita selector |
| 5 | `Sinpe:ReceptorPhone` se queda en `appsettings.Development.json` | Ya lo resuelve el backend; fuera de alcance |

## Fuera de alcance (explícito)

- `PriceUsd` en `Tutor`, DTOs, servicios, tests y columna `price_usd`.
- Migraciones EF.
- Pasarela de tarjeta o cuentas IBAN reales.
