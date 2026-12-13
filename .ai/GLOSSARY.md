---
id: glossary
priority: 3
loadWhen: duda-de-dominio
maxLines: 100
---

# Glosario — TutHoras

## Dominio de negocio

| Término | Definición |
|---------|------------|
| **Tutoría** | Sesión 1-a-1 online entre un estudiante y un tutor verificado, con pizarra digital. |
| **Tutor** | Docente de colegio, universitario o profesional verificado que imparte tutorías. Rol `TUTOR`. |
| **Estudiante** | Usuario que reserva y paga sesiones. Rol `ESTUDIANTE`. |
| **Admin** | Usuario con permisos de gestión de plataforma. Rol `ADMIN`. |
| **Identidad externa** | Cuenta de un proveedor (hoy solo **Google**) vinculada a un `User` por `(external_provider, external_subject)`. El subject es el `sub` de Firebase, estable aunque el email cambie. |
| **ID token de Firebase** | JWT RS256 que emite Firebase Auth para el usuario de Google (`iss`/`aud` = proyecto `tuthoras`). Es la **prueba de identidad** que valida el backend; no es la sesión de la app. |
| **Vinculación de cuenta** | Enlazar un login de Google con un `User` existente por email verificado, conservando rol, contraseña e historial. Ocurre al primer login con Google de una cuenta creada con contraseña. |
| **Verificación de credenciales** | Proceso de revisión de atestados y títulos del tutor contra el registro de su institución (colegio o universidad). |
| **Atestado** | Certificado de antecedentes/acreditación profesional presentado por el tutor. |
| **SINPE Móvil** | Sistema de pagos instantáneos de Costa Rica; método principal de pago en colones. |
| **Cuenta SINPE** | Datos que la plataforma publica al estudiante para pagar: **número receptor** (8 dígitos), **nombre del titular** y **motivo** del pase. Viven en la fila única `sinpe_account` y los edita el Admin en `/admin/sinpe`. |
| **Motivo del SINPE** | Texto que el estudiante debe escribir en la descripción del pase (por defecto `AURALEARN-TUTORIA`). Se configura junto con la cuenta. |
| **Teléfono emisor** | Número de 8 dígitos desde el que el estudiante ejecutó el pase; es opcional y queda en `reservations.comprobante_phone` para auditoría. |
| **Teléfono del tutor** | Número de contacto y de cobro (SINPE Móvil) del docente, 8 dígitos (`tutors.phone`). Obligatorio en el alta y en el perfil; el Admin lo usa para girar la liquidación y el estudiante lo ve en sus sesiones pagadas. **No** es el teléfono emisor del comprobante ni la cuenta SINPE de la plataforma. |
| **Comprobante SINPE** | Notificación/receipt de la transferencia; el backend valida su firma digital. |
| **Comisión de plataforma** | Porcentaje (0-50 %, default 10) que se **retiene al tutor** al completar la sesión (`booking_rules.platform_commission_percent`). Vive en el ledger como diferencia entre `PriceCrc` y el neto acreditado; nunca se recalcula. |
| **Cargo de servicio** | Monto **fijo en colones** que se **suma al total del estudiante** (`booking_rules.platform_fee_crc` + `platform_fee_description`). Es ingreso de la plataforma, no del tutor; se cobra **una vez por compra** y queda congelado en `reservations.platform_fee_crc`. Sin monto, ni la página de reserva ni el checkout lo muestran. |
| **Página legal** | Texto de `/terminos` y `/privacidad`, editable por el Admin. Vive en `landing_settings` como `legal.terms` / `legal.privacy` (`title`, `sections[{heading, paragraphs, bullets}]`, `updatedAt`). El número de sección lo genera el render y la `updatedAt` la sella el servidor **solo cuando esa página cambia**. |
| **Firma digital** | Validación criptográfica/administrativa del comprobante SINPE para acreditar el pago. |
| **Slot** | Espacio horario reservable en la agenda del tutor; motor de reservas garantiza exclusividad. |
| **Reserva** | Operación que bloquea un slot, valida pago y confirma la sesión. |
| **Pizarra digital** | Lienzo colaborativo en tiempo real durante la sesión. |
| **Canal de sesión** | Enlace de la videollamada de una reserva **confirmada**. Hoy es un evento de Google Calendar con conferencia de Meet (`hangoutsMeet`), creado por la **cuenta de plataforma** al confirmar el pago (ADR-017). Vive en `reservations.meet_link`; puede faltar si Google falló y el tutor lo regenera. |
| **Cuenta de plataforma** | Cuenta de Google dedicada (`agenda@…`) que organiza todos los eventos de Meet; el backend acuña access tokens desde su `refresh_token`. No es la cuenta del tutor ni la del estudiante, y no requiere que el usuario conecte nada. |
| **Ventana de entrada** | Margen de la UI para entrar a la sala: 15 min antes del inicio a 30 min después del fin (`web/lib/sessions.ts`). Es **solo UX**: el enlace de Meet es válido fuera de ella. |
| **Garantía 15'** | Si en los primeros 15 minutos el enfoque no encaja, se reasigna o reembolsa. |
| **Reprogramación** | Cambio de horario implementado como cancelar + crear nueva reserva (decisión 2026-10-01): sin PATCH reschedule para no desincronizar el comprobante pagado. Con ≥12 h de anticipación la cancelación acredita el monedero. |
| **Monedero** | Saldo acreditado en la cuenta del estudiante tras cancelaciones. |
| **Institución** | Colegio o universidad de procedencia del tutor. Campo `institution` del contrato (la columna física sigue llamándose `university`, ver ADR-012). |
| **Nivel académico** | Colegio (Secundaria), Bachillerato Internacional (IB), Examen de Admisión (PAA), Grado, Posgrado. **No** es un atributo del tutor: el directorio no filtra por nivel y el buscador de la portada ya no lo ofrece. |
| **Enfoque pedagógico** | Bloque del perfil público con un **título** y hasta **3 pasos** (título + descripción) que escribe el tutor (`tutors.approach_*`). Puede ocultarse sin borrar el texto (`ApproachHidden`). |
| **Temas de la sesión** | Texto libre (≤300) que el estudiante escribe en el checkout sobre qué quiere resolver. Vive en `reservations.topics` y el tutor lo ve en `/tutor/sesiones`. No confundir con **materia** (`reservations.subject`), que es obligatoria y debe ser una que imparta el tutor. |
| **PAA** | Prueba de Aptitud Académica (admisión UCR/TEC). |

## Técnicos

| Término | Definición |
|---------|------------|
| **Monorepo** | Repositorio único con subproyectos `api/`, `web/`, `portal/`, `design/`. |
| **base-nova** | Estilo del sistema de componentes shadcn usado en `web/`, sobre `@base-ui/react`. |
| **MD3 / Material 3** | Sistema de diseño cuyos tokens (color, tipografía, radio) viven en `web/app/globals.css`. |
| **Material Symbols** | Fuente de iconos de Google cargada por `web/components/material-icon.tsx`. |
| **Testing gate** | Conjunto mínimo de validaciones obligatorias post-cambio (ver `PROTOCOLS.md`). |
| **ADR** | Architecture Decision Record; índice en `.ai/ADR_LOG.md`. |
| **Rollback manual** | Pasos comentados dentro de la migración/script para revertir sin tooling. |
| **docs/plans/** | Metodología por fases: context, plan, verification, summary. |
| **Carga base** | `CONTEXT_INDEX.md` + `CURRENT_STATE.md` + `AI_CONTEXT.md` (siempre). |
