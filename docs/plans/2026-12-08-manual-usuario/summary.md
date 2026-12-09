# Summary — Manual de usuario TutHoras

**Fecha:** 2026-12-08 · **Tipo:** documentación · **Riesgo:** bajo

## Qué se entregó

Un manual de usuario de la web publicada con **28 capturas reales** y un PDF de
49 páginas, más la herramienta que lo regenera.

| Archivo | Qué es |
|---------|--------|
| `docs/manual/manual.md` | Fuente del manual: 13 capítulos, 41 entradas de índice |
| `docs/manual/manual.pdf` | PDF A4, 49 páginas, 3.3 MB, portada con la marca e índice |
| `docs/manual/imagenes/*.png` | 28 capturas desktop (1440 px) numeradas en orden de lectura |
| `docs/manual/imagenes/MISSING.md` | Única ruta sin captura: `/checkout/<id>` |
| `docs/manual/scripts/lib/steps.mjs` | Fuente única de qué se captura y con qué sesión |
| `docs/manual/scripts/capture.mjs` | Motor Playwright con perfil persistente y espera de login |
| `docs/manual/scripts/lib/redact.mjs` | Difumina correos, cédulas, teléfonos y avatares |
| `docs/manual/scripts/lib/actions.mjs` | Descubre ids reales y ejecuta interacciones |
| `docs/manual/scripts/build-pdf.mjs` | `marked` → HTML autocontenido → `page.pdf()` |
| `docs/manual/README.md` | Cómo regenerar capturas y PDF |

## Cobertura del manual

1. Qué es TutHoras y los tres roles.
2. Entrar con Google (único proveedor).
3. Portada, buscador, cómo funciona y FAQ.
4. Directorio: filtros, orden y perfil del tutor.
5. Reserva: materia, slots contiguos, bloque de hasta 4 horas.
6. Pago SINPE: ventana, comprobante y estados de la reserva.
7. Panel del estudiante: reservas, Meet, reseñas y monedero.
8. Postulación de tutor.
9. Panel del tutor: perfil, disponibilidad, sesiones, ingresos y documentos.
10. Panel de administración: pagos, tutores, usuarios, liquidaciones, reglas y CMS.
11. Ayuda, términos y privacidad.
12. Solución de problemas y glosario.

El copy sale de `web/app/ayuda/page.tsx`, `web/lib/landing/landing-defaults.json`,
`.ai/GLOSSARY.md`, `web/app/terminos|privacidad` y
`api/AuraLearn.Application/Dto/BookingRulesDto.cs` (defaults reales: 12 h de
anticipación, 60 min de ventana, 60 min de slot, 14 días de horizonte, 10 % de
comisión). No se documentó ninguna regla que el backend no implemente.

## Qué NO cambió

- `web/`, `api/` y `app/`: cero archivos tocados. El gate del frontend no aplica.
- `web/package.json` sin dependencias nuevas: Playwright vive en `docs/manual/`.
- Sin scripts de CI nuevos (no hay job de navegador y el manual se regenera a mano).
- No se documentó la app Flutter ni el portal (fuera de alcance).

## Deuda y próximos pasos

1. **`/checkout/<id>`**: crear una reserva y correr
   `node scripts/capture.mjs --only checkout` para cerrar el único hueco.
2. **Estados terminales del checkout** (Confirmado/Rechazado/Expirado/Cancelado):
   requieren datos de pago reales.
3. **Borrar `.auth/`** una vez cerrado el manual: contiene sesiones de las tres
   cuentas (ignorado por git, pero conviene limpiarlo).
4. **Ampliar a móvil** si se quiere documentar el diseño responsive: duplicaría
   el número de capturas.
5. **Automatizar la regeneración** en CI cuando cambie `web/app/**`, si el manual
   empieza a desactualizarse con frecuencia.

## Aprendizajes para `.ai/TASK_PATTERNS.md`

- **Google OAuth bloquea navegadores automatizados.** Playwright debe lanzarse con
  `ignoreDefaultArgs: ["--enable-automation"]` y
  `--disable-blink-features=AutomationControlled`; aun así el login es manual.
- **Los roles del JWT son `Estudiante`/`Tutor`/`Admin`**, no `student`/`tutor`/`admin`.
  Cualquier comparación de rol fuera de `web/` debe usar los valores del token.
- **`/panel` no es una pantalla propia**: redirige por rol. Capturarlo duplica
  la imagen de destino.
- **La portada publicada tiene secciones desactivadas** desde el CMS: no se deben
  asumir los `id` de `web/components/landing/*` como presentes en producción.
