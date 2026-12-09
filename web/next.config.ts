import type { NextConfig } from "next";

/**
 * Configuración de Next.js.
 *
 * Puntos deliberados:
 *  - `headers()` es la ÚNICA fuente de cabeceras de seguridad. `web/vercel.json`
 *    no las repite: dos fuentes se desincronizan y la que pierde es la silenciosa.
 *  - La CSP arranca en `Report-Only` para detectar violaciones (Firebase Auth,
 *    Vercel Blob, Google Fonts) sin romper la app. Endurecerla cuando el reporte
 *    quede limpio.
 *  - `images.remotePatterns` habilita migrar los `<img>` actuales a `next/image`
 *    sin tocar la config después.
 */
const nextConfig: NextConfig = {
  reactStrictMode: true,

  // No anunciar el framework: reduce superficie de fingerprinting.
  poweredByHeader: false,

  images: {
    remotePatterns: [
      // Documentos, fotos y hero del store privado de Vercel Blob.
      { protocol: "https", hostname: "**.public.blob.vercel-storage.com" },
      // Avatares de Google (claim `picture` del ID token).
      { protocol: "https", hostname: "lh3.googleusercontent.com" },
      // Imágenes del API .NET (hero de la landing, fotos de tutor).
      { protocol: "https", hostname: "**.vercel.app" },
    ],
  },

  async headers() {
    const securityHeaders = [
      // Solo HTTPS durante un año; los subdominios se incluyen porque el apex
      // y www deben servirse igual.
      { key: "Strict-Transport-Security", value: "max-age=31536000; includeSubDomains" },
      // Impide que el navegador reinterprete el Content-Type declarado.
      { key: "X-Content-Type-Options", value: "nosniff" },
      // No filtrar la URL de origen a terceros.
      { key: "Referrer-Policy", value: "strict-origin-when-cross-origin" },
      // La app no usa cámara/micrófono/geolocalización.
      { key: "Permissions-Policy", value: "camera=(), microphone=(), geolocation=(), payment=()" },
    ];

    // Report-Only: se registran violaciones sin bloquear recursos.
    // 'unsafe-inline' en style es necesario por Tailwind/estilos inline de
    // Next; 'unsafe-eval' no se incluye.
    const contentSecurityPolicyReportOnly = {
      key: "Content-Security-Policy-Report-Only",
      value: [
        "default-src 'self'",
        "script-src 'self' 'unsafe-inline' https://apis.google.com https://www.gstatic.com",
        "style-src 'self' 'unsafe-inline'",
        "img-src 'self' data: blob: https:",
        "font-src 'self' data: https://fonts.gstatic.com",
        "connect-src 'self' https: wss:",
        "frame-src 'self' https://*.firebaseapp.com https://accounts.google.com",
        "frame-ancestors 'none'",
        "base-uri 'self'",
        "form-action 'self'",
      ].join("; "),
    };

    const meetHeaders = [
      ...securityHeaders,
      // `frame-ancestors` es la cabecera que de verdad decide el encuadre, y
      // tiene que ir **enforzada**: en `Report-Only` no bloquea nada.
      // Sólo se autoriza el host del iframe de Meet (`'self'` cubre el 404 de
      // `/meet` servido en el mismo origen).
      {
        key: "Content-Security-Policy",
        value: "frame-ancestors 'self' https://meet.google.com",
      },
    ];

    return [
      {
        // Todo el sitio EXCEPTO `/meet`, que es el add-on de Google Meet.
        //
        // El lookahead negativo es la única forma de NO emitir una cabecera:
        // `headers()` sólo añade, y el Proxy (`proxy.ts`) **no** consigue
        // borrar lo que se define aquí — verificado con `curl`:
        // `response.headers.delete("x-frame-options")` no la quita. Un
        // `X-Frame-Options: DENY` residual impediría que Meet incrustara el
        // panel.
        //
        // El lookahead descarta cualquier ruta que empiece por `meet`; hoy
        // ninguna otra del sitio lo hace.
        source: "/((?!meet).*)",
        headers: [
          ...securityHeaders,
          // Bloquea el encuadre del resto del sitio (clickjacking).
          { key: "X-Frame-Options", value: "DENY" },
          contentSecurityPolicyReportOnly,
        ],
      },
      // Add-on de Google Meet: se incrusta en un iframe de `meet.google.com`.
      // Sin `X-Frame-Options`, porque no tiene ningún valor que permita un
      // ancestro externo (`DENY`/`SAMEORIGIN` lo bloquean y `ALLOW-FROM` está
      // deprecado).
      //
      // Dos reglas y no `:path*`: con path-to-regexp 8 el patrón de parámetro
      // no coincidió en la verificación; la forma regex y la ruta exacta sí.
      { source: "/meet", headers: meetHeaders },
      { source: "/meet/(.*)", headers: meetHeaders },
    ];
  },
};

export default nextConfig;
