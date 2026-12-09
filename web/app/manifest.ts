import type { MetadataRoute } from "next";

/**
 * Web App Manifest: permite "Añadir a pantalla de inicio" en móvil con el
 * nombre y los colores de marca en lugar de una captura de la página.
 *
 * Los iconos viven en `public/icons/` para tener URLs estables (el manifest no
 * puede depender de rutas con hash de los archivos de convención de Next).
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
    // Color del tile de marca (TH), no del tema oscuro: el splash de Android
    // combina `background_color` + `theme_color` con el icono.
    theme_color: "#3c59d5",
    lang: "es-CR",
    icons: [
      { src: "/icons/icon-192.png", sizes: "192x192", type: "image/png" },
      { src: "/icons/icon-512.png", sizes: "512x512", type: "image/png" },
      {
        src: "/icons/maskable-512.png",
        sizes: "512x512",
        type: "image/png",
        purpose: "maskable",
      },
    ],
  };
}
