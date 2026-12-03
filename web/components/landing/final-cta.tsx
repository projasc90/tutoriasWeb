import Link from "next/link";

import type { LandingFinalCta } from "@/lib/types/landing";

/** CTA de cierre de la portada. */
export function FinalCta({ finalCta }: { finalCta: LandingFinalCta }) {
  return (
    <section className="w-full bg-surface py-16">
      <div className="mx-auto max-w-[1400px] px-6 text-center lg:px-12">
        <div className="mx-auto flex max-w-3xl flex-col items-center">
          <h2 className="mb-4 text-headline-lg font-bold tracking-tight text-on-surface">
            {finalCta.title}
          </h2>
          <p className="mb-8 max-w-xl text-body-lg text-on-surface-variant">
            {finalCta.description}
          </p>
          <div className="flex flex-col items-center gap-4 sm:flex-row">
            <Link
              href={finalCta.primaryHref}
              className="rounded-full bg-primary px-8 py-4 text-title-md font-semibold text-on-primary shadow-primary-ring transition-all hover:bg-on-primary-fixed-variant"
            >
              {finalCta.primaryLabel}
            </Link>
            {finalCta.secondaryHref ? (
              <Link
                href={finalCta.secondaryHref}
                className="rounded-full bg-surface-container-low px-6 py-4 text-title-md font-semibold text-on-surface transition-colors hover:bg-surface-container"
              >
                {finalCta.secondaryLabel}
              </Link>
            ) : (
              <span className="rounded-full bg-surface-container-low px-6 py-4 text-title-md font-semibold text-on-surface-variant">
                {finalCta.secondaryLabel}
              </span>
            )}
          </div>
        </div>
      </div>
    </section>
  );
}
