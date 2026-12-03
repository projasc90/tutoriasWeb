# Contexto — Enlace de Google Meet por reserva (canal de sesión)

**Fecha:** 2026-12-02 · **Versión:** 0.21.0 · **ADR:** ADR-017

## Pedido del usuario

> «Como el registro y sesión se realiza con Google, se debe crear una agenda para Google Meet al
> reservar, que se registre en las reservas de estudiantes y tutores para ingresar a ese enlace
> para la sesión.»

## Hallazgo que condiciona el diseño

El login con Firebase devuelve **solo un ID token** (`web/lib/firebase.ts` →
`credential.user.getIdToken()`). El `OAuthCredential.accessToken` se descarta y nunca se llama a
`GoogleAuthProvider.addScope(...)`. Es decir: **la sesión del usuario no trae permisos de Calendar**,
así que no se puede crear la reunión "como el usuario" sin un segundo consentimiento OAuth.

Además este gap ya estaba identificado como **el P1 más crítico** del producto:

- `docs/plans/2026-10-11-tutor-portal-phase2/gaps-analysis.md:24` — «Canal de sesión: no existe
  cómo entrar a una sesión reservada».
- `web/components/checkout/booking-details.tsx:61` prometía «el enlace privado se sincroniza tras
  confirmar el pago» sin que nada lo cumpliera.
- `.ai/CURRENT_STATE.md` lo lista en «Pendientes inmediatos».

## Decisiones acordadas con el usuario

| Pregunta | Decisión |
|----------|----------|
| Cuenta organizadora | **Cuenta de plataforma** (refresh token en variable de entorno) |
| Momento de creación | **Al confirmar el pago** (monedero y aprobación del Admin) |
| Fallo del proveedor | **Confirmar igual** + diagnóstico persistido + reintento explícito |
| Extras | Borrar evento al cancelar · invitación por correo a tutor y estudiante · ventana de «Unirse» |

## Restricciones reales del repo

- `ReservationService` confirmaba en **dos** sitios (`CreateAsync` con saldo del monedero y
  `DecideAsync` al aprobar el Admin) → ambos deben quedar cubiertos.
- No hay `IHttpClientFactory` ni `BackgroundService`: el precedente de HTTP es
  `VercelBlobFileStorage` (SDK inexistente → REST con `HttpClient` opcional + owns/dispose).
  Se replica para no añadir `Google.Apis.Calendar.v3` (regla §7: librería nueva exige ADR).
- `tutors` del seed **no tienen `UserId`** → la mayoría no tiene email; la invitación debe tolerarlo.
