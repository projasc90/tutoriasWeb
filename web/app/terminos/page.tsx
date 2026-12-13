import type { Metadata } from "next";
import Link from "next/link";
import { SiteHeader } from "@/components/landing/site-header";
import { getLandingContent } from "@/lib/landing/server";
import { formatLegalDate } from "@/lib/landing/legal";

export const metadata: Metadata = {
  title: "Términos y Condiciones",
  description:
    "Condiciones de uso de TutHoras: reservas, pagos por SINPE Móvil, política de cancelación y crédito al monedero, y obligaciones de tutores y estudiantes.",
  alternates: { canonical: "/terminos" },
  robots: { index: true, follow: true },
};

// 60 s y no 3600: el Admin edita este texto desde /admin/landing y espera verlo
// sin tener que esperar una hora. Es una página de texto: el coste es mínimo.
export const revalidate = 60;

export default async function TerminosPage() {
  const content = await getLandingContent();
  const page = content.legal.terms;

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-3xl px-6 py-12 lg:py-16">
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            {page.title}
          </h1>
          <p className="mt-2 text-label-md text-on-surface-variant">
            Última actualización: {formatLegalDate(page.updatedAt)}
          </p>

          <div className="mt-10 flex flex-col gap-8 text-body-md leading-relaxed text-on-surface-variant">
            {page.sections.map((section, index) => (
              <section key={`${section.heading}-${index}`}>
                <h2 className="mb-3 text-title-md font-bold text-on-surface">
                  {index + 1}. {section.heading}
                </h2>
                {section.paragraphs.map((paragraph, i) => (
                  <p key={i} className={i > 0 ? "mt-3" : undefined}>
                    {paragraph}
                  </p>
                ))}
                {section.bullets && section.bullets.length > 0 && (
                  <ul className="mt-3 ml-5 list-disc space-y-2">
                    {section.bullets.map((bullet, i) => (
                      <li key={i}>
                        <strong className="text-on-surface">{bullet.label}:</strong> {bullet.text}
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            ))}
          </div>

          <p className="mt-10 text-label-md text-on-surface-variant">
            ¿Dudas sobre estos términos? Consulta la{" "}
            <Link href="/ayuda" className="text-primary font-semibold hover:underline">
              página de ayuda
            </Link>
            .
          </p>
        </div>
      </main>
    </>
  );
}
