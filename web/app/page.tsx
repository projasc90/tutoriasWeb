import { SiteHeader } from "@/components/landing/site-header";
import { Hero } from "@/components/landing/hero";
import { TrustStrip } from "@/components/landing/trust-strip";
import { Rigor } from "@/components/landing/rigor";
import { Disciplines } from "@/components/landing/disciplines";
import { Mentors } from "@/components/landing/mentors";
import { Steps } from "@/components/landing/steps";
import { Testimonials } from "@/components/landing/testimonials";
import { TutorCta } from "@/components/landing/tutor-cta";
import { Faq } from "@/components/landing/faq";
import { FinalCta } from "@/components/landing/final-cta";
import { SiteFooter } from "@/components/landing/footer";
import { getLandingContent, getPlatformRating } from "@/lib/landing/server";
import type { LandingContent, LandingSectionKey } from "@/lib/types/landing";
import type { PlatformRatingStats } from "@/lib/types/review";
import type { JSX } from "react";

/**
 * Portada. Todo el contenido (textos, instituciones, testimonios, orden y
 * visibilidad de secciones) sale de `landing_settings` vía GET /api/landing con
 * una ventana de revalidación de 60 s; si el API no responde se renderiza el
 * documento por defecto, así que la página nunca queda vacía.
 *
 * La calificación del hero no vive en el documento: es el agregado real de
 * reseñas (GET /api/landing/rating) y el Admin solo decide si se muestra.
 */
export default async function Home() {
  const [content, rating] = await Promise.all([
    getLandingContent(),
    getPlatformRating(),
  ]);

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex flex-1 flex-col">
        {content.sections
          .filter((section) => section.enabled)
          .map((section) => renderSection(section.key, content, rating))}
      </main>
      <SiteFooter footer={content.chrome.footer} />
    </>
  );
}

/** Mapa clave de sección → componente. El orden lo decide `content.sections`. */
function renderSection(
  key: LandingSectionKey,
  content: LandingContent,
  rating: PlatformRatingStats | null,
): JSX.Element | null {
  switch (key) {
    case "hero":
      return <Hero key={key} hero={content.hero} rating={rating} />;
    case "trust":
      return <TrustStrip key={key} trust={content.trustStrip} />;
    case "rigor":
      return <Rigor key={key} rigor={content.rigor} />;
    case "disciplines":
      return <Disciplines key={key} disciplines={content.disciplines} />;
    case "mentors":
      return <Mentors key={key} mentors={content.mentors} />;
    case "steps":
      return <Steps key={key} steps={content.steps} />;
    case "testimonials":
      // El interruptor «mostrar reseñas» del panel controla esta sección.
      return <Testimonials key={key} testimonials={content.testimonials} />;
    case "tutorCta":
      return <TutorCta key={key} tutorCta={content.tutorCta} />;
    case "faq":
      return <Faq key={key} faq={content.faq} />;
    case "finalCta":
      return <FinalCta key={key} finalCta={content.finalCta} />;
    default:
      return null;
  }
}
