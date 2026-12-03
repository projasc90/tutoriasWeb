import { MaterialIcon } from "@/components/material-icon";
import type { LandingFaq } from "@/lib/types/landing";
import { SectionEyebrow, SectionTitle } from "./section-eyebrow";

/** Preguntas frecuentes; el listado llega de `landing_settings`. */
export function Faq({ faq }: { faq: LandingFaq }) {
  return (
    <section className="w-full bg-surface-container-low py-20">
      <div className="mx-auto max-w-[960px] px-6 lg:px-12">
        <header className="mb-12 text-center">
          <SectionEyebrow>{faq.eyebrow}</SectionEyebrow>
          <SectionTitle className="mt-1">{faq.title}</SectionTitle>
        </header>
        <div className="flex flex-col gap-4">
          {faq.items.map((item, index) => (
            <details
              key={`${item.question}-${index}`}
              className="group rounded-xl bg-surface-container-lowest p-5 shadow-sm transition-all open:shadow-md"
            >
              <summary className="flex cursor-pointer list-none items-center justify-between text-title-md font-bold text-on-surface">
                <span>{item.question}</span>
                <MaterialIcon
                  name="expand_more"
                  className="text-primary transition-transform group-open:rotate-180"
                />
              </summary>
              <p className="pt-3 text-body-md leading-relaxed text-on-surface-variant">
                {item.answer}
              </p>
            </details>
          ))}
        </div>
      </div>
    </section>
  );
}
