# Verificación — Autenticación con Google (Firebase)

**Fecha:** 2026-12-01 · **Versión:** 0.17.0 · **Contexto:** [context](./context.md) · **Plan:** [plan](./plan.md)

## Comandos ejecutados y evidencia

### Backend

```
cd api && dotnet build
→ Compilación correcta. 0 Advertencias, 0 Errores

cd api && dotnet test
→ Correctas! - Con error: 0, Superado: 225, Omitido: 0, Total: 225
```

Cobertura añadida (9 tests nuevos sobre la suite previa de 214):

| Archivo | Casos |
|---------|-------|
| `AuthServiceTests.cs` | alta automática sin contraseña; reutiliza cuenta vinculada (conserva Admin); vincula por email conservando rol y contraseña; token inválido → 401 sin escribir; token vacío → 400 antes de verificar; login clásico con hash nulo → 401 |
| `FirebaseSettingsTests.cs` | deriva issuer del ProjectId; recorta espacios; falla si falta/vacío; rechaza mayúsculas, puntos y path traversal |
| `FirebaseIdTokenValidatorTests.cs` | token válido; fallback de nombre desde email; **token de otro proyecto Firebase se rechaza**; audiencia distinta; firma con otra llave; expirado; `email_verified` false/null; sin email; basura; **`kid` desconocido se clasifica como rotación** |

### Migración

```
cd api && dotnet ef database update --project AuraLearn.Infrastructure --startup-project AuraLearn.Api
→ CREATE UNIQUE INDEX ux_users_external_identity ON users (external_provider, external_subject)
  WHERE external_provider IS NOT NULL AND external_subject IS NOT NULL;
→ INSERT INTO "__EFMigrationsHistory" ('20261202002134_AddExternalIdentityToUsers')
→ Done.
```

### Frontend

```
cd web && npx tsc --noEmit   → sin salida (0 errores)
cd web && npm run lint       → 0 errors, 10 warnings (todos preexistentes, ninguno en archivos tocados)
cd web && npm run build      → compila; /login, /registro y /postular prerenderizan sin variables de Firebase
```

### Smoke del endpoint (API local en 5097–5099)

| Caso | Esperado | Obtenido |
|------|----------|----------|
| `{"idToken":""}` en `/api/auth/google` | 400 | **400** |
| `{"idToken":"eyJ...basura"}` | 401 | **401** |
| RS256 con `kid` desconocido y firma inválida | 401 | **401** |
| Arranque | log de configuración | `[auralearn] Google Auth habilitado (Firebase tuthoras)` |
| Errores de red/JWKS en el log | ninguno | ninguno (la metadata OIDC se resolvió) |

## Riesgos residuales

1. **El camino feliz completo (popup real de Google) no se ejecutó por automatización:**
   requiere interacción humana con la cuenta de Google. La verificación cubre firma,
   emisor, audiencia, vigencia y claims con llaves RSA locales, y el rechazo real de un
   token contra el JWKS de Google. **Pendiente de una prueba manual**: entrar con una
   cuenta de Google en `/login` y confirmar el alta/vinculación en la BD.
2. **Dominios autorizados de Firebase:** el popup solo funciona en dominios dados de alta
   en Firebase Console → Authentication → Settings → Authorized domains. `localhost` viene
   por defecto; hay que añadir el dominio de producción (Vercel).
3. **Producción requiere `Firebase__ProjectId`:** sin la variable el API no arranca (falla
   explícita, por diseño). Hay que configurarla en Vercel junto con `Jwt__Key`.
4. **El seed drift sigue vigente:** la migración arrastra 12 `UpdateData` de `tutors`
   (ruido preexistente, no un cambio de datos real). Corregirlo es una tarea aparte.
5. **No se revocan sesiones activas** al cerrar sesión en Google: el JWT propio vive 8 h.
   Comportamiento idéntico al flujo anterior (fuera de alcance).

## Cierre

`summary.md` completado; `.ai/` actualizado en el orden del protocolo; ADR-013 registrado;
versión `0.17.0`.
