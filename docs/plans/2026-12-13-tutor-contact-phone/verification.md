---
plan: 2026-12-13-tutor-contact-phone
status: completed
version: 0.47.0
---

# Verificación — Fee más pequeño y teléfono SINPE del tutor

## Gates

| Gate | Comando | Resultado |
|---|---|---|
| Backend build | `cd api && dotnet build` | ✅ 0 errores |
| Backend tests | `cd api && dotnet test` | ✅ **579 superados**, 10 omitidos (589) |
| Migración | `dotnet ef database update` | ✅ `20261213082202_AddTutorPhone` |
| Web tipos | `npx tsc --noEmit` | ✅ limpio |
| Web lint | `npm run lint` | ✅ 0 errores (8 warnings previos) |
| Web build | `next build --webpack` | ✅ |

## Verificación funcional contra el API real

| Caso | Resultado |
|---|---|
| Alta **sin** teléfono | `400` (el validador exige el campo) |
| Alta con `"8888-4321"` | `202`; en BD `phone = 88884321` |
| `GET /api/tutors/me/profile` | devuelve `phone: 88884321` |
| `PUT` con `"+506 7000-1111"` | `200`; guarda `70001111` (sin prefijo ni separadores) |
| `PUT` sin teléfono | `400` |
| `GET /api/tutors` (catálogo público) | **0 ocurrencias** de `"phone"` |

## Tests nuevos (22 casos)

- `TutorPhoneTests`: normalización con guiones, espacios y `+506`; rechazo de 7/9 dígitos, letras
  y números de otros países; un valor de 11 dígitos que **no** empieza por `506` no se recorta.
- `TutorApplicationServiceTests` (+3): persiste normalizado, sin teléfono es inválido, con menos
  de 8 dígitos es inválido.
- `TutorProfileServiceTests` (+3): normaliza y guarda, sin teléfono inválido, con número inválido
  inválido.
- `ReservationServiceTests` (+5): el teléfono aparece en `Confirmed` y `Completed` y se oculta en
  `PendingPayment`, `Cancelled` y `Expired`.

## Pendiente de verificación manual

1. `/postular` → paso Documentos muestra el campo y bloquea «Continuar» sin 8 dígitos.
2. `/tutor/perfil` → cambiar el número y guardar; recargar y confirmar.
3. `/admin/liquidaciones` → la fila del tutor muestra «SINPE: …» y el diálogo de giro lo trae
   precargado.
4. `/estudiante/reservas` → el contacto aparece al confirmar el pago y no antes.
