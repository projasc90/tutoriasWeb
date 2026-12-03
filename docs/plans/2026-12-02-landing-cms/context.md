# Contexto — Contenido de la landing configurable desde el panel

**Fecha:** 2026-12-02 · **Versión de partida:** 0.19.0 · **Riesgo:** medio-alto (nueva entidad + contrato público + refactor de toda la portada)

## Solicitud

> «Los textos de universidades y colegios, las secciones que se muestran, mostrar o no reseñas:
> todo se debe poder configurar desde el panel de admin. Si se agrega a la BD, agregar los textos
> actuales; iconos y logos de los cards seleccionables, agregar los actuales de prueba.»

## Estado encontrado

| Área | Hallazgo |
|------|----------|
| Contenido de la landing | **Todo hardcodeado** en constantes de módulo: `hero.tsx`, `trust-strip.tsx` (`INSTITUTIONS`), `rigor.tsx` (`PILLARS`), `disciplines.tsx` (`DISCIPLINES`), `steps.tsx`, `testimonials.tsx`, `tutor-cta.tsx` (`PROS`), `faq.tsx`, `final-cta.tsx`, `footer.tsx` (`PLATFORM`/`EDUCATORS`/`LEGAL`), `site-header.tsx` (`NAV_ITEMS`). |
| Franja de instituciones | Siglas + nombre + clase Tailwind de color fijos; sin icono. |
| Ocultar secciones | Imposible: `app/page.tsx` componía las 10 secciones en orden fijo. |
| Configuración de plataforma | Ya existía el patrón `booking_rules` (fila única + servicio + validador FluentValidation + `PUT` Admin) desde ADR anterior; se reutilizó tal cual. |
| Panel admin | `/admin/configuracion` solo tenía reglas de reserva; el menú «Mi Panel» del header lista las entradas Admin. |
| `mentors.tsx` | Ya consumía datos reales (`GET /api/tutors`), pero sus textos estaban hardcodeados. |

## Decisiones acordadas con el usuario

| # | Decisión |
|---|----------|
| 1 | **Fila única** `landing_settings` con documento JSON, no tablas normalizadas. |
| 2 | Alcance **completo**: las 10 secciones de la portada + footer + menú del header. |
| 3 | Instituciones con **siglas + nombre + tono de color + icono Material** (lista curada). **Sin** subida de imágenes. |
| 4 | «Mostrar reseñas» = visibilidad de la **sección de testimonios**; ratings y reseñas del perfil no se tocan. |
| 5 | Editor en **página nueva `/admin/landing`** (no se mezcla con las reglas de reserva). |
| 6 | Visibilidad **y** reordenamiento con flechas. |
| 7 | Publicación **inmediata** con caché de 60 s. |

## Restricciones aplicadas

- `SqlServer`/`jsonb`: el documento se guarda como `text` (no se consulta por dentro).
- **Nunca** guardar clases Tailwind en BD: solo claves (`verified`, `tertiaryFixed`), traducidas en código.
- El build de la portada no debe depender del API: fallback al JSON canónico.
- Landing estática → ISR 60 s (`Revalidate 1m` en el build).
- Toda migración con `// ROLLBACK MANUAL`.
- Auth: `[Authorize(Roles="Admin")]` en el `PUT`; el guard del cliente es solo UX.
