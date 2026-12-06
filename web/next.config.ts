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
      // Bloquea el encuadre del sitio (clickjacking).
      { key: "X-Frame-Options", value: "DENY" },
      // Report-Only: se registran violaciones sin bloquear recursos.
      // 'unsafe-inline' en style es necesario por Tailwind/estilos inline de
      // Next; 'unsafe-eval' no se incluye.
      {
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
      },
    ];

    return [
      {
        source: "/:path*",
        headers: securityHeaders,
      },
    ];
  },
};

export default nextConfig;
