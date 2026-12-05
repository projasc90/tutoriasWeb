# Contexto — Menú con visibilidad, rutas sugeridas e imagen del hero

**Fecha:** 2026-12-05 · **Versión:** 0.28.0

## Petición

1. Las opciones de menú deben poder **ocultarse** sin borrarse.
2. El editor debe **sugerir** las rutas y secciones internas ya existentes (el Admin no las
   conoce), pero también permitir escribir una **URL**.
3. En el hero debe poder **añadir una imagen** al recuadro que muestra la opción «En Vivo».
4. Esa información «en vivo» debe poder **ocultarse o no**, igual que la info de en medio del
   recuadro.

## Decisiones del usuario

| Tema | Decisión |
|------|----------|
| Alcance de ocultar | **Por enlace**, con interruptor individual en menú y pie |
| URLs externas | Permitir `http/https` además de rutas internas y anclas |
| Origen de la imagen | **Subida de archivo** (JPEG/PNG/WebP ≤ 5 MB) |
| Interruptores del recuadro | **Dos**: píldora «En Vivo» y tarjeta de sesión (las flotantes siguen siempre) |
| Sin imagen | **Fallback al degradado actual** (cero regresiones visuales) |

## Estado de partida (verificado en código)

- `LandingNavItemDto(string Label, string? Href)` y `LandingLinkDto(string Label, string? Href)`:
  `Href = null` ya se pintaba como texto no clicable, pero no existía forma de ocultar.
- `LandingHeroShowcaseDto`: 8 strings, **sin campo de imagen**. El recuadro era un `div` con
  `bg-gradient-to-br` (`hero.tsx:63-68`); el diseño original de Stitch sí traía una foto.
- `LandingContentValidator.EnsureHrefs` **rechazaba** cualquier `href` con `://`; el test
  `Update_con_enlace_externo_es_invalido` lo fija sobre `hero.search.submitHref`.
- `LandingContentService.WithBlanks` era el único punto de compatibilidad y solo cubría `postular`.
- Blob: la whitelist de `app/api/blob/upload/route.ts` no tenía categoría `landing`; el gate
  `pathname.startsWith(compactId(userId)/)` ya protege la escritura.
- No hay `next/image` en el repo (build sin `remotePatterns`) y el editor solo tenía `TextField`
  (nunca un `<select>`).

## Restricciones aplicadas

- `frontend.instructions.md`: tokens MD3, `MaterialIcon`, sin librerías nuevas, gate obligatorio.
- Sin migración: el contrato vive en un JSON y los campos nuevos son parámetros opcionales.
