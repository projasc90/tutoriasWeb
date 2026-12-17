---
plan: 2026-12-16-checkout-instituciones-minimo
status: completed
---

# Verificación

## Automática

| Gate | Comando | Resultado |
|---|---|---|
| Backend build | `cd api && dotnet build` | Compilación correcta |
| Backend tests | `dotnet test` | **606 superados**, 10 omitidos, 0 errores |
| Migración | `dotnet ef database update` | `institutions text[]` creada, backfill desde `university`, índice y columna eliminados |
| Web lint | `cd web && npm run lint` | 0 errores (8 warnings preexistentes) |
| Web type-check | `npm run type-check` | `next typegen` + `tsc --noEmit` limpio |
| Web build | `NEXT_PUBLIC_API_URL=https://api.tuthoras.test … npm run build` | OK |
| Flutter | `flutter analyze` + `flutter test` | Sin issues · **49 tests** |

## Smoke API local (`:5099`)

- `GET /api/catalogs` → `priceMinCrc: 7000`.
- Tutor semilla con `institutions = {UCR, TEC}`: `GET /api/tutors?institution=TEC` y
  `?institution=UCR` lo devuelven en ambos casos (6 resultados en cada uno); datos de prueba
  revertidos.

## Manual (pendiente en navegador)

- Checkout: etiqueta «Número de teléfono de quien envía» y envío con el número de comprobante vacío.
- `/tutor/perfil` y `/postular`: seleccionar 3 centros, intentar 6 (bloqueado) y guardar.
- `/admin/usuarios` → editar tutor con instituciones separadas por coma y tarifa mínima ₡7.000.
- `/tutores`: texto del filtro y rango de precio inicial en ₡7.000.
