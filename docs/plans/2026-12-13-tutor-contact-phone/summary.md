---
plan: 2026-12-13-tutor-contact-phone
status: completed
version: 0.47.0
---

# Resumen — Fee más pequeño y teléfono SINPE del tutor

## Entregado

1. **Fila del cargo de servicio en `text-label-sm`** en el motor de reserva y en el resumen del
   checkout, con el icono a 14 px: mismo tamaño que el texto de ayuda de la tarjeta.
2. **Teléfono de contacto/SINPE del tutor** (`tutors.phone`), obligatorio de 8 dígitos y
   normalizado, que se pide en el paso **Documentos** del alta, se edita en `/tutor/perfil`,
   aparece en las filas pendientes de `/admin/liquidaciones` y **precarga** el campo del giro, y
   el estudiante lo ve en sus reservas confirmadas.

## Recorrido del dato

| Momento | Dónde | Qué pasa |
|---|---|---|
| Alta | `SubmitTutorApplicationRequest.Phone` | Obligatorio; `TutorPhone.Normalize` lo deja en 8 dígitos |
| Perfil | `UpdateTutorProfileRequest.Phone` | Mismo validador; el tutor lo edita |
| Liquidación | `PendingTutorPayoutDto.TutorPhone` | El Admin lo ve y el diálogo lo precarga (editable) |
| Reserva | `ReservationDto.TutorPhone` | Solo con estado `Confirmed`/`Completed` |

## Decisiones clave

- **Una sola regla de teléfono** (`TutorPhone.Normalize`/`IsValid`) para los dos validadores y los
  servicios: tres copias habrían divergido.
- **`Phone` como propiedad `init`** en los DTOs posicionales: no rompe las construcciones
  existentes ni los tests.
- **Filtrado en el servidor**, no solo en la UI: `ToDto` anula el número si la reserva no está
  pagada, así no viaja en la caché del navegador de un estudiante que nunca completó el pago.
- **El catálogo público no lo expone**: `TutorDto` no se tocó y se verificó que
  `GET /api/tutors` no devuelve `"phone"`.
- `tutor_payout_batches.phone` **conserva su significado** (teléfono del comprobante del giro);
  solo cambia que ahora se precarga desde el perfil.

## Archivos tocados

- **Domain**: `Tutor` (`Phone`).
- **Application**: `TutorPhone` (nuevo), `TutorApplicationService`, `TutorProfileService`,
  `TutorPayoutService`, `Dto/{TutorApplicationDto,TutorProfileDto,TutorPayoutDto,ReservationDto}`,
  `Interfaces/ITutorPayoutRepository`.
- **Infrastructure**: `AuraLearnDbContext` (columna `phone`), `TutorPayoutRepository`, migración
  `20261213082202_AddTutorPhone`.
- **Web**: `booking-engine.tsx`, `checkout/order-summary.tsx`,
  `onboarding/{step-documents,onboarding-wizard,step-review}.tsx`,
  `tutor/profile/profile-form.tsx`, `admin/payout-dialog.tsx`, `admin/liquidaciones/page.tsx`,
  `estudiante/reservas/page.tsx`, tipos en `lib/api.ts`, `lib/types/{tutor-application,tutor-profile}.ts`.
- **Tests**: `TutorPhoneTests` (nuevo) + casos en tres suites existentes.

## Deuda asumida

- **Tutores existentes sin número**: al guardar su perfil recibirán un error de validación hasta
  que lo añadan. Es intencional (el giro lo necesita), pero conviene avisarles por correo antes
  de desplegar.
- El Admin **no** puede editar el teléfono del tutor desde `/admin/tutores` todavía: solo el tutor
  o el campo libre del giro.
- `text-headline-md` sigue sin existir en `globals.css` (el total a pagar se pinta a 16 px). No se
  tocó en esta tanda.
