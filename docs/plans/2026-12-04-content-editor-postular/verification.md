---
plan: 2026-12-04-content-editor-postular
status: completed
version: 0.26.0
---

# Verification — Editor de contenido y textos de `/postular`

## Testing gate

| Gate | Comando | Resultado |
|------|---------|-----------|
| Backend build | `cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet build` | ✅ Compilación correcta · 0 advertencias · 0 errores |
| Backend tests | `cd api && DOTNET_CLI_HOME="$PWD/cli-home" dotnet test` | ✅ **371/371** (4 nuevos) |
| Frontend tipos | `cd web && npx tsc --noEmit` | ✅ sin salida (0 errores) |
| Frontend lint | `cd web && npm run lint` | ✅ **0 errores** (8 warnings preexistentes: `zonaLabel`, `state`, fuentes Material, `profile-form`) |
| Frontend build | `cd web && npm run build` | ✅ 25 rutas · `/postular` marcada `Revalidate 1m` (ISR) como la portada |

## Smoke funcional (API + BD de desarrollo)

1. `GET http://localhost:5037/api/landing` → las claves incluyen **`postular`** con `badge`,
   `title`, `description` y **4 perks** (`payments`, `account_balance`, `calendar_month`,
   `verified_user`).
2. **Backfill verificado sobre datos reales:** la fila guardada en `landing_settings`
   (`updated_at = 2026-12-02 20:19`, 13 754 bytes) **no** contiene la clave `postular`
   (`has_postular = f`), y aun así el `GET` la devuelve completa → `WithBlanks` está
   normalizando el documento antiguo en lectura.
3. El mismo documento alimenta `/postular`, así que la página no depende de un guardado previo
   del Admin para mostrar los textos actuales.

## Casos nuevos cubiertos por tests

| Test | Qué fija |
|------|----------|
| `Los_defaults_del_seed_incluyen_la_pagina_de_postulacion` | El seed embebido trae badge, titular y 4 ventajas (si se rompe el script de export, falla) |
| `Get_con_documento_guardado_sin_postular_hereda_los_defaults` | Documento de la primera versión del CMS → nodo no nulo y con ventajas |
| `Update_sin_ventajas_de_postulacion_es_invalido` | 0 ventajas → `LANDING_CONTENT_INVALID_COUNT` y **no** se escribe |
| `Update_con_icono_invalido_en_postular_es_invalido` | Icono fuera de la whitelist → `LANDING_CONTENT_INVALID_ICON` |

## Verificación manual pendiente (requiere sesión Admin)

1. `/admin/landing` → menú izquierdo con **10 secciones numeradas** + divisor + «Página
   Postular» y «Menú y pie de página»; seleccionar una entrada cambia solo el panel derecho.
2. Reordenar con las flechas del menú y ocultar una sección → el número se actualiza y la
   portada respeta el orden (≤60 s).
3. Editar insignia/titular/párrafo/ventajas de postular y, en «Menú y pie de página», un enlace
   del menú → **un solo** `Guardar cambios` persiste ambas cosas.
4. `/postular` → sin bloque de ingresos promedios, textos del CMS y header con la marca
   configurada.
5. Vista móvil: el menú apila arriba y el formulario queda debajo.
