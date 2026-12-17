# Catálogo de errores — Frontend (web/)

> Cada error nuevo resuelto y no documentado debe agregarse automáticamente a este catálogo.
> Formato: nombre · mensaje o síntoma observable · causa · solución · contexto/fecha.

---

## ERR-FE-001 — APIs de Next 16 propuestas desde entrenamiento antiguo

- **Nombre:** APIs de Next.js 16 no existentes
- **Síntoma:** el agente escribe convenciones de Next 14/15 (p. ej. props de layout tipados manualmente, server actions con firmas antiguas) y TypeScript falla o el comportamiento difiere.
- **Causa:** Next.js 16.3.6 tiene cambios rompientes respecto a los datos de entrenamiento; `web/AGENTS.md` lo advierte explícitamente.
- **Solución:** leer la guía correspondiente en `web/node_modules/next/dist/docs/` antes de escribir código; copiar patrones reales del repo (`app/layout.tsx` usa `LayoutProps<"/">`).
- **Contexto:** 2026-09-27 — detectado al configurar la gobernanza (registrado también como GOTCHA-001).

## ERR-FE-002 — Primitivas Radix inexistentes en el proyecto

- **Nombre:** importación de Radix UI en `components/ui`
- **Síntoma:** error de módulo `@radix-ui/react-*` no encontrado, o props tipo `asChild` que no aplican.
- **Causa:** el design system usa shadcn estilo `base-nova` sobre `@base-ui/react` (v1.8), no Radix.
- **Solución:** usar/practicar con los componentes existentes (`button.tsx`, `sheet.tsx`, `accordion.tsx`) o generar con `npx shadcn add <componente>`; APIs relevantes: `useRender`, `mergeProps`.
- **Contexto:** 2026-09-27 — registrado como GOTCHA-002.

## ERR-FE-003 — Estilos fuera del sistema de tokens

- **Nombre:** colores/estilos crudos fuera de tokens MD3
- **Síntoma:** clases tipo `bg-[#hex]` o paleta Tailwind default que desentonan con el tema y rompen consistencia visual.
- **Causa:** Tailwind 4 es CSS-first; los tokens MD3 viven en `app/globals.css` (`@theme inline`) y no hay `tailwind.config`.
- **Solución:** usar clases de tokens (`bg-surface-container-low`, `text-on-surface-variant`, `text-title-md`…); extender `globals.css` solo si falta un token, con justificación.
- **Contexto:** 2026-09-27 — registrado como GOTCHA-003.

## ERR-FE-004 — Doble carga o icono incorrecto por contexto

- **Nombre:** iconos Material vs lucide mal ubicados
- **Síntoma:** la landing carga lucide (estilo inconsistente) o `components/ui` carga Material Symbols; o la variante `filled` de MaterialIcon no aplica.
- **Causa:** dos sistemas de iconos con ámbito claro: Material Symbols para producto (con `filled`), lucide-react para primitivas `ui/`.
- **Solución:** `MaterialIcon` en copy/landing; `lucide-react` dentro de `components/ui/`; el font se carga una única vez vía `<MaterialSymbols />` en `app/layout.tsx`.
- **Contexto:** 2026-09-27 — registrado como GOTCHA-004.

## ERR-FE-005 — `Can't resolve '@vercel/turbopack-next/internal/font/google/font'` en el build

- **Nombre:** fallo del self-host de `next/font/google` con Turbopack
- **Síntoma:** el build de Vercel termina con `Error: [BUILD_UTILS_SPAWN_1] Command "npm run build" exited with 1` y arriba aparece `Module not found: Can't resolve '@vercel/turbopack-next/internal/font/google/font'` señalando un `@font-face` generado (`src: url(@vercel/turbopack-next/internal/font/google/font?{...})`).
- **Causa:** Next 16 usa **Turbopack por defecto** en `next build`. El CSS no es del repo: lo genera el plugin de `next/font/google` (`app/layout.tsx` usa `Plus_Jakarta_Sans` y `JetBrains_Mono`) reescribiendo cada `src` a ese **módulo virtual interno**, que no es un paquete instalable y no se puede resolver desde `package.json`.
- **Solución:** `"build": "next build --webpack"` en `web/package.json` (opt-out documentado en `next.md` → *next build options*). Si persiste, limpiar el Build Cache de Vercel al redeploy (`⋯ → Redeploy` sin "Use existing Build Cache"). Solución definitiva: `next/font/local` con los `.woff2` versionados en `web/app/fonts/` (build sin red y sin el módulo interno).
- **Contexto:** 2026-11-01 — primer build de `web` en Vercel tras ADR-010.

## ERR-FE-006 — `auth/unauthorized-domain` al pulsar «Continuar con Google»

- **Nombre:** dominio no autorizado en Firebase Auth
- **Síntoma:** el popup no abre o se cierra de inmediato y la UI muestra «Este dominio no está autorizado en Firebase»; en consola el SDK lanza `auth/unauthorized-domain`.
- **Causa:** Firebase Auth solo permite el popup en los dominios dados de alta en **Authentication → Settings → Authorized domains**. `localhost` viene por defecto; el dominio de producción (Vercel/preview) no.
- **Solución:** añadir el dominio exacto en Firebase Console. No requiere redeploy del código. Alternativa si no se controla la consola: usar `signInWithRedirect` (no implementado; el flujo actual es popup).
- **Contexto:** 2026-12-01 — ADR-013, `web/lib/firebase.ts` (`describeGoogleAuthError`).

