# Verificación — Colegio y universidad

**Fecha:** 2026-12-01 · **Versión:** 0.16.0

## 1. Backend

```bash
cd api && dotnet build && dotnet test --no-build
```

| Comprobación | Resultado |
|---|---|
| Compilación | **0 errores, 0 advertencias** ✅ |
| Tests | **201/201** ✅ |
| Migraciones modificadas | **0** (no se añadió ni editó ninguna) ✅ |
| Snapshot del modelo | Sin cambios respecto de HEAD ✅ |

## 2. Frontend

```bash
cd web && npm run lint && npx tsc --noEmit && npm run build
```

| Comprobación | Resultado |
|---|---|
| `npm run lint` | 0 errores · 10 warnings **preexistentes** (unused vars) ✅ |
| `npx tsc --noEmit` | Sin salida (limpio) ✅ |
| `npm run build` | 22 rutas ✅ |

## 3. Contrato en vivo (smoke contra Postgres local)

Con el API en `http://localhost:5099` y `auralearn_dev` migrada:

| Petición | Resultado |
|---|---|
| `GET /health` | `200` ✅ |
| `GET /api/tutors?institution=UCR&pageSize=2` | `totalCount: 6`; `institution: ["UCR","UCR"]` ✅ |
| Campos del JSON | `bio, credentials, featured, id, institution, name, nextSlotAt, photoUrl, priceCrc, priceUsd, rating, reviews, specialization, subjects` ✅ |
| `GET /api/tutors?university=UCR&pageSize=1` (param viejo) | `totalCount: 14` → el parámetro se ignora (comportamiento ASP.NET esperado tras un rename duro) ⚠️ documentado |

## 4. Renderizado

| Comprobación | Resultado |
|---|---|
| `<title>` de `/` | `TutHoras — Tutorías para colegio y universidad` ✅ |
| `/tutores` filtro | Label «Institución» con `Todas, UCR, TEC, UNA, LEAD University, ULACIT, U Latina, MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro` ✅ |
| `/tutores` nivel | Incluye «Colegio (Secundaria)» ✅ |
| `/` trust strip | Contiene `MEP` ✅ |
| `/` testimonios | Contiene «Valeria Jiménez» (colegio) ✅ |
| Copy «colegio y universidad» | Presente en hero, footer y FAQ ✅ |

## 5. Marca residual

```bash
grep -rnI "university" web --exclude-dir=node_modules --exclude-dir=.next   # 0
grep -rnI "University" api --include="*.cs" --exclude-dir=bin --exclude-dir=obj | grep -v Migrations  # 0
```

| Ubicación | Estado |
|---|---|
| Código de `web/` | **0** ocurrencias ✅ |
| C# fuera de `Migrations/` | **0** ocurrencias ✅ |
| `Migrations/*` | Conservan `university` (histórico + columna física real) — correcto |
| `grep "universitari"` en copy | Solo una mención intencional: «docente de colegio, universitario o profesional destacado» |

## 6. Deuda preexistente detectada (no introducida aquí)

- **`has-pending-model-changes` reporta drift.** Confirmado con `git show HEAD:` que ya existía: `HasData` en el `DbContext` usa collection expressions (`[...]`) mientras el snapshot guarda `new List<string> { … }`, y EF lo interpreta como cambio de seed en `subjects`. Cualquier migración nueva se llena con 24 `UpdateData` que reescribirían filas sembradas de `tutors`. **Por eso este cambio no incluye migración**: el renombre de propiedad no requiere DDL.
- **El filtro `level` no se envía al API** (`fetchTutors` nunca lo incluye). Limitación previa.

## 7. Ventana de despliegue

`web` y `api` se despliegan desde el mismo push a `main`. Si `web` sale antes que `api`, el filtro enviaría `institution` a un API que aún espera `university` → resultados sin filtrar (no error). Si `api` sale antes, el JSON trae `institution` y `web` mostraría la institución vacía hasta el segundo despliegue. En ambos casos el fallo es cosmético y se corrige al completarse el push.
