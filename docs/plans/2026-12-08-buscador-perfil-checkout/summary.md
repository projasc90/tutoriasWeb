# Resumen — Buscador de portada, perfil del tutor y checkout (0.34.0)

## Qué cambió

### Buscador de la portada → directorio filtrado
El hero ya no es decorativo: envía `query` y `availability` a `/tutores`
conservando la query y el hash del `submitHref` que configura el Admin. El
directorio lee `searchParams` en el servidor (`parseFilters`) y arranca con los
filtros aplicados; al cambiarlos reescribe la URL, así que el resultado es
compartible. Los chips de materias frecuentes ahora filtran de verdad.

El select de «Nivel» se eliminó: `Tutor` no tiene esa columna y el backend nunca
filtró por nivel, así que era un control que prometía algo inexistente
(GOTCHA-053). El DTO y el JSON del CMS lo conservan por compatibilidad.

### Perfil público: fuera los datos inventados
- Badge «En Línea» y KPIs «99.4 % de asistencia» / «<15 min de respuesta»: eran
  literales en el JSX. El KPI strip queda con los dos datos reales (rating y
  sesiones calificadas).
- «12 Años de Cátedra»: eliminado.
- «Enfoque pedagógico»: ahora lo escribe el tutor (título + hasta 3 pasos con
  título y descripción) y puede ocultar el bloque sin perder el texto.
- «Mostrar reseñas»: interruptor del tutor; oculta solo la lista del perfil (el
  rating del header y el orden del directorio siguen).
- «¿Requieres un horario especial?»: eliminado (el botón no hacía nada).
- Zona horaria: bajo «3. Horarios Disponibles» se muestra la etiqueta real de
  `tutors.timezone_id` (`timeZoneLabelOf`), no «Hora San José - UTC-6`.

### Checkout
- Foto real del tutor (antes un icono de persona).
- Contador de la ventana de pago en `mm:ss` real, con tick de 1 s y `role="timer"`
  (antes `mm:00` fijo y refresco cada 30 s).
- SINPE configurable por Admin: número, titular y motivo salen de la tabla
  `sinpe_account`; se acabaron el `?? "88888888"` y los literales del JSX.
- Teléfono emisor: 8 dígitos, prefijo `+506` fijo y placeholder `87654321`.
- «Temas de la sesión» se persiste (`reservations.topics`, endpoint propio) y el
  tutor lo ve en `/tutor/sesiones` junto a la materia y el nombre del alumno.

## Archivos clave

| Área | Archivos |
|---|---|
| Modelo | `api/AuraLearn.Domain/Entities/{Tutor,Reservation,SinpeAccount}.cs`, `AuraLearnDbContext.cs`, migración `20261209053819_AddProfileCustomizationAndSinpeAccount` |
| Contrato perfil | `Dto/{TutorDto,TutorProfileDto,ApproachItems}.cs`, `Services/{TutorService,TutorProfileService}.cs` |
| Contrato SINPE | `Dto/SinpeAccountDto.cs`, `Services/SinpeAccountService.cs`, `Interfaces/ISinpeAccountRepository.cs`, `Persistence/SinpeAccountRepository.cs`, `Controllers/SinpeAccountController.cs` |
| Reservas | `Dto/ReservationDto.cs` (`Topics`, `UpdateReservationTopicsRequest`, `PaymentInfoDto`), `Services/ReservationService.cs` (`UpdateTopicsAsync`, `ResolveSinpeAsync`) |
| Perfil UI | `components/tutor/{tutor-profile-header,tutor-detail-view,booking-engine}.tsx`, `components/tutor/profile/approach-editor.tsx`, `profile-form.tsx` |
| Checkout | `components/checkout/{order-summary,timer-banner,booking-details,payment-method-card}.tsx`, `app/checkout/[id]/page.tsx`, `hooks/use-sinpe-account.ts` |
| Admin | `app/admin/sinpe/page.tsx`, `components/admin/sinpe-account-form.tsx` |
| Buscador | `components/landing/hero-search-card.tsx`, `lib/tutores/search-params.ts`, `app/tutores/page.tsx`, `components/tutores/tutores-directory.tsx` |

## Deuda que deja este cambio

1. **App Flutter**: `checkout_screen.dart` sigue con `88888888` y
   `AURALEARN-TUTORIA`; debe consumir `/api/sinpe-account`. Tampoco edita la
   metodología ni muestra los temas.
2. **Conversión de zona horaria**: la etiqueta es real, pero el motor de reserva
   y `lib/time.ts` siguen formateando en `America/Costa_Rica`.
3. **`/tutores` ya no es estático**: al leer `searchParams` pasa a render dinámico.
4. **Seed sin metodología**: los 12 tutores de ejemplo quedan sin pasos (antes
   mostraban tres textos falsos); el bloque solo aparece cuando el tutor lo
   configura.
