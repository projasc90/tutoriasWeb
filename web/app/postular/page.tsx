import type { Metadata } from "next";
import { SiteHeader } from "@/components/landing/site-header";
import { MaterialIcon } from "@/components/material-icon";
import { OnboardingWizard } from "@/components/onboarding/onboarding-wizard";
import { getLandingContent } from "@/lib/landing/server";

export const metadata: Metadata = {
  title: "Postular como Docente — TutHoras",
  description:
    "Regístrate como tutor verificado de TutHoras, seas docente de colegio o universidad. Completa tu perfil en 4 pasos; nuestro equipo verifica tu título y atestados en ≤48 horas.",
};

/**
 * Página de postulación. La columna de contexto (insignia, titular, párrafo y
 * ventajas) sale del nodo `postular` del contenido editable en
 * `/admin/landing`, con la misma ventana de revalidación de 60 s que la portada.
 * El formulario en sí no es contenido: es el wizard de onboarding.
 */
export default async function PostularPage() {
  const content = await getLandingContent();
  const postular = content.postular;

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-[1400px] px-6 py-12 lg:px-12 lg:py-16">
          <div className="grid grid-cols-1 gap-12 lg:grid-cols-12">
            {/* Columna de contexto (propuesta de valor) */}
            <aside className="lg:col-span-5">
              <span className="mb-4 inline-block rounded-full bg-primary-container/15 px-3 py-1 text-label-md font-semibold text-primary">
                {postular.badge}
              </span>
              <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
                {postular.title}
              </h1>
              <p className="mt-4 max-w-md text-body-lg leading-relaxed text-on-surface-variant">
                {postular.description}
              </p>

              <ul className="mt-8 flex flex-col gap-4">
                {postular.perks.map((perk, index) => (
                  <Perk key={`${perk.icon}-${index}`} icon={perk.icon} text={perk.text} />
                ))}
              </ul>
            </aside>

            {/* Wizard */}
            <section className="lg:col-span-7" aria-label="Formulario de postulación">
              <OnboardingWizard />
            </section>
          </div>
        </div>
      </main>
    </>
  );
}

function Perk({ icon, text }: { icon: string; text: string }) {
  return (
    <li className="flex items-center gap-3">
      <span className="grid h-10 w-10 shrink-0 place-items-center rounded-lg bg-primary-container/15 text-primary">
        <MaterialIcon name={icon} className="text-[20px]" />
      </span>
      <span className="text-body-md font-semibold text-on-surface">{text}</span>
    </li>
  );
}
