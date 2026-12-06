# Contexto — Cierre de configuración (api + web + app + infra)

**Fecha:** 2026-12-06 · **ADR:** 024 · **web:** 0.29.0 → 0.30.0 · **app:** 0.1.0 → 0.1.1

## Problema

El producto funcionaba, pero la **configuración** estaba dispersa y en varios
puntos fallaba en silencio. Una auditoría de los tres proyectos y de la
infraestructura encontró:

| Hallazgo | Efecto real |
|----------|-------------|
| `CreateFileStorage` caía a `LocalFileStorage` si faltaba `BLOB_READ_WRITE_TOKEN` | En producción los comprobantes se escribían en disco efímero y desaparecían al reciclar la instancia |
| `Sinpe:ReceptorPhone ?? "88888888"` | Un despliegue sin la variable publicaba un número de pago de prueba a los estudiantes |
| `Cors__Origins` vacía → solo warning | La API arrancaba «sana» y el navegador bloqueaba todo |
| Sin rate limiting en `/api/auth/*` | Fuerza bruta y registro masivo automatizables |
| Sin exception handler global | 500 con body vacío, sin forma de correlacionar con el log |
| 2 endpoints multipart sin `[RequestSizeLimit]` | Kestrel bufferizaba el cuerpo completo antes de validar 5 MB |
| `NEXT_PUBLIC_API_URL ?? "http://localhost:5037"` en 5 archivos | Un deploy sin la variable mostraba «No se pudo conectar con el servidor» |
| `metadataBase: new URL("https://auralearn.cr")` | Canonical y OG apuntaban a un dominio que no existe |
| `next.config.ts` vacío, sin `robots`/`sitemap`/`manifest`/`error.tsx` | SEO y previews en redes degradados; sin cabeceras de seguridad |
| `.ai/STACK.md`, `README.md`, `Instrucciones.md` mencionaban Railway/VPS | Documentación de infraestructura falsa |

## Restricciones de negocio

- El contrato de error del API es `{ error }`: cambiarlo a `ProblemDetails` rompería `web/lib/api.ts` y la app Flutter.
- No añadir librerías sin ADR: rate limiting, forwarded headers, health writer y logging JSON vienen del framework.
- La sesión vive en `localStorage`, así que `proxy.ts` no puede leer el JWT (queda como deuda).
- La postura elegida es **fail-fast**: es preferible no arrancar a aceptar pagos a un número falso.

## Fuera de alcance

- Migrar el JWT a cookie `httpOnly` + `proxy.ts`.
- Sentry / OpenTelemetry (requieren ADR de librería).
- PWA/service worker, E2E Playwright, IaC Bicep/Terraform.
- Firma de release Android y publicación en tiendas.
