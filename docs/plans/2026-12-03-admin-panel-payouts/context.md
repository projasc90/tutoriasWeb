---
plan: 2026-12-03-admin-panel-payouts
status: completed
version: 0.23.0
---

# Contexto — Panel Admin completo + liquidación al tutor

## Solicitud original

1. El Admin debe ver sus opciones en un menú con submenús, incluyendo las del tutor.
2. El Admin puede ver la lista de estudiantes y tutores, **desactivar** la cuenta o **editar** datos.
3. Las sesiones completadas del tutor deben **girarse por SINPE** con comprobante y número, como el pago de los estudiantes. El giro **descuenta del monedero** del tutor. Puede ser por sesión o por selección múltiple con **total**, comprobante y marcado como girado.

## Decisiones acordadas con el usuario

| Pregunta | Respuesta |
|---|---|
| Botón de sesión del header | **Sin cambios**: ya muestra nombre y, en el desplegable, el rol («Administrador») |
| Estructura del menú Admin | **Dos grupos**: «Administración» + «Mi panel de tutor» |
| Opciones de tutor para el Admin | **Funcionan de verdad**: el backend acepta `Admin` donde hoy exige `Tutor` |
| «Desactivar cuenta» | Bloquea login + oculta del catálogo + **invalida sesiones vigentes** + reactivable |
| Comprobante del giro | Número + monto + teléfono **y archivo** (PDF/JPG/PNG) |
| Comisión | **Configurable**, default **10 %**, en `booking_rules` |
| Sesiones ya completadas | **No** se recalculan retroactivamente |
| Datos editables | Nombre, rol, datos del tutor (precio, institución, bio, materias). **Email no** (rompe el vínculo con Google) |
| Registro del giro | **Entidad de lote** + líneas por reserva |
| Efecto contable | Crédito neto al completar → **débito del neto al girar** |

## Hallazgos del código previo

- `ReservationService.CompleteAsync` acreditaba el **100 %** en **dos `SaveChanges` sin transacción** y `wallet_entries` no tenía unique por reserva: un doble clic podía pagar dos veces.
- No existía ni entidad, ni endpoint, ni UI de liquidación; solo el valor `TutorPayout` del enum.
- El comprobante SINPE del estudiante **no sube archivo** (el dropzone del checkout es UI muerta).
- `IFileStorage` estaba cableado a `(Guid tutorId, TutorDocumentKind kind)`.
- No existía `web/app/admin/layout.tsx` ni `AdminSubnav`; cada página admin repetía `<SiteHeader />`.
- `User` no tenía estado de cuenta ni borrado.
