# Contexto — Buscador de portada, perfil del tutor y checkout

**Fecha:** 2026-12-08 · **Versión:** 0.34.0

## Pedido del usuario

1. El buscador de la portada redirigía a `/tutores` **sin** los criterios que el
   usuario había escrito.
2. En el perfil público del tutor había datos inventados: badge «En Línea», «tasa
   de asistencia 99.4 %», «tiempo de respuesta <15 min», «12 Años de Cátedra» y
   un bloque «Enfoque pedagógico» con tres pasos escritos en el JSX. También
   había una tarjeta «¿Requieres un horario especial?» que no hacía nada.
3. La zona horaria del perfil estaba escrita a mano («Hora San José - UTC-6») y
   no coincidía con `tutors.timezone_id`.
4. El checkout mostraba un icono genérico en lugar de la foto del tutor, el
   contador de la ventana de pago se pintaba como `mm:00` con un cero fijo y se
   refrescaba cada 30 s, el titular y el motivo del SINPE estaban escritos a mano
   en el JSX y el textarea de «temas de la sesión» no se guardaba.

## Hallazgos de la exploración

| Punto | Estado previo |
|---|---|
| `HeroSearchCard` | `<form onSubmit={preventDefault}>`, inputs sin `name`, CTA `<Link href={submitHref}>` fijo. `levelOptions` del CMS no tenía contrapartida en el backend (`Tutor` no tiene nivel; GOTCHA-053). |
| `/tutores` | `TutoresDirectory` con `useState(DEFAULT_FILTERS)`: no leía ningún parámetro. |
| Vocabulario | API: `query`, `institution`, `minRating`, `priceMin`, `priceMax`, `availability`, `page`, `pageSize`. `AvailabilityWindow`: `Cualquiera \| Hoy \| Esta semana \| Fines de semana`. El CMS usaba «Hoy mismo». |
| Perfil | KPIs y metodología hardcodeados en `tutor-profile-header.tsx` y `tutor-detail-view.tsx`. `Tutor.TimeZoneId` existía pero **no** viajaba en `TutorDto`. |
| Editor | `PUT /api/tutors/me/profile`, `UpdateTutorProfileRequest` posicional (GOTCHA-038). |
| Checkout | `useTutor()` ya daba `photoUrl`; `minutesLeft` con floor y tick de 30 s; `payment?.receptorPhone ?? "88888888"`; `PaymentInfoDto` solo traía el número. |
| Temas | Textarea sin estado; no existía columna ni endpoint. |

## Decisiones acordadas con el usuario

1. Alcance **web + api**; la app Flutter queda como pendiente (lee los campos
   nuevos como opcionales).
2. El select «Nivel» **se elimina** de la portada en lugar de inventar una
   columna `level` en `tutors`.
3. Enfoque pedagógico: título + 3 pasos (título + descripción) + un interruptor
   que oculta los tres.
4. Zona horaria: **solo etiqueta**; no se parametriza el formateo del motor de
   reserva ni `lib/time.ts` (riesgo alto de regresión).
5. Config SINPE en **tabla singleton**, sembrada desde `Sinpe__ReceptorPhone`; el
   fail-fast de arranque se conserva.
6. Ocultar reseñas afecta **solo** la sección del perfil; el rating del header y
   el orden del directorio no cambian.