## ERR-FE-007 — `next build` falla o prerenderiza sin config al inicializar Firebase en el módulo

- **Nombre:** `initializeApp` a nivel de módulo en un componente cliente
- **Síntoma:** el build de `next` falla con «Falta configuración de Firebase…» o el HTML prerenderizado sale sin sesión, aunque `npm run dev` funcione.
- **Causa:** Next ejecuta los componentes `"use client"` durante el prerender, donde las variables `NEXT_PUBLIC_*` pueden no estar; inicializar en la cabecera del módulo se ejecuta ahí.
- **Solución:** inicialización **perezosa** (`getFirebaseAuth()` en el primer uso) y `getApps()[0] ?? initializeApp(...)`; leer y validar la configuración dentro de la acción del usuario para devolver un mensaje accionable en lugar de romper el render. Ver GOTCHA-020.
- **Contexto:** 2026-12-01 — ADR-013, `web/lib/firebase.ts`.

---

## ERR-FE-0xx — Android: plugin exige `compileSdk` 36 y `file_picker` 8.x compila contra 34

- **Nombre:** `Dependency ':flutter_plugin_android_lifecycle' requires libraries and applications that depend on it to compile against version 36 or later of the Android APIs`
- **Síntoma:** `flutter build apk --release` falla en `assembleRelease` aunque
  `flutter analyze` y `flutter test` están en verde. El mensaje señala que
  `:file_picker is currently compiled against android-34`.
- **Causa:** `file_picker` 8.x fija `compileSdk 34` en su propio
  `android/build.gradle` y arrastra `flutter_plugin_android_lifecycle`, que requiere
  compilar contra API ≥ 36. Subir el `compileSdk` **de la app** no arregla el plugin:
  el valor está dentro del paquete descargado.
- **Solución:** actualizar el plugin a una serie que compile contra API 36
  (`file_picker: ^10.1.0` en este caso) y, además, fijar
  `compileSdk = 36` en `app/android/app/build.gradle.kts` (el scaffold de Flutter
  trae `flutter.compileSdkVersion`, que puede apuntar más bajo).
  Verificar con `grep -n compileSdk ~/.pub-cache/hosted/pub.dev/<plugin>-*/android/build.gradle`
  antes de asumir que el problema es del proyecto.
- **Contexto:** 2026-12-06 — primer build de release de `app/` (ADR-023). Los tests
  unitarios y el analizador no detectan este tipo de incompatibilidad: solo el build
  de Gradle.

## ERR-FE-00X — Una fecha de solo día (`2026-12-06T00:00:00Z`) se muestra un día antes

- **Mensaje observable:** el documento dice «última actualización: 6 de diciembre» y la página
  renderiza «5 de diciembre de 2026». Ningún error, ningún aviso.
- **Causa:** `Intl.DateTimeFormat` con `timeZone: "America/Costa_Rica"` convierte el instante
  `00:00Z` a las 18:00 del día anterior en CR (UTC−6). Un valor guardado como **fecha de
  calendario** (no como instante) no debe formatearse en otra zona.
- **Solución:** si el valor es una fecha escrita a mano (seed, contenido legal), guardarla como
  **medianoche local**: `2026-12-06T06:00:00Z`. Los instantes reales (sellos del servidor con
  `DateTime.UtcNow`) siguen formateándose en hora CR, que es lo correcto.
- **Regla general:** distinguir siempre «fecha de calendario» de «instante». Para la primera,
  guardar medianoche local o formatear con `timeZone: "UTC"`; nunca dejar que un `00:00Z` se
  convierta a otra zona.
- **Contexto:** 2026-12-13 — páginas legales editables (`web/lib/landing/legal.ts`).

## ERR-FE-008 — `web-ci` falla siempre en *Type-check*: `Cannot find name 'LayoutProps'`

- **Nombre:** `error TS2304: Cannot find name 'LayoutProps'` en GitHub Actions (en local pasa)
- **Síntoma:** el job `web-ci` se pone rojo en el paso `npx tsc --noEmit` con
  `app/layout.tsx(85): Cannot find name 'LayoutProps'`, aunque `npm run lint`, `next build` y el
  editor funcionan en la máquina de desarrollo.
- **Causa:** `LayoutProps<"/">` es un tipo global que Next 16 genera en `.next/types/routes.d.ts`
  y al que apunta `next-env.d.ts`. Ambos están en `.gitignore`; en un checkout limpio de CI no
  existen y `tsc` corre antes de que cualquier comando de Next los genere.
- **Solución:** ejecutar `next typegen` antes de `tsc`. El repo lo encapsula en
  `web/package.json` → `"type-check": "next typegen && tsc --noEmit"` y el workflow usa
  `npm run type-check`. Para reproducirlo localmente: borrar `web/.next` y `web/next-env.d.ts`
  y correr el script.
- **Contexto:** 2026-12-14 — GOTCHA-091, v0.48.0.
