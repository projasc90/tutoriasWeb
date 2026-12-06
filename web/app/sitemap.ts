import type { MetadataRoute } from "next";
import { fetchTutors } from "@/lib/api";
import { getSiteUrl } from "@/lib/env";

/**
 * sitemap.xml generado en build.
 *
 * Las rutas estáticas públicas se listan siempre. Los perfiles de tutor se
 * piden al API con una página grande; si el backend no responde durante el
 * build, el sitemap sale solo con las rutas estáticas en vez de fallar (la
 * portada ya tolera la caída del API con defaults, esto sigue el mismo criterio).
 */
export const revalidate = 3600;

const STATIC_ROUTES: Array<{ path: string; priority: number; changeFrequency: "daily" | "weekly" | "monthly" }> = [
  { path: "/", priority: 1, changeFrequency: "daily" },
  { path: "/tutores", priority: 0.9, changeFrequency: "daily" },
  { path: "/postular", priority: 0.8, changeFrequency: "weekly" },
  { path: "/ayuda", priority: 0.6, changeFrequency: "monthly" },
  { path: "/terminos", priority: 0.3, changeFrequency: "monthly" },
  { path: "/privacidad", priority: 0.3, changeFrequency: "monthly" },
];

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const siteUrl = getSiteUrl();
  const now = new Date();

  const entries: MetadataRoute.Sitemap = STATIC_ROUTES.map((route) => ({
    url: `${siteUrl}${route.path}`,
    lastModified: now,
    changeFrequency: route.changeFrequency,
    priority: route.priority,
  }));

  try {
    // El API limita pageSize a 50 (TutorSearchCriteriaValidator.MaxPageSize);
    // pedir 500 devolvía 400 y el sitemap se quedaba sin ningún perfil.
    const PAGE_SIZE = 50;
    let page = 1;

    // Tope defensivo: el directorio público no crece más allá de unos cientos
    // de tutores verificados. Si algún día lo hace, esto necesita un sitemap
    // indexado en varios archivos.
    while (page <= 20) {
      const result = await fetchTutors({ page, pageSize: PAGE_SIZE });
      if (!result.ok) break;

      const { items, totalCount } = result.data;
      for (const tutor of items) {
        entries.push({
          url: `${siteUrl}/tutores/${tutor.id}`,
          lastModified: now,
          changeFrequency: "weekly",
          priority: 0.6,
        });
      }

      if (items.length === 0 || page * PAGE_SIZE >= totalCount) break;
      page += 1;
    }
  } catch {
    // API caída durante el build: el sitemap estático sigue siendo válido.
  }

  return entries;
}
