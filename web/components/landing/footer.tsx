import Link from "next/link";

import { MaterialIcon } from "@/components/material-icon";
import type { LandingFooter, LandingLink } from "@/lib/types/landing";

/**
 * Pie de página de la portada. Textos, distintivos y columnas llegan de
 * `landing_settings`. El `{year}` del copyright se sustituye en render para no
 * tener que reeditar el contenido cada enero.
 */
export function SiteFooter({ footer }: { footer: LandingFooter }) {
  return (
    <footer className="w-full bg-surface-container-lowest shadow-[0_-1px_8px_rgba(0,0,0,0.03)]">
      <div className="mx-auto max-w-[1400px] px-6 pt-16 pb-12 lg:px-12">
        <div className="mb-14 grid grid-cols-1 gap-10 md:grid-cols-2 lg:grid-cols-5">
          <div className="flex flex-col gap-4 lg:col-span-2">
            <div className="flex items-center gap-3">
              <span
                aria-hidden
                className="grid h-8 w-8 place-items-center rounded-md bg-gradient-to-br from-primary to-primary-container text-lg font-extrabold text-on-primary leading-none"
              >
                {footer.brandLetter}
              </span>
              <span className="text-headline-sm font-bold tracking-tight text-primary">
                {footer.brandName}
              </span>
            </div>
            <p className="max-w-xs text-body-md text-on-surface-variant">
              {footer.description}
            </p>
            <div className="flex flex-col gap-2 pt-2">
              {footer.badges.map((badge, index) => (
                <span
                  key={`${badge.text}-${index}`}
                  className="inline-flex items-center gap-2 text-label-md text-on-surface-variant"
                >
                  <MaterialIcon name={badge.icon} className="text-primary text-[18px]" />
                  {badge.text}
                </span>
              ))}
            </div>
          </div>
          {footer.columns.map((column, index) => (
            <FooterColumn key={`${column.title}-${index}`} title={column.title} items={column.links} />
          ))}
        </div>
        <div className="flex flex-col items-start justify-between gap-3 border-t border-outline-variant/60 pt-6 sm:flex-row sm:items-center">
          <p className="text-label-md text-on-surface-variant">
            {footer.copyright.replace("{year}", String(new Date().getFullYear()))}
          </p>
          <p className="text-label-md text-on-surface-variant">{footer.footnote}</p>
        </div>
      </div>
    </footer>
  );
}

function FooterColumn({ title, items }: { title: string; items: LandingLink[] }) {
  // Los enlaces ocultos desde el editor se conservan en el documento pero no
  // se pintan; una columna sin enlaces visibles mantiene su título.
  const visibleItems = items.filter((item) => !item.hidden);

  return (
    <div className="flex flex-col gap-3">
      <h3 className="text-on-surface text-title-md font-bold">{title}</h3>
      <ul className="flex flex-col gap-2">
        {visibleItems.map((item, index) => (
          <li key={`${item.label}-${index}`}>
            {item.href ? (
              <Link
                href={item.href}
                className="text-on-surface-variant hover:text-on-surface text-body-md transition-colors"
              >
                {item.label}
              </Link>
            ) : (
              <span className="text-on-surface-variant/70 text-body-md">{item.label}</span>
            )}
          </li>
        ))}
      </ul>
    </div>
  );
}
