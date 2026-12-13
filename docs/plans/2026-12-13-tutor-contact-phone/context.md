---
plan: 2026-12-13-tutor-contact-phone
status: completed
version: 0.47.0
---

# Contexto — Fee más pequeño y teléfono SINPE del tutor

## Solicitud original

1. Donde se muestra el **fee**, hacer el texto más pequeño, como el que está arriba del día
   seleccionado.
2. Cuando el tutor crea el perfil, en la sección de **documentos**, añadir un campo para el
   **número de teléfono de contacto/SINPE**; poder modificarlo en la pantalla de perfil;
   mostrarlo en los datos cuando el **Admin liquida** sesiones; y que el **estudiante** lo vea
   en la reserva confirmada.

## Decisiones acordadas con el usuario

| Pregunta | Respuesta |
|---|---|
| ¿Obligatorio? | **Sí para altas nuevas** (y al guardar el perfil) |
| ¿Formato? | **8 dígitos de Costa Rica**, normalizado («8888-1234» → `88881234`) |
| ¿Dónde lo ve el estudiante? | **Solo en reservas `Confirmed`/`Completed`** |

## Hallazgos del código previo

- La fila del cargo usaba `text-body-md` (14 px) mientras el texto de ayuda de la misma tarjeta
  usa `text-label-sm` (11 px). En `OrderSummary` la fila ni declaraba tamaño: lo heredaba.
- `Tutor` **no tenía teléfono** y `User` tampoco. El número que se guarda hoy en un giro
  (`tutor_payout_batches.phone`) lo escribe el Admin a mano en cada pago.
- El alta pide datos personales en el **paso Perfil** (`web/components/onboarding/step-profile.tsx`)
  y solo archivos en el de Documentos. El usuario pidió el teléfono en Documentos, y ahí va
  (junto a la identidad), viajando en la misma postulación.
- El DTO de la reserva no exponía ningún contacto del tutor: `PaymentInfoDto.ReceptorPhone` es
  la cuenta SINPE **de la plataforma**, no del docente.
- `text-headline-md` se usa en el Total a pagar pero **no existe** en `globals.css`: no genera
  CSS y el número cae a 16 px.
