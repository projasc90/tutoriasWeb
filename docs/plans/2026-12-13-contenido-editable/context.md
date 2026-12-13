---
plan: 2026-12-13-contenido-editable
status: completed
version: 0.46.0
---

# Contexto — Iconos de contacto, logout a la portada y páginas legales editables

## Solicitud original

1. En los iconos que se seleccionan de contenido, añadir **correo**, **teléfono** y **celular**.
2. Al **cerrar sesión**, redirigir **siempre** a la portada, para todos los usuarios.
3. **Términos y condiciones** y **preguntas frecuentes** deben poder modificarse desde el Admin,
   guardando en la base de datos la información que hoy está en el código.

## Decisiones acordadas con el usuario

| Pregunta | Respuesta |
|---|---|
| ¿Incluir también la política de privacidad? | **Sí**: mismas características, mismo editor |
| ¿Dónde se guarda el contenido? | **En el documento del CMS** (`landing_settings`), sin tabla nueva |
| ¿Cómo se maneja «Última actualización»? | **Automática**, sellada por el servidor al guardar |

## Hallazgos del código previo

- `logout` **no navegaba**: solo limpiaba el storage y pasaba el estado a `anonymous`. Ese
  estado activaba **10 guardas** (`/panel`, `/admin/*`, `/tutor/*`, `/estudiante/*`) que hacían
  `router.replace("/login")`; no había ninguna redirección a `/` ni por rol.
- `/terminos` (10 secciones), `/privacidad` (7, una con lista de 5 viñetas) y `/ayuda` (8
  preguntas + bloque de contacto) tenían **todo el texto en JSX** y una constante
  `LAST_UPDATED` escrita a mano.
- El CMS ya servía una ruta externa a la portada (`postular`) desde el **mismo documento JSON**,
  con `WithBlanks` como punto de compatibilidad hacia atrás. Era el molde exacto.
- El tope de longitud para párrafos era **900** caracteres: insuficiente para una cláusula
  completa, de ahí `MaxLegalParagraph = 2000`.
- Las listas de iconos son un **espejo manual** (TS + whitelist C#): si se añade en un solo
  lado, el `PUT` del contenido falla con `LANDING_CONTENT_INVALID_ICON`.
- «Centro de Ayuda» del pie tenía `href: null`, así que `/ayuda` no se enlazaba desde el sitio.
