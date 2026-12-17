---
id: project-map
priority: 3
loadWhen: crear-utilidades-o-buscar-ubicacion
maxLines: 90
---

# Project Map — TutHoras

Mapa semántico del monorepo: dónde vive cada cosa y quién es responsable de qué.

```
tutoriasWeb/  (monorepo raíz)
│
├── Instrucciones.md        # Prompt origen del sistema de gobernanza (solo lectura)
├── README.md               # Arquitectura general del monorepo (humano)
├── .ai/                    # Memoria externa del agente (ver CONTEXT_INDEX.md)
├── docs/plans/             # Artefactos context/plan/verification/summary
├── docs/manual/            # 📖 Manual de usuario (md + capturas + PDF) — paquete npm aislado
├── docs/ops/               # Runbook de despliegue y matriz de secretos
├── .github/                # Gobernanza del agente
│
├── api/                    # ⚙️ Backend .NET 10 — ACTIVO (ADR-003, 2026-09-28)
│   ├── AuraLearn.sln       #    Solución: Api → Application → Domain
│   ├── AuraLearn.Api/      #    Program.cs (DI/JWT/CORS/storage), Controllers/, appsettings.json
│   ├── AuraLearn.Application/  # Dto/, Interfaces/ (puertos: repos + IFileStorage), Services/ + FluentValidation
│   ├── AuraLearn.Domain/   #    Entities/{Tutor,TutorDocument}.cs, Enums/{Role,VerificationStatus,TutorDocumentKind}.cs
│   ├── AuraLearn.Infrastructure/  # Persistence/ (DbContext Npgsql, repos, LocalFileStorage), Integrations/ (GoogleCalendarMeetingScheduler), Configuration/ (resolutores de conexión, Blob, JWT, Firebase, GoogleCalendar, CORS), Migrations/
    │   └── tests/AuraLearn.Tests/     # xUnit + NSubstitute (AuthService, TutorApplicationService, validadores)
│
├── portal/                 # 🌐 Portal público — RESERVADA (.gitkeep)
│
├── app/                    # 📱 App Flutter nativa (Android + iOS) — ACTIVA (ADR-023)
│   ├── pubspec.yaml        #    Versión SEMVER propia + dependencias (Riverpod, go_router, dio, firebase_auth)
│   ├── analysis_options.yaml #  flutter_lints + reglas estrictas
│   ├── lib/main.dart       #    runApp + ProviderScope
│   ├── lib/app.dart        #    MaterialApp.router (tema MD3, locale es_CR)
│   ├── lib/core/           #    config/ network/ storage/ router/ theme/ formatters/ widgets/
│   ├── lib/features/       #    auth/ catalogs/ shell/ tutors/ reservations/ checkout/ wallet/ reviews/ profile/
│   └── test/               #    Unit + widget tests (espejo de lib/)
│
├── design/                 # 🎨 Assets de diseño
│   ├── brand/              #    Arte de marca (tuthoras-icon.png: fuente de los faviconos)
│   └── stitch/             #    Exports HTML de Stitch (AuraLearn.html), referencia visual
│
└── web/                    # 🖥️ Frontend Next.js — ACTIVO
    ├── AGENTS.md           # Advertencia: Next.js 16 difiere de datos de entrenamiento
    ├── CLAUDE.md           # Alias de AGENTS.md
    ├── package.json        # v0.20.0 SEMVER — fuente de versiones del stack frontend
    ├── tsconfig.json       # strict, alias @/* → ./*
    ├── next.config.ts      # Config Next (mínima hoy)
    ├── .env.example        # Documentación de NEXT_PUBLIC_API_URL (.env.local ignorado)
    ├── app/
    │   ├── layout.tsx      # Root layout: fuente Plus Jakarta Sans, MaterialSymbols, metadata es_CR
    │   ├── globals.css     # Tokens Material 3 light (@theme inline) + escala tipográfica MD3
    │   ├── page.tsx        # Landing: lee landing_settings (ISR 60 s) y renderiza por orden/visibilidad
    │   ├── tutores/page.tsx# Directorio (client) — consume useTutors → GET /api/tutors (datos reales)
    │   ├── tutores/[id]/page.tsx  # Perfil + motor de reserva + listado real de reseñas (paginado)
    │   ├── checkout/[id]/page.tsx # Checkout SINPE (polling 3 s, formulario comprobante)
    │   ├── mis-tutorias/page.tsx  # Panel estudiante: reservas, monedero, cancelar/reprogramar
    │   ├── estudiante/perfil/page.tsx # Mi perfil del estudiante (nombre + teléfono opcional, PATCH /api/auth/me)
    │   ├── tutor/sesiones/page.tsx       # Panel tutor: sesiones agrupadas (por pagar/próximas/completadas/canceladas)    │   ├── tutor/monedero/page.tsx       # Monedero del tutor: saldo, devengado, girado y liquidaciones recibidas
    │   ├── tutor/disponibilidad/page.tsx # Editor de franjas semanales (PUT)
    │   ├── tutor/layout.tsx      # Layout /tutor/*: SiteHeader + TutorSubnav (Perfil·Disponibilidad·Sesiones·Monedero)
    │   ├── tutor/page.tsx        # Índice /tutor → redirect a /tutor/perfil
    │   ├── tutor/perfil/page.tsx # Mi perfil de tutor: datos de alta + estado de verificación
    │   ├── tutores/[id]/page.tsx     # Perfil + motor de reserva (1-4 horas continuas, un solo pago)
    │   ├── admin/layout.tsx       # Chrome del panel Admin: SiteHeader + AdminSubnav (6 secciones)
    │   ├── admin/pagos/page.tsx   # Cola de comprobantes (aprobar/rechazar)
    │   ├── admin/liquidaciones/page.tsx # Giro al tutor por SINPE: pendientes + historial
    │   ├── admin/usuarios/page.tsx # Usuarios: editar nombre/rol, perfil de tutor, desactivar/reactivar
    │   ├── admin/estudiantes/page.tsx # Redirect de compatibilidad → /admin/usuarios
    │   ├── admin/landing/page.tsx # Editor del contenido del sitio (portada + /postular + chrome) en dos columnas
    │   ├── admin/tutores/page.tsx # Cola de postulaciones (aprobar/rechazar)
    │   ├── postular/page.tsx# Onboarding del profesor (server, ISR 60 s) — propuesta de valor desde el CMS + wizard client
    ├── components/
    │   ├── ui/toast.tsx          # Toasts globales (@base-ui/react/toast) + ToastProvider
    │   ├── material-icon.tsx # MaterialIcon + MaterialSymbols (carga única de fuentes)
    │   ├── auth/           # GoogleSignInButton («Continuar con Google» en /login, /registro,
    │   │                   # /postular) y user-menu (avatar + nombre + rutas por rol + logout,
    │   │                   # desplegable del header con cierre por Escape/clic fuera/ruta)
    │   ├── landing/        # Secciones landing con props tipadas (sin copy hardcodeado):
    │   │                   # hero + hero-search-card (client), trust-strip, rigor, disciplines,
    │   │                   # faq, final-cta, footer, site-header (SiteHeader + chrome opcional),
    │   │                   # brand-logo (marca de landing_settings: header, footer, /login, /registro),
    │   │                   # section-eyebrow (eyebrow/título/subtítulo reutilizables)
    │   ├── admin/landing/  # Editor del contenido: content-sidebar (menú de 12 bloques),
    │   │                   # postular-editor, chrome-editor (destinos sugeridos + visibilidad
    │   │                   # por enlace), fields (TextField, HrefField, ToggleField, ItemList),
    │   │                   # icon-picker y section-editors-{top,middle,bottom} (hero: imagen + toggles)
    │   └── onboarding/      # Wizard /postular (5 pasos): onboarding-wizard (orquestador + submit
    │                       # JSON + uploads + reintento), step-account, step-profile, step-subjects,
    │                       # step-documents (subida título/certificaciones/identificación),
    │                       # step-review, confirmation, shared (Stepper/Field/inputClass)
    │   └── ui/             # Primitivas shadcn base-nova sobre @base-ui/react:
    │                       # accordion, avatar, badge, button, card, input,
    │                       # navigation-menu, separator, sheet
    │   ├── tutor/profile/profile-photo-card.tsx # Foto de perfil (preview + reemplazar)
    │   ├── tutor/tutor-rating.tsx  # TutorRating (insignia «Nuevo» con 0 reseñas) + StarRow
    │   ├── reviews/        # Flujo de calificación: star-rating-input (radios 1-5),
    │   │                   # review-dialog (modal estrellas + comentario opcional)
    │   ├── sessions/       # join-session: bloque «Sala de la sesión» (Meet) con estados
    │   │                   # abierta / aún no abre / finalizada y «Generar enlace» (tutor)
    │   ├── tutor/documents/ # DocumentsManager (/tutor/documentos): agregar títulos/certs,
    │   │                   # ID con candado si Verified, contadores n/5
    │   ├── tutor/profile/   # Panel perfil tutor: tutor-subnav (tabs /tutor/*),
    │   │                   # profile-form (alta editable + barra sticky),
    │   │                   # profile-status-card (estado de verificación)
    │   ├── estudiante/profile/student-profile-form.tsx # Perfil del estudiante (nombre + teléfono opcional)
    │   └── institutions/institution-multi-select.tsx # Selector múltiple de centros educativos (1-5)
    ├── lib/
    │   ├── utils.ts        # Reexporta cn del paquete "cn"
    │   ├── subjects.ts     # normalizeSubject + suggestSubjectCorrection (espejo del backend)
    │   ├── documents.ts    # Validación de documentos compartida (wizard + portal)
    │   ├── api.ts          # Cliente HTTP tipado (fetchTutors, registerUser, loginUser,
    │   │                   # submitTutorApplication, fetchTutorApplicationStatus,
    │   │                   # fetchTutorProfile, updateTutorProfile, uploadTutorDocument,
    │   │                   # fetchTutorDocuments, fetchTutorDocumentBlobUrl) — espejo de los DTOs
    │   ├── auth.ts         # Sesión JWT en localStorage (expiración decodificada del token)
    │   ├── institutions.ts # tutorInstitutions/formatInstitutions (lista con fallback a institution)
    │   ├── firebase.ts     # Firebase Auth — solo Google; init perezoso desde NEXT_PUBLIC_FIREBASE_*
    │   ├── redirect.ts     # redirect interno seguro post-login (anti open-redirect)
    │   ├── filters.ts      # applySort — orden client-side (el filtrado es server-side)
    │   ├── reviews.ts      # canReview/canEditReview: espejo UX de la ventana de 1 h y 24 h
    │   ├── availability-occupancy.ts # Ocupación real del gestor de disponibilidad:
    │   │                   # ventana móvil 7 días + clave `${weekday}|HH:mm` en TZ del
    │   │                   # tutor (cruce con /api/reservations/tutor-sessions)
    │   ├── sessions.ts     # joinWindow: ventana 15 min antes / 30 min después (solo UX)
    │   ├── payments.ts     # PLATFORM_CURRENCY, ENABLED_PAYMENT_METHODS, crcToUsdReference
    │   ├── types/          # Tipos de dominio (Tutor, FilterState, SortOption, Mentor)
    │   │   ├── tutor.ts    #   espejo del DTO del backend .NET
    │   │   ├── tutor-application.ts # espejo de TutorApplicationDto.cs (postulación + documentos)
    │   │   ├── tutor-profile.ts     # espejo de TutorProfileDto.cs (perfil editable)
    │   │   ├── user-profile.ts    # espejo de AuthDto.cs (MyProfile + UpdateMyProfilePayload)
    │   │   ├── review.ts   #   espejo de ReviewDto.cs (Review, MyReview, PlatformRatingStats, payloads)
    │   │   └── mentor.ts   #   tipos de los mentores destacados de la landing
    │   ├── data/           # Constantes de filtro de la UI (los datos vienen de la API)
    │   │   ├── institutions.ts # Fuente única de instituciones (colegios + universidades, agrupadas)
    │   │   ├── tutors.ts   #   INSTITUTION_OPTIONS, LEVELS, AVAILABILITIES, RATINGS, DEFAULT_FILTERS
    │   │   └── mentors.ts  #   MENTORS de la landing (marketing estático)
    ├── hooks/
    │   ├── use-tutors.ts   # Hook de datos del directorio (estados, AbortController, debounce)
    │   ├── use-tutor-documents.ts # Subida de documentos de verificación (uploads secuenciales + fallos)
    │   ├── use-tutor-profile.ts # Perfil del tutor autenticado (GET/PUT me/profile + save)
    │   ├── use-my-profile.ts    # Perfil propio (GET /api/auth/me + PATCH vía useAuth.updateProfile)
    │   ├── use-tutor-reviews.ts # Reseñas públicas del tutor (paginación incremental)
    │   ├── use-my-reviews.ts   # Reseñas del estudiante (mapa reservationId → reseña)
    │   ├── use-user-avatar.ts  # Foto del header: perfil del tutor → foto de Google → iniciales
    │   └── use-tutor-application.ts # Hook de mutación de la postulación (idle/submitting/error/success)
    └── public/             # Assets estáticos (icons/: manifest + maskable), file.svg, next.svg…
```

