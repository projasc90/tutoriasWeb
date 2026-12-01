# Verificación — Renombre visual a TutHoras

**Fecha:** 2026-12-01 · **Versión:** 0.15.0

## 1. Testing gate

```bash
cd web && npm run lint && npx tsc --noEmit
```

- `npm run lint` → **0 errores**, 10 warnings preexistentes (unused vars en `tutor/perfil`, `currency-toggle`, `material-icon`, `profile-form`). Ninguno introducido por este cambio.
- `npx tsc --noEmit` → **sin salida** (limpio).

## 2. Build de producción

```bash
cd web && npm run build
```

Compilación correcta, **22 rutas** generadas (sin cambios de estructura respecto de 0.14.2).

## 3. Verificación del HTML generado

| Comprobación | Resultado |
|---|---|
| `<title>` de `/` | `TutHoras — Tutorías universitarias verificadas` ✅ |
| `<title>` de `/postular` | `Postular como Docente — TutHoras` ✅ |
| `og:title` de `/` | `TutHoras — Plataforma de Tutorías Universitarias de Alto Rigor` ✅ |
| Monogramas en `/` (header + footer) | 2 × `T` ✅ |
| Monograma en `/login` | `T` ✅ |
| Monograma en `/registro` | `T` ✅ |
| `AuraLearn` en `/`, `/login`, `/postular` | **0** ocurrencias ✅ |

## 4. Marca residual en el código

```bash
grep -rn "AuraLearn\|auralearn" web/app web/components web/lib
```

Solo quedan los **6 casos intencionales**:

| Archivo | Referencia | Motivo |
|---|---|---|
| `app/layout.tsx:26` | `metadataBase: https://auralearn.cr` | Dominio sin definir (decisión del usuario) |
| `lib/api.ts:4` | `AuraLearn.Application/Dto/TutorDto.cs` | Namespace del backend |
| `lib/api.ts:134` | `AUTH_STORAGE_KEY = "auralearn.auth"` | Evita logout masivo |
| `lib/types/tutor.ts:4` | `AuraLearn.Application/Dto/TutorDto.cs` | Namespace del backend |
| `lib/types/tutor-application.ts:5` | `AuraLearn.Application/Dto/TutorApplicationDto.cs` | Namespace del backend |
| `lib/types/tutor-profile.ts:5` | `AuraLearn.Application/Dto/TutorProfileDto.cs` | Namespace del backend |

## 5. Comportamiento preservado

- Sin cambios en rutas, slugs, contratos de API, tipos ni claves de almacenamiento.
- `AUTH_STORAGE_KEY` intacta → las sesiones activas siguen válidas (sin re-login).
- `metadataBase` intacto → OpenGraph/canonical sin alteraciones de origen.
- El avatar de tutor en `app/tutores/page.tsx` conserva su inicial dinámica (no era marca).

## 6. Revisión visual pendiente

Recomendada en `/`, `/login`, `/registro`, `/postular`, `/tutores`, `/panel` para confirmar el ajuste tipográfico de «TutHoras» (7 caracteres vs «AuraLearn», 9) en el header.
