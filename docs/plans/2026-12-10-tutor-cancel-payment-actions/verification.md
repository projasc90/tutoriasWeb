# Verificación — Cancelación del tutor y acciones de la cola de pagos

**Fecha:** 2026-12-10 · **Versión:** 0.39.0 → 0.40.0

## Gate ejecutado

| Comando | Resultado |
|---------|-----------|
| `cd api && dotnet build` | **0 errores**, 12 avisos NU1902/NU1903 ya existentes (dependencias) |
| `cd api && dotnet test` | **518 correctas**, 0 con error, 8 omitidas (integración sin `AURALEARN_TEST_POSTGRES`) |
| `cd api && dotnet ef migrations script …` | SQL generado = `ALTER TABLE reservations ADD cancellation_reason character varying(500);` únicamente |
| `cd web && npm run lint` | **0 errores**, 8 avisos previos (no relacionados con este cambio) |
| `cd web && npx tsc --noEmit` | Limpio |
| `cd web && npx next build --webpack` | Compila y prerenderiza (`/tutor/sesiones`, `/estudiante/reservas`, `/admin/pagos` OK) |

> El `prebuild` (`scripts/check-env.mjs`) exige `NEXT_PUBLIC_API_URL`; el build se corrió
> con una URL pública simulada. **No es un fallo del cambio**: sin `.env.local` completo
> ningún build de producción arranca.

## Tests nuevos (7)

En `api/tests/AuraLearn.Tests/ReservationServiceTests.cs`:

1. `CancelByTutor_reserva_inexistente_NotFound`
2. `CancelByTutor_de_otro_tutor_Forbidden`
3. `CancelByTutor_motivo_corto_Invalid`
4. `CancelByTutor_estado_terminal_Conflict`
5. `CancelByTutor_confirmada_reembolsa_integro_al_estudiante`
6. `CancelByTutor_pendiente_de_pago_no_reembolsa`
7. `CancelByTutor_confirmada_ya_vencida_Invalid`

Los 7 pasan. El caso 5 verifica además que el reembolso usa
`WalletEntryReason.TutorCancellationRefund` y que el motivo se guarda recortado y
llega en el DTO.

## Nota sobre `has-pending-model-changes`

`dotnet ef migrations has-pending-model-changes` responde «Changes have been made…».
**Es el drift preexistente** de los 12 tutores semilla (`approach_items`, `subjects`),
documentado en `20261209092125_AddWhiteboardSessions.cs` y en ADR-012. El scaffolder de
`AddReservationCancellationReason` volvió a proponer los mismos 12 `UpdateData` y se
descartaron, igual que en la migración anterior. La sincronía columna↔snapshot sí está
verificada: `cancellation_reason` aparece en el `.Designer.cs` y en
`AuraLearnDbContextModelSnapshot.cs`.

## Verificación manual pendiente (requiere entorno)

1. Tutor con sesión `Confirmed` futura → «Cancelar sesión» → motivo corto bloquea el
   botón; con motivo válido la card pasa a «Canceladas y expiradas» con el motivo y el
   monedero del estudiante sube el precio.
2. Sesión en «Por cerrar» (`Confirmed` vencida) → solo «Completar sesión», sin hueco.
3. `/admin/pagos` → Aprobar, Rechazar y el badge circular en la misma línea, alineados.