## Responsabilidades clave

| Módulo | Responsabilidad | No hace |
|--------|-----------------|---------|
| `web/app/` | Rutas, metadata, composición de páginas | Lógica de negocio |
| `web/components/landing/` | Secciones de marketing y catálogo visual | Validaciones de negocio |
| `web/components/ui/` | Primitivas de UI reutilizables | Conocimiento del dominio |
| `web/components/auth/` | `GoogleSignInButton` (único botón de auth) | Validar identidad (lo hace el backend) |
| `web/components/material-icon.tsx` | Iconografía Material Symbols + carga de fuentes | — |
| `web/components/landing/brand-logo.tsx` | Monograma + nombre desde `landing_settings` (tamaños `sm`/`lg`) | Copy o assets de marca |
| `web/lib/tutores/search-params.ts` | Codec URL ↔ `FilterState` del directorio (`parseFilters`, `filtersToQueryString`, `normalizeAvailability`) | Reglas de negocio del catálogo |
| `web/components/checkout/` | Stepper, banner de cuenta regresiva (`mm:ss`), detalles con temas de la sesión, panel SINPE y resumen con foto del tutor | Validar pagos (lo hace el backend) |
| `web/app/admin/sinpe/` + `components/admin/sinpe-account-form.tsx` | Edición de la cuenta SINPE (número, titular, motivo) | Persistencia de configuración |
| `api/AuraLearn.Api` | HTTP surface: TutorsController (catálogo + GET por id), AuthController, TutorApplicationsController (postulación), TutorProfileController (GET/PUT me/profile del tutor autenticado), AdminTutorApplicationsController (decisión, rol Admin), SlotsController (ensure-ahead con horizonte de booking_rules), ReservationsController (crear/**block** de horas continuas/comprobante —con archivo obligatorio—/**comprobante/file** multipart/cancelar/complete/tutor-sessions/**meet**), ReviewsController (POST/PUT me reseña, GET mine y tutor/{id} público), AdminPaymentsController (cola + **descarga del comprobante del estudiante**, rol Admin), AdminUsersController (listado + cambio de rol + **edición/desactivación**, rol Admin), AdminTutorsController (listado con estado y métricas + edición del perfil, rol Admin), AdminPayoutsController (pendientes, historial, comprobante y registro del giro, rol Admin), **AdminRevenueController** (informe de ingresos: cargos de servicio + comisiones, rol Admin), TutorPayoutsController (ganancias del tutor, **Tutor,Admin**), WalletController, AvailabilityController (reglas del tutor, rol Tutor), BookingRulesController (GET público + PUT admin/booking-rules, rol Admin), SinpeAccountController (GET público `api/sinpe-account` + PUT `api/admin/sinpe-account`, rol Admin), TutorDocumentsController (POST/GET me/documents multipart; Verified agrega títulos/certs, ID 409 IDENTIFICATION_LOCKED), AdminTutorDocumentsController (descarga, rol Admin), TutorPhotosController (POST me/photo + GET {id}/photo público), WalletController, AuthController (register/login/**google**), JWT bearer, CORS, healthcheck | Reglas de negocio, acceso a datos |
| `api/AuraLearn.Application` | Casos de uso (TutorService, AuthService — login clásico + LoginWithGoogleAsync, TutorApplicationService — promueve rol a Tutor al aprobar, TutorProfileService, ReservationService — cancelación/ventana de pago desde booking_rules, **temas de la sesión** (`UpdateTopicsAsync`) y cuenta SINPE con fallback a `SinpeConfig`, **ReservationMeetCoordinator** — crea/borra el evento de Meet best-effort (nunca lanza), **ReviewService** — elegibilidad (Completed o EndAt+1h), edición 24 h, DisplayName y recomputo del rating del tutor, SlotAvailabilityService, AvailabilityService, BookingRulesService + UpdateBookingRulesValidator, **PlatformRevenueService** (informe de ingresos: agrega cargos y comisiones ya congelados), **SinpeAccountService + UpdateSinpeAccountValidator**, **ApproachItemsCodec** (serializa los pasos de metodología en `text[]`), SlotQueryService, SlotGenerationService, SinpeComprobanteValidator, TutorDocumentService — gate de documentos en DecideAsync, SubjectNormalizer, TutorPhotoService), DTOs, validación (FluentValidation), puertos (repos + IFileStorage + IBookingRulesRepository + IExternalIdentityVerifier + **IMeetingScheduler**) | Detalles de persistencia |
| `api/AuraLearn.Domain` | Entidades (Tutor, User, Slot, Reservation, WalletEntry, TutorAvailability, TutorAvailabilityException, TutorDocument, BookingRules — fila única de reglas de reserva, **SinpeAccount** — fila única con número/titular/motivo del pase, **Review** — 1 por reserva), enums, ReservationStateMachine | Dependencias externas (EF, HTTP) |
| `api/AuraLearn.Infrastructure` | EF Core (DbContext, repositorios), migraciones, `Configuration/` (conexión, Blob, **JwtSettings, FirebaseSettings, GoogleCalendarSettings, CorsSettings**), `Security/` (**FirebaseTokenVerifier** OIDC+JWKS, **FirebaseIdTokenValidator**), `Integrations/` (**GoogleCalendarMeetingScheduler** + `DisabledMeetingScheduler`, REST sin SDK) | Lógica de caso de uso |
| `api/tests/AuraLearn.Tests` | Unit tests de Application/Domain | — |
| `design/stitch/` | Referencia visual exportada | Código productivo (no copiar tal cual) |
| `design/brand/` + `web/scripts/generate-icons.mjs` | Fuente de marca y derivación de `favicon.ico`/`icon.png`/`apple-icon.png` (`npm run icons`) | Editar iconos a mano |

## Regla de actualización

Si cambia el ownership o la responsabilidad de un módulo (nueva carpeta, nueva app, migración de lógica), actualizar este archivo en el cierre de la tarea.
