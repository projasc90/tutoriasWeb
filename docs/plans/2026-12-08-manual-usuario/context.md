# Context — Manual de usuario TutHoras (capturas + PDF)

**Fecha:** 2026-12-08 · **Tipo:** documentación (riesgo bajo, alcance amplio)

## Objetivo

Producir un manual de usuario de la **web publicada** (`https://tuthoras.study`) en
castellano, con capturas reales de cada flujo, y un PDF listo para compartir.

## Alcance

- **Incluye:** todas las rutas de `web/app/**/page.tsx` útiles a un usuario final o
  administrador (público, estudiante, tutor y admin), capturadas en desktop a página
  completa.
- **Excluye:** la app Flutter (`app/`), el portal (`portal/`), documentación de
  operación/despliegue (`docs/ops/`) y capturas móviles.

## Restricciones reales del repo (verificadas)

| Hecho | Consecuencia |
|-------|--------------|
| No hay `middleware.ts`: los guards son `useEffect` por página | Sin sesión válida, `/admin/*` renderiza "Acceso restringido" y `/estudiante/*`,`/tutor/*` redirigen a `/login` |
| Sesión en `localStorage["auralearn.auth"]` (`web/lib/api.ts`), **sin cookies** | Basta un perfil persistente de Chrome; `storageState` no aporta nada extra |
| **Único** proveedor de identidad: Google (Firebase popup) y **sin bypass de dev** | El login no se puede automatizar: el script pausa y el usuario entra con cada cuenta |
| Playwright/Puppeteer **no** están instalados | Se crea un paquete aislado en `docs/manual/` para no tocar `web/package.json` |
| No existe tooling PDF | `marked` + `page.pdf()` en el mismo paquete |
| `.gitignore` no ignora `docs/manual/` ni `*.pdf` | El manual (md + PNG + scripts + PDF) se versiona completo |
| Root `.gitignore` ignora `**/build/`, `**/dist/`, `**/node_modules/` | El paquete usará `.auth/` y salidas en `imagenes/`, nunca `build/` |

## Decisiones cerradas

1. **Base URL:** producción (`https://tuthoras.study`), configurable con `--base`.
2. **Sesión:** perfil persistente `chromium.launchPersistentContext` en
   `.auth/<grupo>` + pausa interactiva para que el usuario entre con Google.
3. **Capturas:** `screenshot({ fullPage: true })` a 1440×900. Las secciones de la
   portada (anclas `#buscador`, `#como-funciona`, …) se capturan por viewport tras
   `scrollIntoView`, porque a página completa quedarían enterradas en una sola imagen.
4. **PII:** `scripts/lib/redact.mjs` difumina correos, teléfonos y cédulas antes de
   guardar la imagen en `/admin/usuarios`, `/admin/pagos` y `/admin/liquidaciones`.
5. **PDF:** `marked` → HTML autocontenido (imágenes en base64 recomprimidas con
   `sharp`) → `page.pdf({ format: "A4", printBackground: true })`.
6. **Copy:** derivado de `web/app/ayuda/page.tsx`, `web/lib/landing/landing-defaults.json`,
   `.ai/GLOSSARY.md`, `web/app/terminos/page.tsx` y `web/app/privacidad/page.tsx`.
   No se prometen reglas que el backend no implemente.

## Riesgos y mitigaciones

| Riesgo | Mitigación |
|--------|-----------|
| Google bloquea el navegador automatizado | `channel: "chrome"` (Chrome real) + perfil persistente + login manual |
| `/tutores/[id]` y `/checkout/[id]` son dinámicos | Se descubren en vivo desde el DOM; si no hay datos el paso se salta y queda en `imagenes/MISSING.md` |
| PDF de decenas de MB | Recompresión a JPEG 1100 px dentro del PDF (los PNG de origen se conservan) |
| Capturas con datos de terceros | Redacción + revisión visual antes de cerrar |
| Planes del checkout (Confirmado/Expirado/…) dependen de datos reales | Se capturan solo los estados alcanzables sin crear datos en producción |

## Dudas cerradas con el usuario

- Alcance: **todas** las rutas, incluido `/admin`.
- Login: el agente avisa y el usuario entra a cada cuenta.
- PII: redactar.
- Ubicación: `docs/manual/` versionado completo.
- Capturas: solo desktop full-page.
