import { MaterialIcon } from "@/components/material-icon";
import type { LandingSteps } from "@/lib/types/landing";
import { SectionEyebrow, SectionTitle, SectionSubtitle } from "./section-eyebrow";

/** «Paso a paso»; el número de cada paso se deriva del índice. */
export function Steps({ steps }: { steps: LandingSteps }) {
  return (
    <section
      id="como-funciona"
      className="w-full scroll-mt-24 bg-surface-container-low py-20"
    >
      <div className="mx-auto max-w-[1400px] px-6 lg:px-12">
        <header className="mx-auto mb-16 max-w-2xl text-center">
          <SectionEyebrow className="mb-2">{steps.eyebrow}</SectionEyebrow>
          <SectionTitle>{steps.title}</SectionTitle>
          <SectionSubtitle>{steps.subtitle}</SectionSubtitle>
        </header>
        <div className="relative grid grid-cols-1 gap-8 md:grid-cols-3">
          {steps.items.map((step, index) => (
            <article
              key={`${step.title}-${index}`}
              className="relative rounded-2xl bg-surface-container-lowest p-8 shadow-sm"
            >
              <div className="mb-6 grid h-12 w-12 place-items-center rounded-xl bg-primary text-on-primary text-headline-sm font-bold">
                {index + 1}
              </div>
              <h3 className="mb-3 text-title-md font-bold text-on-surface">{step.title}</h3>
              <p className="text-body-md leading-relaxed text-on-surface-variant">
                {step.description}
              </p>
              <div className="mt-6 flex items-center gap-2 text-primary text-label-md font-semibold">
                <MaterialIcon name={step.icon} className="text-[18px]" />
                <span>{step.footnote}</span>
              </div>
            </article>
          ))}
        </div>
      </div>
    </section>
  );
}
