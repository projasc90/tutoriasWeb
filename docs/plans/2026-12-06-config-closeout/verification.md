# Verificación — Cierre de configuración

Fecha: 2026-12-06

## Gates automáticos

| Gate | Comando | Resultado |
|------|---------|-----------|
| Backend: build | `cd api && dotnet build` | ✅ 0 errores, 0 warnings |
| Backend: tests | `cd api && dotnet test` | ✅ **428/428** (420 previos + 7 de `SinpeSettings` + 1 heredado) |
| Web: lint | `cd web && npm run lint` | ✅ 0 errores, 8 warnings previos |
| Web: tipos | `cd web && npx tsc --noEmit` | ✅ limpio |
| Web: build | `cd web && npm run build` | ✅ 32 rutas |
| Web: env check | `cd web && npm run env:check` | ✅ falla con localhost, pasa con `--allow-local` |
| App: formato | `cd app && dart format --set-exit-if-changed lib test` | ✅ 62 archivos, 0 cambios |
| App: analyze | `cd app && flutter analyze` | ✅ no issues |
| App: tests | `cd app && flutter test` | ✅ 49/49 |

## Verificación manual del fail-fast (ARNSETCORE_ENVIRONMENT=Production)

| Escenario | Comando | Resultado |
|-----------|---------|-----------|
| Sin `BLOB_READ_WRITE_TOKEN` ni `BLOB_STORE_ID` | `dotnet run --no-launch-profile` | ✅ `InvalidOperationException` con el mensaje accionable |
| Con Blob pero sin `Sinpe__ReceptorPhone` | idem | ✅ `InvalidOperationException` de `SinpeSettings` |
| Con Blob y SINPE pero sin `Cors__Origins` | idem | ✅ `InvalidOperationException` de CORS |
| Sin `Jwt__Key` | idem | ✅ (comportamiento previo, `JwtSettings`) |

## Verificación en runtime (Development, puerto 5100)

| Check | Resultado |
|-------|-----------|
| `GET /health` | ✅ `{"status":"Healthy","requestId":"…","checks":[{"name":"database","status":"Healthy"}]}` |
| `GET /health/live` | ✅ `{"status":"Healthy","checks":[]}` (no toca la BD) |
| `X-Request-Id` en respuesta | ✅ presente |
| `X-Request-Id` del cliente respetado | ✅ `prueba-cliente-123` devuelto tal cual y reflejado en el body de health |
| `X-Content-Type-Options: nosniff` | ✅ |
| `Referrer-Policy: no-referrer` | ✅ |
| Rate limiting `/api/auth/login` | ✅ 10 × 401, luego **429 `{"error":"RATE_LIMITED"}`** |

## Verificación del SEO (build)

Rutas presentes en el build:

```
○ /robots.txt
○ /sitemap.xml          1h      1y
○ /manifest.webmanifest
○ /icon
○ /apple-icon
○ /opengraph-image
```

- `metadataBase` resuelto desde `NEXT_PUBLIC_SITE_URL`.
- `/tutores` y `/tutores/[id]` son server components con `metadata` /
  `generateMetadata`; `[id]` responde `notFound()` si el tutor no existe.

## Pendiente de verificación manual (requiere despliegue real)

1. Ejecutar `scripts/smoke.sh` con `SMOKE_API_URL` / `SMOKE_WEB_URL`.
2. Comprobar `Content-Security-Policy-Report-Only` con Firebase Auth y Blob en
   un preview (buscar violaciones antes de pasar a la política estricta).
3. Verificar `Authorized domains` de Firebase con los dominios de preview.
4. Ejecutar el job `migrate` contra Neon.
5. Probar una restauración PITR de Neon.
