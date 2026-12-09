# firebase/ — reglas del transporte realtime

Configuración de Firebase que **sí** se versiona (lo que no se versiona son las
credenciales: `google-services.json`, `GoogleService-Info.plist` y la service
account).

| Archivo | Qué es |
|---|---|
| `firebase.json` | Apunta al archivo de reglas. Permite `firebase deploy --only database`. |
| `database.rules.json` | Reglas de Realtime Database: **son la autorización** de la pizarra. |

## Cómo se autoriza una sala

1. El API valida que el usuario sea partícipe de una reserva `Confirmed` y escribe
   el *grant* en `whiteboard_rooms/{roomId}`:

   ```json
   {
     "reservationId": "…",
     "participants": { "<uid-alumno>": true, "<uid-tutor>": true },
     "tutorUid": "<uid-tutor>",
     "expiresAt": 1765300000000,
     "status": "open",
     "createdAt": 1765290000000
   }
   ```

2. El navegador se autentica con su **ID token de Firebase** (`auth.uid` = claim `sub`).
3. Las reglas comparan `auth.uid` contra `participants`. Quien no está en el mapa no
   puede leer ni escribir, aunque conozca el `roomId`.

`participants` es un **mapa**, no un array: en RTDB un array se guarda como
`{"0": …, "1": …}` y la regla tendría que recorrerlo por índice.

## Reglas y sus límites

- `whiteboard_rooms` es **solo lectura** para los clientes: el *grant* lo escribe el
  API con credenciales de administrador (que no pasan por las reglas).
- `status` no lo puede tocar un cliente: cerrar la sala es decisión del servidor.
- `events/{seq}` exige que `authorUid` sea el propio `auth.uid`: nadie puede firmar
  trazos como otra persona.
- `$other` deniega todo lo que no sea `whiteboard_rooms` o `whiteboard`.

## Desplegar

```bash
cd firebase
firebase deploy --only database --project tuthoras
```

Requiere `firebase login` y que el proyecto `tuthoras` tenga creada la base de
Realtime Database (Firebase Console → Realtime Database → Crear base).

## Probar las reglas sin desplegar

```bash
cd firebase
firebase emulators:start --only database
```

El emulador sirve en `127.0.0.1:9000` y usa estas mismas reglas: es la forma de
verificar la **prueba negativa** (una cuenta ajena debe recibir
`PERMISSION_DENIED`) sin crear datos en producción.
