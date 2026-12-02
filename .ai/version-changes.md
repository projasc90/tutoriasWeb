---
id: version-changes
priority: 4
loadWhen: bump-de-version-o-cierre-de-tarea
maxLines: 70
---

# Version Changes — TutHoras

Changelog por versión. Clasificación permitida: `feat`, `fix`, `refactor`, `db`, `test`, `docs`.
> Solo las **4 versiones más recientes**; el histórico (≤ v0.13.1) vive en `.ai/archive/version-changes-historico.md`.

## v0.18.0 — 2026-12-01

- **feat(payments):** la plataforma pasa a **mono-moneda (₡ CRC) con SINPE Móvil como único método de pago** (ADR-014).
  - **Config única:** nuevo `web/lib/payments.ts` con `PLATFORM_CURRENCY`, `PLATFORM_CURRENCY_SYMBOL`, `ENABLED_PAYMENT_METHODS = ["sinpe"]`, `PAYMENT_METHOD_LABELS` y `crcToUsdReference()`. Reemplaza las **4 copias** de `Math.round(priceCrc / 520)` que había en `profile-form`, `step-subjects`, `step-review` y `onboarding-wizard`.
  - **Header:** eliminado el toggle `CRC ₡ / USD $` (era decorativo: `aria-pressed` fijo, sin estado ni conversión). `components/landing/currency-toggle.tsx` → `site-header.tsx` (el archivo siempre exportó `SiteHeader`); **13 imports** migrados. Eliminados los exports sin consumidores `IconBadge`, `MiniTrustBadge` y `StarGlyph`.
  - **Checkout:** `PaymentMethodCard` pierde el selector de 3 tabs —sin tarjeta ni IBAN, que solo mostraban «próximamente»— y queda una única tarjeta SINPE Móvil con la marca «Único método disponible».
  - **UI sin dólares:** retiradas las props `priceUsd` y los textos `~$X USD` de `tutores`, `mentors`, `application-card`, `subject-cards`, `booking-engine`, `order-summary` y las páginas que los pasaban. `booking-engine` deja de listar «Visa / Mastercard» y «Transferencia IBAN».
  - **Copy:** `rigor`, `steps`, `footer`, `tutor-cta`, `/postular`, `save-action-bar` y `availability-chrome` dejan de prometer tarjeta internacional, IBAN o USD.
  - **Contrato intacto (deuda explícita):** el API sigue exigiendo `PriceUsd` (`1..100`) en la postulación y en el perfil; el frontend lo envía derivado de `crcToUsdReference()` pero **no lo muestra en ninguna parte**. Retirarlo requiere tocar DTOs, servicios, entidad y migración (fuera de este alcance).
  - **docs:** ADR-014, `docs/plans/2026-12-01-mono-moneda-sinpe/`, README, `Instrucciones.md`, `CONTEXT_INDEX`, `PROJECT_MAP` y skill `sinpe-payments`.
  - Testing gate: `npm run lint` 0 errores (9 warnings preexistentes), `tsc --noEmit` limpio, `npm run build` OK.

## v0.17.0 — 2026-12-01

- **feat(auth):** login con **Google (Firebase) como único proveedor de la UI** (ADR-013).
  - **Backend:** nuevo puerto `IExternalIdentityVerifier` (`ExternalIdentity(Subject, Email, FullName)`); `FirebaseSettings` resuelve `iss`/`aud` desde `Firebase__ProjectId` y **falla al arrancar** si falta o tiene forma inválida; `FirebaseTokenVerifier` (OIDC + JWKS cacheado, **refresco único cuando el `kid` es desconocido** — rotación de llaves) y `FirebaseIdTokenValidator` (núcleo testeable: `iss`, `aud`=ProjectId, exp, **solo RS256**, `email_verified=true`).
  - **Endpoint:** `POST /api/auth/google` → `200` con `AuthResponse`, `400` sin token, `401` si no valida. El JWT propio (HS256, 8 h, claims sin cambios) se sigue emitiendo igual.
  - **Resolución de cuenta** (`AuthService.LoginWithGoogleAsync`): por `(external_provider, external_subject)` → por email (**vincula** conservando rol y contraseña) → alta automática como `Estudiante`. Vitrina de seguridad: un token de **otro** proyecto Firebase se rechaza (audiencia) y vincular por email exige `email_verified`.
  - **db:** migración `AddExternalIdentityToUsers` — `users.password_hash` pasa a **nullable** (cuentas solo-Google), nuevas columnas `external_provider`/`external_subject` y índice único parcial `ux_users_external_identity`. `Down()` + `// ROLLBACK MANUAL` (incluye el paso previo de borrar filas con `password_hash IS NULL`). Aplicada en local.
  - **fix:** `LoginAsync` responde **401** (antes habría lanzado con hash nulo) cuando la cuenta se creó solo con Google, sin revelar qué cuentas son de Google.
  - **Frontend:** `web/lib/firebase.ts` con **init perezoso** desde `NEXT_PUBLIC_FIREBASE_*` (el build prerenderiza componentes cliente sin esas variables; inicializar a nivel de módulo rompía el build); `signInWithGoogleIdToken` con `prompt: select_account`; `describeGoogleAuthError` traduce los códigos del SDK. `googleLoginUser(idToken)` en `lib/api.ts`; `loginWithGoogle()` en `useAuth` y `logout()` cierra también Firebase (si no, el popup reutilizaba la cuenta). Componente `GoogleSignInButton` reutilizable. `/login` con Google como acción principal y contraseña como opción secundaria; `/registro` Google-only (informativa, conserva la ruta por el `redirect` de reservas); el wizard `/postular` se identifica con Google y perdió sus campos de email/contraseña.
  - **Env:** `NEXT_PUBLIC_FIREBASE_*` documentadas en `web/.env.example` (valores públicos del SDK) y `Firebase:ProjectId` en `appsettings.json`.
  - **Tests:** **225/225** (9 nuevos: `AuthServiceTests` con alta/vínculo/token inválido/hash nulo; `FirebaseSettingsTests`; `FirebaseIdTokenValidatorTests` con otro proyecto, audiencia distinta, otra llave, expirado, `email_verified` false y `kid` rotado). `dotnet build` 0 warnings; lint 0 errores, `tsc` limpio, `build` 22 rutas. Smoke local: 400/401 en `/api/auth/google` y metadata OIDC resuelta.
  - **Pendiente manual:** probar el popup real; definir `Firebase__ProjectId` en Vercel y añadir el dominio de producción a los *Authorized domains* de Firebase Console.

