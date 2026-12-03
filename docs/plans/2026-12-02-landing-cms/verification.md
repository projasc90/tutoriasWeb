# Verificación — Contenido de la landing configurable

## Testing gate ejecutado (2026-12-02)

| Comando | Resultado |
|---------|-----------|
| `cd api && dotnet build` | ✅ Compilación correcta · 0 advertencias · 0 errores |
| `cd api && dotnet test` | ✅ **267/267** (253 previos + 14 nuevos de `LandingContentServiceTests`) |
| `cd web && npx tsc --noEmit` | ✅ limpio |
| `cd web && npm run lint` | ✅ 0 errores (9 warnings preexistentes en archivos no tocados) |
| `cd web && npm run build` | ✅ 23 rutas · `/` con `Revalidate 1m` |

Primer intento de `LandingContentServiceTests`: 1 fallo por comparar
`"brandName": "TutHoras"` (con espacio) contra el JSON serializado compacto. El
código era correcto; se corrigió la expectativa del test.

## Migración

```
dotnet ef migrations add AddLandingSettings --project AuraLearn.Infrastructure \
  --startup-project AuraLearn.Api --output-dir Migrations
dotnet ef database update --project AuraLearn.Infrastructure --startup-project AuraLearn.Api
```

- Tabla `landing_settings (id uuid PK, content text, updated_at timestamptz, updated_by_user_id uuid)`.
- El scaffold incluyó `UpdateData` no-ops sobre `tutors.subjects` (ruido de drift
  preexistente del snapshot, presente también en `AddReviews`). Se eliminaron a
  mano: la migración solo crea la tabla y su `Down()` solo la elimina.
- `has-pending-model-changes` avisa «Changes have been made…» **antes y después**
  del cambio (verificado con `git stash`): es deuda previa, no de esta migración.
- `// ROLLBACK MANUAL` incluido con los pasos SQL y el efecto esperado.

## Smoke API (API local :5037, BD `auralearn_dev`)

| Escenario | Resultado |
|-----------|-----------|
| `GET /api/landing` sin fila en BD | 200 · devuelve el documento por defecto (`brandName: TutHoras`, 10 secciones, 4 FAQ, `updatedAt` = `0001-01-01`) |
| `GET /api/auth/me` con JWT Admin | 200 |
| `PUT /api/admin/landing` con `testimonials.enabled = false` | 200 · `updatedAt` pasa a 2026-12-03T02:18Z |
| `GET /api/landing` tras el PUT | 200 · `testimonials` deshabilitada y titular modificado |
| `PUT` con icono inexistente | **422** `LANDING_CONTENT_INVALID_ICON` |
| `PUT` con `https://evil.example.com` como enlace | **422** `LANDING_CONTENT_INVALID_HREF` |
| Restaurar el JSON canónico | 200 · estado original |

## Smoke UI (Next dev :3000, sesión Admin inyectada)

- `/` renderiza **10 secciones** desde el API con el titular configurado.
- Franja de instituciones: UCR / TEC / UNA / LEAD con nombre y color del documento.
- `/admin/landing`: guard Admin tomado (`h1` = «Contenido de la página de inicio»),
  82 campos de texto, 10 filas de sección con `aria-pressed`.
- Ocultar «Testimonios» + «Guardar cambios» → mensaje de éxito y
  `testimonials.enabled = false` persistido en la BD.
- Con un token **sin firmar** en `localStorage`, guardar mostró
  «Tu sesión expiró. Vuelve a iniciar sesión.» (el 401 se mapea correctamente).

## Riesgos residuales

1. **`content` como `text`**: si en el futuro hiciera falta consultar dentro del
   documento (p. ej. filtrar por sección), habría que migrar a `jsonb`.
2. **Contrato duplicado** TS/C#: se mitiga con
   `Los_defaults_del_seed_pasan_el_validador` y la prueba de round-trip; un campo
   nuevo exige tocar ambos lados.
3. **Drift del snapshot EF** previo a esta tarea (`has-pending-model-changes`
   sigue avisando). Recomendado un plan aparte para regenerar el snapshot base.
4. **`updatedAt` vacío**: `DateTime.MinValue` se serializa como
   `0001-01-01T00:00:00`, que el editor interpreta como «aún sin guardar». Es
   intencional, no un bug.
5. **Cache 60 s**: un cambio no se ve en la portada de forma instantánea; está
   documentado en la propia página del editor.
