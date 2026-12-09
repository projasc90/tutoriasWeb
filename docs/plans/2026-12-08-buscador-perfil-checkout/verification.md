# Verificación — Buscador de portada, perfil del tutor y checkout (0.34.0)

## Automática

| Gate | Comando | Resultado |
|---|---|---|
| Backend build | `cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet build` | 0 errores, 0 advertencias |
| Backend tests | `cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet test` | **462 superados**, 0 fallidos, 8 omitidos (470 total) |
| Migración | `dotnet ef database update` | aplicada (`20261209053819_AddProfileCustomizationAndSinpeAccount`) |
| Frontend lint | `cd web && npm run lint` | 0 errores, 8 warnings preexistentes |
| Frontend tipos | `cd web && npx tsc --noEmit` | limpio |
| Frontend build | `npx next build` (URL pública ficticia) | **36 rutas**; `/admin/sinpe` nueva; `/tutores` pasó de `○` a `ƒ` |

### Tests nuevos (backend)

- `SinpeAccountServiceTests` (7): fallback sin fila, lectura de fila, upsert con
  auditoría, 4 casos de teléfono inválido, motivo fuera de rango.
- `ApproachItemsCodecTests` (5): codificar/decodificar, límite de 3, `|` dentro
  de la descripción, elemento sin separador, lista vacía.
- `TutorProfileServiceTests` (+4): persiste metodología y toggles, título en
  blanco → `null`, más de 3 pasos → inválido, `|` en el título → inválido.
- `ReservationServiceTests` (+5): guarda temas, texto vacío los borra, otro
  estudiante → `Forbidden`, reserva cancelada → `Conflict`, >300 → `Invalid`.

## Manual pendiente (requiere API + web levantados)

1. Portada: escribir «Física», elegir «Hoy» y enviar → URL
   `/tutores?query=Física&availability=Hoy` y el directorio arranca filtrado.
2. Chip «Cálculo Diferencial» → `/tutores?query=Cálculo%20Diferencial`.
3. Cambiar un filtro del sidebar → la URL se reescribe y es compartible.
4. Perfil `/tutores/<id>`: sin «En Línea», sin 99.4 %, sin <15 min, sin «12 Años
   de Cátedra», sin «¿Requieres un horario especial?»; zona horaria visible bajo
   «3. Horarios Disponibles».
5. `/tutor/perfil`: escribir título + 2 pasos, guardar, desactivar «Mostrar
   metodología» y «Mostrar reseñas» → el perfil público solo conserva la bio.
6. Checkout `/checkout/<id>`: foto del tutor, `mm:ss` bajando cada segundo,
   número/titular/motivo según `/admin/sinpe`, temas guardados.
7. `/tutor/sesiones`: la card muestra materia y temas del alumno.
8. `/admin/sinpe`: guardar un número inválido → mensaje inline; guardar uno válido
   → «Guardado» y el checkout nuevo lo refleja.
9. Captura del checkout para el manual: `node web/scripts/capture.mjs --only checkout`.

## Riesgos residuales

- La app Flutter sigue mostrando `88888888` y `AURALEARN-TUTORIA` en
  `checkout_screen.dart`; el contrato nuevo es aditivo, así que no rompe, pero hay
  que alinearla.
- El formateo de horas del motor sigue en `America/Costa_Rica`; la etiqueta de la
  zona es real, la conversión no.
- `/tutores` ya no se prerenderiza (lee `searchParams`).
