---
plan: 2026-12-04-booking-validation-toasts
status: completed
version: 0.25.0
date: 2026-12-04
---

# Summary — Incidente del bloque, comprobante con archivo, materia y toasts

## 1. El error de producción: `22001 value too long for type character varying(100)`

**Síntoma.** Todo `POST /api/reservations/block` fallaba con un 500 y el log mostraba
`value too long for type character varying(100)` al insertar en `reservations`.

**Causa.** `reservations.idempotency_key` es `varchar(100)` y el cliente componía la clave
concatenando los ids de los slots:

```ts
`block-${selectedSlotIds.join("-")}-student-${userId}-${Date.now()}`
```

| Sesiones | Longitud |
|---|---|
| 1 | **101** |
| 2 | **138** |
| 4 | **212** |

El detalle que lo explica: la versión anterior usaba el prefijo `slot-` (5 letras) y daba
**exactamente 100**. Funcionaba pegado al límite; añadir una letra y permitir varias horas
lo desbordó.

**Bug oculto detrás.** `ux_reservations_idempotency_key` era único **global**, y todas las
reservas del bloque comparten clave. Al arreglar el `varchar` habría aparecido un
`23505 duplicate key` en la segunda fila.

**Arreglado.** Clave = `block-${crypto.randomUUID()}` (42 caracteres fijos) + validación en
servidor (`BLOCK_INVALID_IDEMPOTENCY_KEY`) + índice único **parcial** (`WHERE booking_group_id
IS NULL`). La concurrencia no depende de ese índice: la cubre `ux_reservations_active_slot`.

## 2. El estudiante sube el archivo del comprobante (obligatorio)

- `Reservation` gana `comprobante_storage_path|file_name|content_type|size_bytes`.
- `SubmitComprobanteRequest` recibe `ComprobanteAttachmentRequest` (**mismo tipo** que usa el
  giro al tutor: un solo contrato para las dos evidencias).
- El servicio valida con `GetInfoAsync` (tipo y tamaño reales) y **exige que la ruta cuelgue
  del propio estudiante** (`{studentId:N}/comprobante/`). Sin esa comprobación, un estudiante
  podía adoptar el comprobante de otro pasando su ruta.
- Nuevo `POST /api/reservations/{id}/comprobante/file` (multipart) para dev local sin Blob.
- Admin: `GET /api/admin/payments/{reservationId}/comprobante` + botón «Ver comprobante» en
  `/admin/pagos`.
- `PaymentMethodCard`: el dropzone era un `<div>` **sin handler**; ahora es un
  `<input type="file">` real con validación de tipo/tamaño y estado de subida.
- `IFileStorage.SavePayoutProofAsync` → `SaveComprobanteAsync` (lo usan ambos roles).

## 3. La materia se valida y se persiste

Antes se elegía en la UI y **se descartaba**. Ahora:

- `reservations.subject` (varchar 100) y `Subject` en los dos requests de creación.
- Validación: no vacía, ≤100 y **debe estar entre las materias del tutor**
  (comparación sin distinguir mayúsculas) → 422.
- El CTA no se habilita sin materia y hay un aviso junto a las tarjetas.
- Se guarda en las N reservas del bloque: el tutor sabe qué preparar.

## 4. Selección manual del horario

`handleSelectDay` **auto-marcaba la primera hora** del día al cambiarlo de día, así que
navegar por el calendario iba creando reservas invisibles. Ahora se separan dos conceptos:

- `viewDayKey`: el día que el usuario está mirando (solo cambia con el clic).
- `activeDayKey`: el día del slot elegido, o el que se está mirando.

Mirar un día ya no reserva nada.

## 5. Toasts globales

`web/components/ui/toast.tsx` sobre **`@base-ui/react/toast`** (ya instalado: cero
dependencias nuevas) + `useToast()` con `error/success/info`, montado en el layout raíz.

Integrado en: reserva (materia/horario faltante y resultado), checkout (archivo y número
faltantes, resultado del envío), `/tutor/sesiones`, `/admin/usuarios`, `/admin/pagos` y
`/admin/liquidaciones`.

**Decisión:** los toasts **conviven** con los mensajes inline. El inline da contexto del
campo; el toast asegura visibilidad aunque el campo esté fuera de pantalla (el motor de
reserva es sticky y en móvil el error podía quedar oculto).

## Testing gate

| Comando | Resultado |
|---|---|
| `dotnet build` | 0 warnings, 0 errores |
| `dotnet test` | **364/364** (11 nuevos) |
| `npm run lint` | 0 errores (8 warnings preexistentes) |
| `npx tsc --noEmit` | limpio |
| `npm run build` | OK |
| `dotnet ef database update` | 2 migraciones aplicadas |

## Lección de proceso

El bug **no lo detectó ningún test** porque todos los de bloque usaban claves cortas
(`"key"`, `"block-key-1"`) y NSubstitute no aplica las constraints de Postgres. Un test con
la clave realista (o una prueba de integración contra BD real) lo habría cazado. Registrado
como GOTCHA-035 junto con el patrón «clave compuesta que crece con N elementos contra una
columna de longitud fija».
