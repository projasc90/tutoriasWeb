# Deploy — Add-on de pizarra para Google Meet

Configuración **click-ops** que no vive en el repo (vive en Google Cloud Console).
Si hay que reinstalar el add-on o reproducir el entorno, esto es lo que se hizo.

## Datos fijos

| Dato | Valor |
|---|---|
| Proyecto GCP / Firebase | `tuthoras` |
| **Project Number** | `537291541236` (coincide con `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`) |
| Origen del add-on | `https://tuthoras.study` |
| Deployment ID | `tuthoras-meet` |
| Icono | `https://tuthoras.study/icon.png` (512², ya en el repo) |

> El Project **Number** no es el project id. El SDK lo exige en
> `createAddonSession({ cloudProjectNumber })` y la web lo lee de
> `NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER`.

## Paso 1 — Habilitar APIs

En Google Cloud Console, **con el proyecto `tuthoras` seleccionado**:

1. **Google Workspace Marketplace SDK** → `appsmarket-component.googleapis.com`
2. **Google Workspace add-ons API** → `gsuiteaddons.googleapis.com`

> ⚠️ Es el Marketplace **SDK**, no la «Marketplace API» (esa es para licencias y
> facturación del propio Marketplace).

## Paso 2 — Crear el deployment HTTP

Marketplace SDK → pestaña **HTTP deployments** → *Create new deployment* →
ID `tuthoras-meet` → pegar este manifest:

```json
{
  "addOns": {
    "common": {
      "name": "TutHoras",
      "logoUrl": "https://tuthoras.study/icon.png"
    },
    "meet": {
      "web": {
        "sidePanelUrl": "https://tuthoras.study/meet/sidepanel",
        "supportsScreenSharing": false,
        "addOnOrigins": ["https://tuthoras.study"],
        "logoUrl": "https://tuthoras.study/icon.png"
      }
    }
  }
}
```

Notas del manifest:

- `addOnOrigins` exige `https` y **no** admite rutas ni barra final. `localhost`
  no es válido: el SDK no se puede probar en local sin túnel.
- `mainStageUrl` **no** va aquí: lo decide `startActivity()` desde el código.
- `darkModeLogoUrl` se omitió a propósito (cae a `logoUrl`). El icono tiene lienzo
  claro; si en tema oscuro no se lee, se añade después. No bloquea la instalación.

## Paso 3 — App Configuration (obligatorio antes de instalar)

Sin este paso el botón *Install* no está disponible: el deployment existe pero no
está asociado a ninguna integración.

Marketplace SDK → **App Configuration**:

| Sección | Valor |
|---|---|
| App visibility | Cuenta `@gmail.com` → solo **Public**. Para pruebas no hace falta publicar. ⚠️ **No se puede cambiar después de guardar.** |
| Installation | **Individual + Admin Install** |
| App integrations | **Google Workspace add-on** → *HTTP or other deployments* → `tuthoras-meet` |
| OAuth scopes | `openid`, `email`, `profile` |
| Developer information | nombre, email de contacto, sitio web |

Guardar como **Save Draft** (no hace falta *Publish* para probar).

## Paso 4 — Variable en Vercel

Proyecto `web` → Settings → Environment Variables (todos los entornos):

```
NEXT_PUBLIC_MEET_ADDON_PROJECT_NUMBER = 537291541236
```

**Redeploy obligatorio**: al ser `NEXT_PUBLIC_*` se hornea en el bundle.

## Paso 5 — Instalar y probar

1. Marketplace SDK → **HTTP deployments** → columna *Actions* → **Install**.
   **Cada participante debe instalarlo en su propia cuenta**: no se comparte por URL
   como una página normal.
2. abrir <https://meet.google.com>, entrar a una reunión → **Actividades** →
   **Tus complementos** → **TutHoras**.
3. Criterio de aceptación de la Fase 0: el panel muestra
   `Add-on cargado correctamente · Marco: SIDE_PANEL · Proyecto 537291541236`.

Resultado verificado el 2026-12-09 (ver `verification.md`).

## Paso 6 — Realtime Database y reglas

1. Firebase Console → **Realtime Database** → *Crear base* (si no existe).
2. Desplegar las reglas versionadas:

   ```bash
   cd firebase
   GOOGLE_APPLICATION_CREDENTIALS=~/Downloads/tuthoras-firebase-adminsdk-*.json \
     node deploy-rules.mjs
   ```

   No requiere la Firebase CLI: usa la misma service account del API. Equivale a
   `firebase deploy --only database --project tuthoras`. Verificado el
   2026-12-09: las reglas activas en producción ya coinciden con el archivo.

3. Service account: Firebase Console → Configuración del proyecto → **Cuentas de
   servicio** → *Generar nueva clave privada*. El JSON descargado se pega **en una
   línea** en `Firebase__ServiceAccountJson` del proyecto `api` de Vercel.

   ```bash
   # compactar a una línea antes de pegarlo
   python3 -c "import json,sys;print(json.dumps(json.load(open(sys.argv[1]))))" \
     ~/Downloads/tuthoras-firebase-adminsdk-*.json
   ```

## Verificación

```bash
# 1. El iframe puede cargarse: sin X-Frame-Options y con frame-ancestors
curl -sI https://tuthoras.study/meet/sidepanel | grep -iE 'x-frame|content-security'

# 2. Página e icono del manifest
curl -sI https://tuthoras.study/meet/sidepanel | head -1   # 200
curl -sI https://tuthoras.study/icon.png        | head -1   # 200
```

Esperado en (1): **sin** `x-frame-options` y con
`content-security-policy: frame-ancestors 'self' https://meet.google.com`.
El resto del sitio conserva `X-Frame-Options: DENY`.

## Desinstalar

Marketplace SDK → **HTTP deployments** → *Actions* → **Uninstall** (por cuenta).

## Problemas conocidos

| Síntoma | Causa |
|---|---|
| «Esta página solo funciona dentro de Google Meet» | Se abrió `/meet/sidepanel` en una pestaña normal. No es un error: el SDK exige el parámetro `meet_sdk` que solo inyecta Meet. |
| El panel no aparece en Actividades | El add-on no está instalado **en esa cuenta**, o el deployment no está asociado en App Configuration. |
| 404 dentro del iframe | El commit con `/meet/sidepanel` no está desplegado en producción. Google no valida la URL al guardar el manifest. |
| 401 dentro del iframe | *Deployment Protection* de Vercel activa en el dominio usado. |
| `WHITEBOARD_STORE_UNAVAILABLE` | Falta `Firebase__ServiceAccountJson` en el proyecto `api`. |
