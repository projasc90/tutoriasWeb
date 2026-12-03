import { MaterialIcon } from "@/components/material-icon";
import { testimonialToneClass } from "@/lib/landing/tones";
import type { LandingTestimonials } from "@/lib/types/landing";
import { SectionEyebrow, SectionTitle, SectionSubtitle } from "./section-eyebrow";

/**
 * Testimonios de la portada. Se ocultan por completo cuando el Admin desactiva
 * la sección `testimonials` (ver app/page.tsx); su contenido llega por props.
 */
export function Testimonials({ testimonials }: { testimonials: LandingTestimonials }) {
  return (
    <section className="w-full bg-surface py-20">
      <div className="mx-auto max-w-[1400px] px-6 lg:px-12">
        <header className="mx-auto mb-14 max-w-2xl text-center">
          <SectionEyebrow>{testimonials.eyebrow}</SectionEyebrow>
          <SectionTitle>{testimonials.title}</SectionTitle>
          <SectionSubtitle>{testimonials.subtitle}</SectionSubtitle>
        </header>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-4">
          {testimonials.items.map((t, index) => (
            <article
              key={`${t.name}-${index}`}
              className="flex flex-col justify-between rounded-xl bg-surface-container-lowest p-6 shadow-sm"
            >
              <div>
                <div className="mb-4 flex items-center gap-1 text-tertiary">
                  {Array.from({ length: 5 }).map((_, i) => (
                    <MaterialIcon key={i} name="star" filled className="text-[18px]" />
                  ))}
                </div>
                <p className="mb-6 text-body-md italic leading-relaxed text-on-surface-variant">
                  “{t.quote}”
                </p>
              </div>
              <div className="flex items-center gap-3 pt-4">
                <div
                  className={`grid h-10 w-10 place-items-center rounded-full font-bold ${testimonialToneClass(t)}`}
                >
                  {t.initials}
                </div>
                <div>
                  <p className="text-title-md font-bold leading-tight text-on-surface">
                    {t.name}
                  </p>
                  <p className="text-label-sm text-on-surface-variant">{t.context}</p>
                </div>
              </div>
            </article>
          ))}
        </div>
      </div>
    </section>
  );
}
