import Link from "next/link";

import { MaterialIcon } from "@/components/material-icon";
import type { LandingDisciplineCard, LandingDisciplines } from "@/lib/types/landing";
import { SectionEyebrow, SectionTitle } from "./section-eyebrow";

/** Catálogo de disciplinas; tarjetas y textos llegan de `landing_settings`. */
export function Disciplines({ disciplines }: { disciplines: LandingDisciplines }) {
  return (
    <section
      id="disciplinas"
      className="w-full scroll-mt-24 bg-surface-container-low py-16"
    >
      <div className="mx-auto max-w-[1400px] px-6 lg:px-12">
        <div className="mb-10 flex flex-col items-start justify-between gap-4 sm:flex-row sm:items-end">
          <div>
            <SectionEyebrow>{disciplines.eyebrow}</SectionEyebrow>
            <SectionTitle className="mt-1">{disciplines.title}</SectionTitle>
          </div>
          <Link
            href={disciplines.linkHref}
            className="inline-flex items-center gap-1.5 text-primary hover:underline text-label-md font-bold"
          >
            <span>{disciplines.linkLabel}</span>
            <MaterialIcon name="east" className="text-[18px]" />
          </Link>
        </div>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
          {disciplines.cards.map((card, index) =>
            card.variant === "featured" ? (
              <FeaturedDiscipline key={`${card.title}-${index}`} card={card} />
            ) : (
              <DefaultDiscipline key={`${card.title}-${index}`} card={card} />
            ),
          )}
        </div>
      </div>
    </section>
  );
}

function DefaultDiscipline({ card }: { card: LandingDisciplineCard }) {
  return (
    <article className="group flex cursor-pointer flex-col justify-between rounded-xl bg-surface-container-lowest p-6 shadow-sm transition-shadow hover:shadow-md">
      <div>
        <div className="mb-4 flex items-center justify-between">
          <div className="grid h-10 w-10 place-items-center rounded-lg bg-surface-container text-primary transition-colors group-hover:bg-primary group-hover:text-on-primary">
            <MaterialIcon name={card.icon} className="text-[22px]" />
          </div>
          <span className="rounded-full bg-surface-container px-3 py-1 text-on-surface-variant text-xs font-semibold">
            {card.countLabel}
          </span>
        </div>
        <h3 className="mb-2 text-title-md font-bold text-on-surface">{card.title}</h3>
        <p className="mb-4 text-body-md text-on-surface-variant">{card.description}</p>
      </div>
      <div className="flex flex-wrap gap-1.5 pt-3">
        {card.tags.map((tag) => (
          <span
            key={tag}
            className="rounded bg-surface-container-low px-2.5 py-1 text-label-sm text-on-surface-variant"
          >
            {tag}
          </span>
        ))}
      </div>
    </article>
  );
}

function FeaturedDiscipline({ card }: { card: LandingDisciplineCard }) {
  return (
    <article className="flex flex-col justify-between rounded-xl bg-primary-container p-6 text-on-primary shadow-md">
      <div>
        <div className="mb-4 flex items-center justify-between">
          <div className="grid h-10 w-10 place-items-center rounded-lg bg-on-primary/10 text-on-primary">
            <MaterialIcon name={card.icon} className="text-[22px]" />
          </div>
          <span className="rounded-full bg-on-primary/20 px-3 py-1 text-on-primary text-xs font-semibold">
            {card.countLabel}
          </span>
        </div>
        <h3 className="mb-2 text-title-md font-bold text-on-primary">{card.title}</h3>
        <p className="mb-4 text-body-md text-primary-fixed">{card.description}</p>
      </div>
      {card.footerLabel ? (
        <a
          href="#"
          className="inline-flex items-center gap-2 text-on-primary text-label-md font-bold hover:underline"
        >
          <span>{card.footerLabel}</span>
          {card.footerIcon ? (
            <MaterialIcon name={card.footerIcon} className="text-[16px]" />
          ) : null}
        </a>
      ) : null}
    </article>
  );
}
