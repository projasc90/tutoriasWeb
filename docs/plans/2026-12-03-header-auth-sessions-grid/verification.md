# Verification — Header con sesión + rejilla de sesiones

**Fecha:** 2026-12-03 · **Versión:** 0.22.0

## Comandos ejecutados

| Gate | Comando | Resultado |
|------|---------|-----------|
| Backend build | `cd api && dotnet build` | ✅ **0 advertencias, 0 errores** |
| Backend tests | `cd api && dotnet test` | ✅ **294/294** (9 nuevos) |
| Frontend lint | `cd web && npm run lint` | ✅ **0 errores**, 8 warnings preexistentes |
| Frontend tipos | `cd web && npx tsc --noEmit` | ✅ sin salida |
| Frontend build | `cd web && npm run build` | ✅ **23 rutas** |
| Seed landing | `node web/scripts/export-landing-defaults.mjs` | ✅ `ctaLabel` = 0 apariciones |

> Nota de entorno: `dotnet build/test` requiere ejecutarse fuera del sandbox de la terminal porque NuGet crea un mutex en `/tmp/.dotnet/shm` (EPERM en sandbox) y `DOTNET_CLI_HOME` debe apuntar a `api/cli-home`.

## Tests nuevos

### `FirebaseIdTokenValidatorTests` (5 casos)
1. `Token_con_picture_expone_la_foto_en_la_identidad`
2. `Token_sin_picture_deja_la_foto_en_null`
3. `Picture_con_esquema_no_http_se_descarta` (Theory: `javascript:`, `data:`, ruta relativa, espacios)
4. `Picture_demasiado_larga_se_descarta`

### `AuthServiceTests` (4 casos)
1. Alta con Google persiste `PhotoUrl` (aserción añadida al caso existente).
2. `LoginWithGoogle_WithNewIdentity_ReturnsThePhotoInTheResponse`
3. `LoginWithGoogle_WithRotatedPhoto_UpdatesTheStoredPhoto`
4. `LoginWithGoogle_WithoutPhotoClaim_KeepsTheStoredPhoto`

Y un caso existente se ajustó: `LoginWithGoogle_WithLinkedSubject_ReusesAccountWithoutCreatingAnother` ahora verifica la sincronización de la foto (una escritura, no dos).

## Migración

`20261204021950_AddUserPhotoUrl` — el scaffolder generó **24 bloques `UpdateData`** sobre `tutors.subjects` (drift conocido, ADR-012); se eliminaron. Queda solo:

```sql
ALTER TABLE users ADD COLUMN photo_url character varying(500) NULL;
```

`Down()` inverso + bloque `// ROLLBACK MANUAL` con SQL y limpieza de `__EFMigrationsHistory`.

## Verificaciones manuales realizadas

- `grep -c ctaLabel` sobre el seed generado → `0`.
- `npx tsc --noEmit` limpio tras añadir `photoUrl` opcional a `AuthResponse` (las sesiones antiguas en `localStorage` no rompen).
- ESLint detectó `react-hooks/set-state-in-effect` en el primer diseño del menú (cierre por ruta con efecto) y se corrigió modelando el estado como «abierto en esta ruta».

## No verificado (pendiente manual del usuario)

| Pendiente | Motivo |
|-----------|--------|
| Smoke E2E con popup real de Google | Requiere `NEXT_PUBLIC_FIREBASE_*` y dominio autorizado en Firebase Console |
| Aplicar la migración a la BD (local y Neon) | Requiere base de datos accesible: `dotnet ef database update` |
| Verificación visual a 390/768/1440 px | Requiere `npm run dev` con el API levantado |
| `GET /api/landing` con una fila antigua que contiene `ctaLabel` | Requiere BD con la fila guardada |

## Riesgos residuales

- `/admin/pagos` a 3 columnas (`xl`) con 4 metadatos + 2 botones: si en pantallas de ~1280 px se ve comprimido, bajar a `xl:grid-cols-2` solo en esa página.
- El avatar del tutor se refresca al remontar el header (navegación), no en el instante en que sube la foto en la misma página.
