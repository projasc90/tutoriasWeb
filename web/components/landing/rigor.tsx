import { MaterialIcon } from "@/components/material-icon";
import type { LandingRigor } from "@/lib/types/landing";
import { SectionEyebrow, SectionTitle, SectionSubtitle } from "./section-eyebrow";

/** Pilares de excelencia; el contenido llega de `landing_settings`. */
export function Rigor({ rigor }: { rigor: LandingRigor }) {
  return (
    <section className="w-full bg-surface py-20">
      <div className="mx-auto max-w-[1400px] px-6 lg:px-12">
        <header className="mx-auto mb-16 flex max-w-2xl flex-col items-center text-center">
          <SectionEyebrow className="mb-2">{rigor.eyebrow}</SectionEyebrow>
          <SectionTitle>{rigor.title}</SectionTitle>
          <SectionSubtitle>{rigor.subtitle}</SectionSubtitle>
        </header>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-4">
          {rigor.pillars.map((pillar, index) => (
            <article
              key={`${pillar.title}-${index}`}
              className="flex flex-col justify-between rounded-xl bg-surface-container-lowest p-6 shadow-sm transition-all hover:shadow-primary-card"
            >
              <div>
                <div className="mb-5 grid h-12 w-12 place-items-center rounded-xl bg-surface-container-low text-primary">
                  <MaterialIcon name={pillar.icon} className="text-[28px]" />
                </div>
                <div className="mb-2 flex items-center gap-2">
                  <h3 className="text-title-md font-bold text-on-surface">
                    {pillar.title}
                  </h3>
                  {pillar.badge ? (
                    <span className="rounded bg-primary-fixed px-2 py-0.5 text-[10px] font-bold text-primary">
                      {pillar.badge}
                    </span>
                  ) : null}
                </div>
                <p className="text-body-md leading-relaxed text-on-surface-variant">
                  {pillar.description}
                </p>
              </div>
              <div className="mt-6 flex items-center gap-2 pt-4 text-primary text-label-md font-semibold">
                <span>{pillar.footerLabel}</span>
                <MaterialIcon name={pillar.footerIcon} className="text-[16px]" />
              </div>
            </article>
          ))}
        </div>
      </div>
    </section>
  );
}