## v0.16.0 — 2026-12-01

- **feat:** la plataforma pasa de «solo universidades» a **colegio y universidad** (ADR-012).
  - **Contrato (breaking):** `University` → `Institution` en `Tutor`, `TutorDto`, `TutorApplicationDto`, `TutorProfileDto`, `ITutorRepository.TutorSearchCriteria`, servicios y `TutorsController` (`GET /api/tutors?institution=…`). Los 3 DTOs y el JSON del catálogo ahora exponen `institution`.
  - **Sin migración EF:** `AuraLearnDbContext` conserva `.HasColumnName("university")` y el índice `ix_tutors_university_rating`, así que la columna física y el snapshot quedan intactos. Se generó y descartó una migración no-op: EF la llenaba con 24 `UpdateData` sobre `subjects` (drift de seed **preexistente**, ver nota).
  - **Frontend:** nueva fuente única `web/lib/data/institutions.ts` (6 universidades + 5 colegios: MEP, Colegio Científico, Colegio del Mundo Unido, Escuela Americana, Otro) consumida por wizard (`<optgroup>`), perfil del tutor y filtro del directorio. `LEVELS` suma «Colegio (Secundaria)».
  - **Copy:** metadata, hero, footer, trust strip (nuevo MEP), rigor, FAQ, steps, disciplina destacada (PAA + colegio), CTA de tutores, `/postular`, paneles admin y **+1 testimonio de colegio** (grid a 4 columnas).
  - **Tests:** backend **201/201**; `dotnet build` 0 warnings. Frontend: `lint` 0 errores, `tsc --noEmit` limpio, `build` 22 rutas. Smoke real contra Postgres: `?institution=UCR` → 6 tutores y campo `institution` en el JSON.
  - **Nota (deuda preexistente, NO introducida aquí):** `has-pending-model-changes` reporta drift porque `AuraLearnDbContext.HasData` usa collection expressions (`[...]`) y el snapshot guarda `new List<string> { … }`; EF lo interpreta como cambio de seed en `subjects`. Sin impacto en runtime.

## v0.15.0 — 2026-12-01

- **feat(web):** cambio de marca visible de **AuraLearn → TutHoras** (ADR-011).
  - **Alcance:** solo capa de presentación de `web/` — `metadata` de `app/layout.tsx` y `app/postular`, header (`SiteHeader`/`Logo`), footer, hero-CTA, login, registro, checkout (SINPE/IBAN), paneles admin/tutor/estudiante, onboarding y comentarios de tokens (`globals.css`, `lib/api.ts`). Monograma del logo `A` → `T`.
  - **Nombres legales incluidos:** `TutHoras Costa Rica`, `TutHoras Centroamérica S.A.`, `© TutHoras, S.A.`
  - **Sin cambios:** namespaces `AuraLearn.*`, `AuraLearn.slnx`, carpetas, CI/Docker, `AUTH_STORAGE_KEY = "auralearn.auth"` (renombrarla forzaría logout masivo), `metadataBase` (`https://auralearn.cr`) y `favicon.ico`.
  - **Tests:** `npm run lint` (0 errores, 10 warnings preexistentes) + `npx tsc --noEmit` limpio.

## v0.14.1 — 2026-12-01

- **fix(api):** CORS del API desplegado en Vercel bloqueaba las llamadas autenticadas del panel admin.
  - **Síntoma:** `Request header field authorization is not allowed by Access-Control-Allow-Headers in preflight response` desde `https://tutorias-web.vercel.app`.
  - **Causa:** Vercel responde los `OPTIONS` en el **edge** y no los reenvía al contenedor, así que el `AllowAnyHeader()` de `Program.cs` no aplica en producción; `api/vercel.json` es la única fuente de verdad.
  - **Arreglo:** `source` `/api/(.*)` → `/(.*)` (incluye fotos y documentos) y `Authorization` en `Access-Control-Allow-Headers`; `Access-Control-Max-Age: 86400`. `ACAO` sigue con origen exacto (con `Allow-Credentials: true`, `*` es inválido).
  - **Verificado en el deploy:** preflight `204` con `Authorization` permitido, un solo `Access-Control-Allow-Origin` y origen ajeno sin `ACAO`. ERR-BE-010.
  - **Docs:** `deploy-guide.md` paso 3.4 exige actualizar dominio en **dos** sitios (`Cors__Origins` y `vercel.json`).
