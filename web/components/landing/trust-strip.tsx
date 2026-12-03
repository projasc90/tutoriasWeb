import { MaterialIcon } from "@/components/material-icon";
import { institutionToneClass } from "@/lib/landing/tones";
import type { LandingTrustStrip } from "@/lib/types/landing";

/**
 * Franja de instituciones. Las siglas, el nombre, el tono y el icono de cada
 * una vienen de `landing_settings`; antes estaban en una constante local.
 */
export function TrustStrip({ trust }: { trust: LandingTrustStrip }) {
  return (
    <section
      aria-label="Acreditación institucional"
      className="w-full bg-surface-container-low py-10"
    >
      <div className="mx-auto flex max-w-[1400px] flex-col items-center justify-between gap-8 px-6 md:flex-row lg:px-12">
        <div className="max-w-xs text-center md:text-left">
          <p className="mb-1 text-label-sm uppercase tracking-widest text-on-surface-variant font-bold">
            {trust.eyebrow}
          </p>
          <p className="text-title-md font-semibold text-on-surface">{trust.title}</p>
        </div>
        <div className="flex flex-wrap items-center justify-center gap-6 opacity-90 sm:gap-8 md:justify-end">
          {trust.institutions.map((inst, index) => (
            <div
              key={`${inst.acronym}-${index}`}
              className="flex items-center gap-2 rounded-lg bg-surface-container-lowest px-3 py-2 shadow-sm"
            >
              {inst.icon ? (
                <MaterialIcon name={inst.icon} className={`text-[24px] ${institutionToneClass(inst)}`} />
              ) : null}
              <span
                className={`text-headline-sm font-extrabold ${institutionToneClass(inst)}`}
                style={{ fontSize: "1.5rem" }}
              >
                {inst.acronym}
              </span>
              <span className="text-label-sm text-on-surface-variant leading-tight whitespace-pre">
                {inst.name}
              </span>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
