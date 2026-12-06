import type { MetadataRoute } from "next";

/**
 * Web App Manifest: permite "Añadir a pantalla de inicio" en móvil con el
 * nombre y los colores de marca en lugar de una captura de la página.
 */
export default function manifest(): MetadataRoute.Manifest {
  return {
    name: "TutHoras — Tutorías para colegio y universidad",
    short_name: "TutHoras",
    description:
      "Tutorías personalizadas 1-a-1 online con docentes certificados de Costa Rica.",
    start_url: "/",
    display: "standalone",
    background_color: "#ffffff",
    theme_color: "#111318",
    lang: "es-CR",
    icons: [
      { src: "/icon", sizes: "512x512", type: "image/png" },
      { src: "/apple-icon", sizes: "180x180", type: "image/png" },
    ],
  };
}
