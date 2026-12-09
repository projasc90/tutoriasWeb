import type { MetadataRoute } from "next";
import { getSiteUrl } from "@/lib/env";

/**
 * robots.txt generado en build.
 *
 * Bloquea las áreas privadas y el endpoint interno de subida. Los paneles
 * privados devuelven además 200 con shell vacío si no hay sesión, así que
 * permitir su rastreo solo llenaría el índice de páginas sin contenido útil.
 */
export default function robots(): MetadataRoute.Robots {
  const siteUrl = getSiteUrl();

  return {
    rules: [
      {
        userAgent: "*",
        allow: "/",
        disallow: [
          "/admin",
          "/admin/",
          "/tutor",
          "/tutor/",
          "/estudiante",
          "/estudiante/",
          "/panel",
          "/mis-tutorias",
          "/login",
          "/api/",
          // Add-on de Google Meet: solo tiene sentido dentro de una reunión, sin
          // sesión no muestra más que un aviso.
          "/meet",
          "/meet/",
        ],
      },
    ],
    sitemap: `${siteUrl}/sitemap.xml`,
    host: siteUrl,
  };
}
