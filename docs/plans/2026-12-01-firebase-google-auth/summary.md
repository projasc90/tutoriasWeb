# Summary — Autenticación con Google (Firebase) como único proveedor

**Fecha:** 2026-12-01 · **Versión:** 0.17.0 · **ADR:** ADR-013

## Qué cambió

La plataforma pasa a autenticar **solo con Google** en la UI, validando el ID token de
Firebase en el backend y emitiendo el JWT propio de siempre.

### Backend (.NET 10)

- **Dominio:** `User.PasswordHash` pasa a **nullable** (cuentas solo-Google) y se añaden
  `ExternalProvider` / `ExternalSubject` (vínculo estable con el `sub` de Firebase).
- **Puerto nuevo** `IExternalIdentityVerifier` (`ExternalIdentity(Subject, Email, FullName)`):
  el Application no conoce OIDC ni Firebase.
- **`AuthService.LoginWithGoogleAsync`**: resuelve por `(provider, subject)` → por email
  (vincula conservando rol y contraseña) → alta automática como `Estudiante`.
  `LoginAsync` responde **401** (no 500) cuando la cuenta no tiene contraseña local.
- **`FirebaseSettings`**: deriva `iss` y `aud` del `ProjectId`; valida la forma del ID y
  falla al arrancar si falta `Firebase__ProjectId`.
- **`FirebaseTokenVerifier`** (OIDC + JWKS cacheado) y **`FirebaseIdTokenValidator`**
  (núcleo testeable): emisor, audiencia, vigencia, **solo RS256** y `email_verified=true`.
  Un `kid` desconocido se clasifica aparte y dispara un **refresco único del JWKS**.
- **`POST /api/auth/google`** → 200 con `AuthResponse`, 400 si falta el token, 401 si no valida.
- **Migración `AddExternalIdentityToUsers`**: `password_hash` nullable + dos columnas +
  índice único parcial `ux_users_external_identity`, con `Down()` y `// ROLLBACK MANUAL`.
- **Tests:** 225 en verde (9 nuevos entre `AuthServiceTests`, `FirebaseSettingsTests` y
  `FirebaseIdTokenValidatorTests`).

### Frontend (Next.js 16)

- **`lib/firebase.ts`**: init **perezoso** desde `NEXT_PUBLIC_FIREBASE_*`, popup de Google
  con `prompt: select_account`, traducción de errores a español.
- **`lib/api.ts`**: `googleLoginUser(idToken)` → `POST /api/auth/google`.
- **`hooks/use-auth.tsx`**: `loginWithGoogle()` canjea el token y persiste la sesión;
  `logout()` cierra también la sesión de Firebase (si no, el popup reutilizaba la cuenta).
- **`components/auth/google-sign-in-button.tsx`**: botón único reutilizable con estados
  de carga/error y soporte de `redirect` u `onAuthenticated`.
- **`/login`**: Google como acción principal; «Usar correo y contraseña» queda como
  opción secundaria desplegable para cuentas existentes.
- **`/registro`**: pasa a ser un punto de entrada Google-only (la cuenta se crea al
  primer login); se mantiene la ruta para no romper enlaces ni el redirect de reservas.
- **Wizard `/postular`**: el paso «Cuenta» ahora se identifica con Google; se eliminaron
  los campos de email/contraseña y el registro manual.

## Qué NO cambió

- El **JWT propio** (HS256, claims `sub`/`email`/`role`/`name`, 8 h) y por tanto todos los
  guards, roles, paneles y `useAuth().state` de la app.
- El contrato de `/api/auth/register` y `/api/auth/login` (siguen disponibles).
- La sesión en `localStorage` y la validación de expiración (`lib/auth.ts`).
- El flujo de reservas, SINPE, slots, verificación de tutores.

## Deuda y próximos pasos

1. **Prueba manual del camino feliz** (popup real) y del alta/vinculación en la BD —
   único punto no cubierto por automatización.
2. **Configurar en Vercel**: `Firebase__ProjectId` en el API y las `NEXT_PUBLIC_FIREBASE_*`
   en el frontend; añadir el dominio de producción a los *Authorized domains* de Firebase.
3. **Seed drift de `tutors`** (`HasData` vs. snapshot): cualquier migración futura vuelve a
   arrastrar 12 `UpdateData`. Conviene normalizar el snapshot en una tarea aparte.
4. **Revocación de sesión**: cerrar sesión en Google no invalida el JWT propio hasta que
   expira (8 h). Si se necesita, habría que versionar tokens o consultar `auth_time`.
5. `/registro` es informativa: si se prefiere, puede redirigir a `/login` con un aviso.
