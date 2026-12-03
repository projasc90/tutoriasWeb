# Despliegue — Canal de sesión (Google Calendar/Meet)

Integración **opcional**: sin las tres variables el API arranca igual y las reservas se confirman
sin enlace (el panel muestra «Generar enlace» deshabilitado con 503). Con configuración **parcial**
el arranque falla a propósito.

## 1. Proyecto en Google Cloud

1. Crear un proyecto (o reutilizar `tuthoras`) en <https://console.cloud.google.com>.
2. **APIs y servicios → Biblioteca** → habilitar **Google Calendar API**.

## 2. Consentimiento OAuth y refresh token (una sola vez)

1. **Credenciales → Crear credenciales → ID de cliente de OAuth** → tipo *App de escritorio*.
   Guardar `Client ID` y `Client secret`.
2. Obtener un **refresh token** con la cuenta organizadora (p. ej. `agenda@tuthoras.cr`).
   Con `client_secret.json` a mano, el flujo más corto es:

```bash
# 1) URL de consentimiento (abrir en el navegador con la cuenta organizadora)
URL="https://accounts.google.com/o/oauth2/v2/auth"
URL="$URL?client_id=$CLIENT_ID&redirect_uri=http://localhost&response_type=code"
URL="$URL&scope=https://www.googleapis.com/auth/calendar.events"
URL="$URL&access_type=offline&prompt=consent"
echo "$URL"

# 2) Copiar el code de la barra de direcciones (http://localhost/?code=...)
curl -s -X POST https://oauth2.googleapis.com/token \
  -d client_id=$CLIENT_ID -d client_secret=$CLIENT_SECRET \
  -d code=$CODE -d grant_type=authorization_code \
  -d redirect_uri=http://localhost
# → guardar refresh_token
```

> El scope `calendar.events` es el mínimo necesario: crear eventos (con conferencia) y borrarlos.
> No se lee el calendario del usuario ni se accede a Gmail/Drive.

3. Verificar de punta a punta antes de integrar (esto valida la **Fase 0** del plan):

```bash
curl -s -X POST "https://www.googleapis.com/calendar/v3/calendars/primary/events?conferenceDataVersion=1" \
  -H "Authorization: Bearer $ACCESS_TOKEN" -H "Content-Type: application/json" \
  -d '{"summary":"Spike TutHoras","start":{"dateTime":"2026-12-10T16:00:00Z","timeZone":"America/Costa_Rica"},
       "end":{"dateTime":"2026-12-10T17:00:00Z","timeZone":"America/Costa_Rica"},
       "conferenceData":{"createRequest":{"requestId":"spike-1","conferenceSolutionKey":{"type":"hangoutsMeet"}}}}'
# La respuesta debe traer conferenceData.entryPoints[].entryPointType == "video"
```

## 3. Variables en el proyecto `api` de Vercel

| Variable | Valor |
|----------|-------|
| `GoogleCalendar__ClientId` | ID de cliente OAuth |
| `GoogleCalendar__ClientSecret` | Secreto del cliente |
| `GoogleCalendar__RefreshToken` | Refresh token del paso 2 |
| `GoogleCalendar__CalendarId` | *(opcional)* `primary` por defecto |
| `GoogleCalendar__TimeZone` | *(opcional)* `America/Costa_Rica` por defecto |

Tras el deploy, `/health` debe mostrar:

```
[auralearn] Google Meet habilitado (calendario primary, zona America/Costa_Rica)
```

Si aparece `Google Meet deshabilitado …` es que las variables no llegaron al contenedor.

## 4. Riesgo conocido: caducidad del refresh token

Mientras la app OAuth esté en **«Testing»**, Google **revoca el refresh token a los 7 días** y solo
admite los *test users* configurados. Dos opciones:

- **Publicar la app** (*Publicar app* → «In production»). Para el scope `calendar.events` Google
  puede pedir verificación; con una cuenta de Workspace propia suele no ser necesario.
- Mantener el modo Testing y **regenerar el token** en cada despliegue (aceptable en desarrollo).

Síntoma si caduca: las reservas siguen confirmándose (el fallo es best-effort) pero con
`meetSyncError = "Google Calendar: 400 Bad Request — invalid_grant"` y el panel mostrando
«Generar enlace»; `POST /meet` devolverá 200 sin enlace hasta renovar la credencial.

## 5. Operación

- El evento se crea en el calendario del **organizador** y se invita por correo al estudiante y al
  tutor (si tiene cuenta vinculada). Los tutores del seed no tienen `UserId`: el evento se crea sin
  invitarlos hasta que se registren.
- Al cancelar o rechazar, el evento se borra con `sendUpdates=all` (los invitados reciben la
  cancelación).
- Los eventos de sesiones que se completan **no** se borran: quedan como historial del organizador.
