---
plan: 2026-12-03-admin-panel-payouts
status: completed
version: 0.23.0
---

# Verificación — Panel Admin completo + liquidación al tutor

## Gate automatizado

| Comando | Resultado |
|---|---|
| `cd api && dotnet build` | 0 warnings, 0 errores |
| `cd api && dotnet test` | **339/339** (30 nuevos: 13 de comisión/liquidación + 10 de cuentas + 2 de cierre de sesión reescritos + 5 previos ajustados) |
| `cd web && npm run lint` | **0 errores**, 8 warnings preexistentes |
| `cd web && npx tsc --noEmit` | limpio |
| `cd web && npm run build` | OK (24 rutas); nuevas `/admin/usuarios`, `/admin/liquidaciones` y redirect `/admin/estudiantes` |
| `dotnet ef database update` | ambas migraciones aplicadas en `auralearn_dev` |

## Escenarios backend cubiertos por test

### Comisión (`TutorCommissionTests`)
- 10 % de ₡14.500 → ₡13.050 acreditados.
- 20 % de ₡20.000 → ₡16.000.
- Redondeo al colón (₡9.999 con 10 % → comisión ₡1.000, neto ₡8.999).
- Comisión negativa → tratada como 0; > 50 % → acotada a 50 %.
- Precio 0 o negativo → no genera liquidación.
- El validador de reglas rechaza `-1` y `51`.

### Liquidación (`TutorPayoutServiceTests`)
- Suma de créditos del ledger (₡6.000 + ₡4.000) → lote de ₡10.000 con 2 líneas.
- Monto del comprobante distinto → 422 `PAYOUT_AMOUNT_MISMATCH` con `expectedAmountCrc`.
- Sesión ya liquidada → 422 `PAYOUT_ALREADY_SETTLED`.
- Nº de confirmación reutilizado → 422 `PAYOUT_CONFIRMATION_REUSED`.
- Sesiones de tutores distintos → 422 `PAYOUT_MIXED_TUTORS`.
- Comprobante inexistente o con tipo no permitido → 422 `PAYOUT_PROOF_INVALID`.
- Saldo insuficiente → 422 `PAYOUT_INSUFFICIENT_BALANCE`.
- Selección vacía o sin comprobante → 422.

### Cuentas (`AccountDeactivationTests`)
- Desactivar guarda fecha y motivo e invalida el caché.
- Reactivar limpia fecha y motivo.
- El Admin no puede desactivarse a sí mismo → `USER_CANNOT_DEACTIVATE_SELF`.
- No se puede desactivar al último Admin activo → `USER_LAST_ADMIN_ACTIVE_REQUIRED`; con 2 admins sí se puede.
- Nombre fuera de rango y request vacío → 422.
- Login con cuenta desactivada → `IsDisabled` (403).
- **Contraseña incorrecta en cuenta desactivada → 401, no revela el estado.**

## Smoke manual pendiente (requiere API + BD local)

1. **Desactivar**: `PATCH /api/admin/users/{id}` `{ "isActive": false }` → el login devuelve **403 `ACCOUNT_DISABLED`**; un JWT vigente se rechaza en ≤ 30 s; el tutor desaparece de `GET /api/tutors` y su `/tutores/{id}` da 404.
2. **Liquidar**: completar 2 sesiones → `GET /api/admin/payouts/pending` suma el neto → subir comprobante → `POST /api/admin/payouts` → `GET /api/wallet` del tutor baja el total → segundo intento con la misma sesión da 422.
3. **Menú**: Admin con perfil de tutor ve los dos grupos; `/tutor/sesiones` y `/tutor/disponibilidad` responden 200.
4. **Reglas**: cambiar la comisión a 20 % y completar una sesión nueva: el crédito baja; las ya completadas no cambian.

## Notas de despliegue

- La migración `AddTutorPayouts` **falla a propósito** si existieran créditos `TutorPayout` duplicados por reserva (el índice único los rechaza). Ver el bloque `ROLLBACK MANUAL` del archivo para la consulta de deduplicación previa.
- `comprobante` es una categoría nueva del blob: en producción el store debe estar conectado (`BLOB_READ_WRITE_TOKEN`) o se usa el fallback multipart contra el API.
