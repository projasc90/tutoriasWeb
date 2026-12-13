import type { Metadata } from "next";
import Link from "next/link";
import { SiteHeader } from "@/components/landing/site-header";
import { MaterialIcon } from "@/components/material-icon";
import { getLandingContent } from "@/lib/landing/server";

export const metadata: Metadata = {
  title: "Ayuda y preguntas frecuentes",
  description:
    "Cómo reservar, cómo pagar con SINPE Móvil, qué pasa si cancelo, cómo funciona el monedero y cómo contactar a TutHoras.",
  alternates: { canonical: "/ayuda" },
  robots: { index: true, follow: true },
};

// Mismo criterio que las páginas legales: el Admin edita las preguntas y el
// cambio debe verse sin esperar una hora.
export const revalidate = 60;

export default async function AyudaPage() {
  const content = await getLandingContent();
  const help = content.help;

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-3xl px-6 py-12 lg:py-16">
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            {help.title}
          </h1>
          <p className="mt-3 text-body-lg text-on-surface-variant">{help.intro}</p>

          <div className="mt-10 flex flex-col gap-3">
            {help.items.map((faq, index) => (
              <details
                key={`${faq.question}-${index}`}
                className="group rounded-xl border border-outline-variant/50 bg-surface-container-lowest p-5 open:shadow-sm"
              >
                <summary className="flex cursor-pointer list-none items-center justify-between gap-4 text-title-sm font-bold text-on-surface">
                  {faq.question}
                  <MaterialIcon
                    name="expand_more"
                    className="shrink-0 text-[20px] text-on-surface-variant transition-transform group-open:rotate-180"
                  />
                </summary>
                <p className="mt-3 text-body-md leading-relaxed text-on-surface-variant">
                  {faq.answer}
                </p>
              </details>
            ))}
          </div>

          <div className="mt-12 rounded-xl bg-surface-container-low p-6">
            <h2 className="text-title-md font-bold text-on-surface">{help.contactTitle}</h2>
            <p className="mt-2 text-body-md text-on-surface-variant">{help.contactDescription}</p>
            <div className="mt-4 flex flex-wrap gap-3">
              <Link
                href="/tutores"
                className="rounded-full bg-primary px-5 py-2.5 text-label-md font-semibold text-on-primary transition-opacity hover:opacity-90"
              >
                Buscar tutores
              </Link>
              <Link
                href="/terminos"
                className="rounded-full border border-outline-variant px-5 py-2.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container"
              >
                Leer los términos
              </Link>
            </div>
          </div>
        </div>
      </main>
    </>
  );
}
