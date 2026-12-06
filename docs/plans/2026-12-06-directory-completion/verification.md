# Verificación — Cierre funcional para usuarios reales

Fecha: 2026-12-06

## Gates

| Gate | Comando | Resultado |
|------|---------|-----------|
| Backend build | `cd api && dotnet build` | ✅ 0 errores, 0 warnings |
| Backend tests | `cd api && dotnet test` | ✅ **440/440** (428 previos + 12 de `AvailabilityWindow`) |
| Web tipos | `npx tsc --noEmit` | ✅ limpio |
| Web lint | `npm run lint` | ✅ 0 errores, 8 warnings previos |
| Web build | `npm run build` | ✅ 35 rutas (antes 32) |

## Verificación en runtime (API local, puerto 5101)

| Check | Resultado |
|-------|-----------|
| `GET /api/tutors?pageSize=50` | `totalCount: 14` |
| `GET /api/tutors?availability=Hoy` | `totalCount: 12` — discrimina |
| `GET /api/tutors?availability=Fines de semana` | `totalCount: 14` |
| `GET /api/tutors?pageSize=500` | ✅ **400** `'Page Size' debe ser menor o igual que '50'` |
| `GET /api/tutors?availability=Trampa` | ✅ **400** con los valores admitidos |

**Prueba de discriminación real** (no solo conteos distintos): el tutor excluido
por `availability=Hoy` es «Pablo Rojas Castillo», cuyo `nextSlotAt` es
`2026-12-08`, es decir, pasado mañana. El filtro hace lo que dice.

## Rutas nuevas en el build

```
○ /ayuda
○ /privacidad
○ /terminos
```

Y `/sitemap.xml` las incluye junto con los perfiles de tutor paginados de 50 en 50.

## Verificación pendiente (manual, requiere navegador)

1. Directorio con >12 tutores: botones Anterior/Siguiente y reset de página al
   cambiar filtros.
2. Network tab en `/tutores/[id]`: **una** petición a `/api/tutors/{id}`.
3. Footer del directorio y del CMS: los 3 enlaces legales resuelven 200.
