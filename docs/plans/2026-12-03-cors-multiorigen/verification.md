# Verificación — CORS multi-origen

**Fecha:** 2026-12-03

## Automática (en el repo)

```bash
cd api && dotnet build && dotnet test      # 0 warnings · 308/308
jq . api/vercel.json                       # JSON válido
```

Cobertura nueva (`CorsSettingsTests`, 14 casos):

| Caso | Esperado |
|---|---|
| `a;b` | 2 orígenes en orden |
| Espacios alrededor | Recortados |
| `https://tuthoras.study/` | Sin barra final |
| `a;;;A; ;` | 1 origen (dedupe sin distinguir mayúsculas) |
| `http://localhost:3000;http://localhost:3001` | Se permiten puertos distintos |
| Sin variable + Development | `http://localhost:3000` |
| Sin variable + Production | Lista vacía (no se permite nada) |
| Solo espacios | Igual que sin variable |
| `tuthoras.study`, `ftp://…`, `…/app`, `…?x=1`, `user:pwd@…` | `InvalidOperationException` que menciona `Cors:Origins` |

## Manual (tras el redeploy de la API)

Preflight desde cada origen — debe devolver **ese** ACAO y `authorization` en la
lista de headers permitidos:

```bash
API=https://<api>.vercel.app
for ORIGIN in https://tuthoras.study https://www.tuthoras.study https://tutorias-web.vercel.app; do
  echo "== $ORIGIN"
  curl -sS -o /dev/null -D - -X OPTIONS "$API/api/tutors" \
    -H "Origin: $ORIGIN" \
    -H 'Access-Control-Request-Method: GET' \
    -H 'Access-Control-Request-Headers: authorization' \
    | grep -iE 'access-control|vary'
done
```

Criterios:

| Origen | `access-control-allow-origin` |
|---|---|
| `https://tuthoras.study` | `https://tuthoras.study` |
| `https://www.tuthoras.study` | `https://www.tuthoras.study` |
| `https://tutorias-web.vercel.app` | `https://tutorias-web.vercel.app` |
| `https://evil.example` | **ausente** (sin cabecera) |

En los tres válidos, `access-control-allow-headers` debe incluir `Authorization`
y no debe aparecer `access-control-allow-credentials`.

Log del contenedor al arrancar:

```text
[auralearn] CORS 3 origen(es): https://tuthoras.study, https://www.tuthoras.study, https://tutorias-web.vercel.app
```

Si aparece `AVISO: Cors__Origins vacía fuera de Development`, la variable no se
aplicó (nombre incorrecto, entorno equivocado, o falta redeploy).

Smoke de navegador en ambos dominios: catálogo público (`/tutores`) y una llamada
autenticada (panel del estudiante). El login con Google requiere que ambos
dominios estén en *Authorized domains* de Firebase Console.
