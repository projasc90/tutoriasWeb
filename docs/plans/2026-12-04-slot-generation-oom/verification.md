# Verificación — OOM en generación de slots

## 1. Reproducción del defecto (antes del arreglo)

El código anterior generaba, para una franja 19:00–23:00, una secuencia infinita
porque `TimeOnly.AddHours(1)` sobre 23:00 devuelve 00:00:

```csharp
var slotStart = new TimeOnly(19, 0);
while (slotStart.AddHours(1) <= new TimeOnly(23, 0))  // 23:00 + 1h == 00:00 → siempre true
    slotStart = slotStart.AddHours(1);
```

Equivalente en una línea para comprobarlo con `dotnet script` o el REPL:

```csharp
Console.WriteLine(new TimeOnly(23, 0).AddHours(1));  // 00:00, no 24:00
```

## 2. Testing gate

```bash
cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet build
# Compilación correcta. 0 Advertencia(s) 0 Errores

cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet test --filter "FullyQualifiedName~Slot"
# Correctas! - Con error: 0, Superado: 42, Total: 42

cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet test
# Correctas! - Con error: 0, Superado: 378, Total: 378
```

Frontend sin cambios funcionales: el gate `npm run lint && npx tsc --noEmit` solo
aplica por el bump de versión en `web/package.json`.

## 3. Cobertura de regresión

| Test | Qué protege |
|------|-------------|
| `GenerateSlots_franja_que_termina_a_las_23_no_entra_en_bucle_infinito` | El OOM del incidente (con timeout de 10 s: una regresión falla como test, no cuelga la suite) |
| `GenerateSlots_jornada_completa_00_a_23_genera_23_slots` | Recorrido de un día completo sin desbordar |
| `GenerateSlots_hora_inexistente_por_dst_se_omite_sin_lanzar` | Madrid, salto de primavera: antes lanzaba `ArgumentException` |
| `IsInsideAvailability_acepta_un_slot_que_empieza_a_las_23_...` | La purga ya no falla en el borde del día |
| `IsInsideAvailability_rechaza_dia_de_excepcion_y_horario_deshabilitado` | Toggle maestro y feriados siguen purgando |
| `EnsureAhead_acota_la_ventana_al_maximo_de_dias` | Endpoint anónimo con `?to=3000-01-01` |
| `EnsureAhead_no_estira_una_ventana_ya_dentro_del_maximo` | El recorte no altera rangos válidos |

## 4. Comprobación manual contra la API dev

Requisitos: `docker compose up -d postgres` y la API en el puerto 5037.

```bash
# 1) Catálogo público: antes moría por OOM tras crear una franja 19:00–23:00.
curl -s -o /dev/null -w '%{http_code}\n' 'http://localhost:5037/api/tutors?page=1'

# 2) Rango absurdo: debe responder 200 con un conjunto acotado (no colgar).
curl -s -o /dev/null -w '%{http_code}\n' \
  'http://localhost:5037/api/tutors/<TUTOR_ID>/slots?to=3000-01-01T00:00:00Z'

# 3) Rango incoherente: 400 INVALID_RANGE.
curl -s 'http://localhost:5037/api/tutors/<TUTOR_ID>/slots?from=2026-12-10T00:00:00Z&to=2026-12-09T00:00:00Z'
# {"error":"INVALID_RANGE"}
```

## 5. Verificación sobre datos reales

```bash
psql "$DATABASE_URL" -f api/scripts/verify-slot-oom.sql
```

Lectura de resultados:

| Consulta | Resultado esperado |
|----------|--------------------|
| 1. Franjas con `end_local = 23:00` | Lista de tutores afectados (informativa: siguen siendo válidas) |
| 2. Slots por tutor | Sin decenas de miles de filas para un tutor |
| 3. `end_at <= start_at` | **0 filas** |
| 4. Duración distinta de 1 h | **0 filas** |
| 5. `booking_horizon_days` | Valor dentro de 1..56 |
| 6. Slots con reserva activa | Informativa |

> Pendiente de ejecutar: en esta máquina no hay Postgres local ni Docker
> disponibles. La consulta queda versionada en `api/scripts/verify-slot-oom.sql`
> para correrla contra Neon al desplegar.

## 6. Observabilidad posterior

El log de producción mostraba el fallo como
`fail: Microsoft.AspNetCore.Server.Kestrel[13]` con el stack completo. Tras el
arreglo, un tutor con horario 19:00–23:00 debe generar **4 slots por día** dentro
del horizonte (4 × 14 = 56 con el default), no millones.
