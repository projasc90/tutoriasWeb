# Verificación — Pizarra colaborativa dentro de Google Meet (add-on)

**Fecha:** 2026-12-09 · **Alcance verificado:** Fase 0 (stub + desbloqueo del iframe)

## Comandos ejecutados

```bash
cd web
npm install @googleworkspace/meet-addons          # → 1.2.0
npm run lint                                       # 0 errores, 8 warnings (baseline previo)
npx tsc --noEmit                                   # limpio
NEXT_PUBLIC_API_URL=https://api.example.invalid \
  NEXT_PUBLIC_SITE_URL=https://tuthoras.study \
  npm run build                                    # 37 rutas, incluye /meet/sidepanel
```

> El build local exige `NEXT_PUBLIC_API_URL` no-localhost porque `prebuild` corre
> `check-env.mjs` en un proceso aparte que **no** lee `.env.local` (que además apunta
> a `localhost:5037`). Se usa el mismo entorno que `web-ci.yml`, que ya define
> `NEXT_PUBLIC_SITE_URL=https://tuthoras.study`.

## Evidencia de cabeceras (servidor compilado, `next start`)

```
--- /meet                HTTP/1.1 404   (sin X-Frame-Options)
    Content-Security-Policy: frame-ancestors 'self' https://meet.google.com
    X-Content-Type-Options: nosniff
--- /meet/sidepanel      HTTP/1.1 200
    Content-Security-Policy: frame-ancestors 'self' https://meet.google.com
    X-Content-Type-Options: nosniff
--- /                    HTTP/1.1 200   X-Frame-Options: DENY
--- /tutores             HTTP/1.1 200   X-Frame-Options: DENY
--- /robots.txt          HTTP/1.1 200   X-Frame-Options: DENY
```

`robots.txt` confirmado con `Disallow: /meet` y `Disallow: /meet/`.

## Lo que la verificación **corrigió** del plan

1. **`proxy.ts` no puede borrar cabeceras de `next.config.ts`.**
   Con `proxy.ts` (matcher `/meet/:path*`) se comprobó que
   `response.headers.set("content-security-policy", …)` **sí** se aplica, pero
   `response.headers.delete("x-frame-options")` **no** elimina la cabecera: la regla
   de `next.config.ts` vuelve a imponerla. Se descartó el Proxy y las cabeceras se
   resolvieron en `next.config.ts`, que sigue siendo la única fuente (regla del repo)
   y evita una capa de runtime.

2. **`source: "/meet/:path*"` no coincidió.** Con path-to-regexp 8 (el que trae
   Next 16.3.6) esa regla no se aplicó a `/meet/sidepanel`: la respuesta llegaba sin
   cabeceras propias. Funcionan `source: "/meet"` (ruta exacta) y
   `source: "/meet/(.*)"` (regex). Ambas se usan.

3. **`X-Frame-Options` se puede dejar de emitir, pero no reescribir.** `DENY` y
   `SAMEORIGIN` bloquean `meet.google.com` y `ALLOW-FROM` está deprecado. La única
   salida es el lookahead negativo `/((?!meet).*)` en la regla general.

## Prueba dentro de Google Meet (✅ superada — 2026-12-09)

Add-on instalado y abierto en una reunión real. El panel lateral renderizó:

```
Add-on cargado correctamente.

Marco: SIDE_PANEL · Proyecto 537291541236

El lienzo colaborativo llega en la siguiente fase. Si ves este mensaje
dentro de Meet, el iframe y la sesión del SDK funcionan.
```

Cierra los cuatro criterios de salida de la Fase 0:

| Criterio | Resultado |
|---|---|
| Meet incrusta `https://tuthoras.study/meet/sidepanel` | ✅ el panel se renderizó |
| `createAddonSession` completa dentro del iframe | ✅ se alcanzó el estado `ready` |
| `getFrameType()` devuelve el marco esperado | ✅ `SIDE_PANEL` |
| El Project Number llega al bundle | ✅ `537291541236` |

> Dato reutilizable: `537291541236` es el **Project Number de Google Cloud** y
> coincide con `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID` de `web/.env.example`.
> No hay que buscarlo en otra consola.

## Riesgos residuales de la fase

- **`X-Frame-Options` ausente en `/meet`**: la defensa de encuadre pasa a ser la CSP
  `frame-ancestors`, que es la cabecera vigente. El resto de las cabeceras de
  seguridad se conserva en esa ruta.
- **El add-on se instala por cuenta**: cada participante debe tenerlo instalado para
  ver el panel; no se comparte por URL como una página normal.
- **La configuración del manifest no vive en el repo**: vive en Google Cloud
  Console. `deploy.md` documenta qué se configuró y cómo desinstalarlo.

## Pendiente de esta fase

- [ ] Definir `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER` (Project **Number**) en Vercel.
- [ ] Crear el deployment HTTP con `sidePanelUrl: https://tuthoras.study/meet/sidepanel`
      y `addOnOrigins: ["https://tuthoras.study"]`.
- [ ] `curl -sI https://tuthoras.study/meet/sidepanel | grep -iE 'x-frame|content-security'`
      → debe replicar la evidencia local.
- [ ] Abrir el panel desde Meet y confirmar el mensaje "Add-on cargado correctamente."
