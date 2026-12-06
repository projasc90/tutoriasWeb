# Contexto — Cierre funcional para usuarios reales (web + api)

**Fecha:** 2026-12-06 · **web:** 0.30.0 → 0.31.0

## Problema

Con la configuración ya cerrada (ADR-024), una auditoría del **producto**
encontró tres defectos que hacían que el directorio engañara al usuario, y un
conjunto de promesas de marketing que el producto no cumplía.

| Hallazgo | Evidencia |
|----------|-----------|
| El filtro **Disponibilidad** no filtraba nada | `TutorSearchParams` y `TutorSearchCriteria` no tenían el campo; la UI cambiaba el estado y el backend nunca lo recibía |
| El filtro **Nivel académico** no filtraba nada | `Tutor` no tiene el dato; el estado `filters.level` solo servía para pintar el radio |
| El directorio no paginaba | `page: 1` fijo; con >12 tutores el resto era inalcanzable |
| `sitemap.ts` pedía `pageSize: 500` y el API lo rechaza (máx. 50) | 400 silencioso → sitemap sin perfiles de tutor |
| El perfil de tutor pedía `/api/tutors/{id}` dos veces | la página ya lo resolvía y el componente cliente lo repetía |
| Se prometía pizarra, grabación y reembolso 100% | no existe ninguno de los tres |
| "Soporte por WhatsApp 24/7" | no había número ni canal |
| `/terminos`, `/privacidad`, `/ayuda` no existían | el footer del directorio apuntaba a `href="#"` |

## Hallazgo adicional (no previsto en el plan)

`TutorSearchCriteriaValidator` estaba registrado en DI pero **nadie lo invocaba**:
no hay validación automática de FluentValidation en el proyecto. Un
`pageSize=500` se ejecutaba sin límite. El mismo patrón explica por qué el
sitemap recibía datos en lugar de un 400; comprobado en runtime tras el arreglo.

## Restricciones

- El contrato de `GET /api/tutors` no puede romperse: se añade `availability`
  como parámetro opcional, sin tocar los existentes.
- Filtro de nivel: se **elimina** de la UI en lugar de añadir una columna nueva a
  `tutors`. Menos riesgo, cero migración, y deja de mentir al usuario.
- La fecha "hoy" del filtro es la del **estudiante** (America/Costa_Rica), no UTC.

## Fuera de alcance (roadmap explícito)

Pizarra realtime, grabación de sesiones, notificaciones push, email
transaccional, app Flutter (ya fuera por petición del usuario).
