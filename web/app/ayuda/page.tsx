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

export const revalidate = 3600;

type Faq = { q: string; a: string };

const FAQS: Faq[] = [
  {
    q: "¿Cómo reservo una tutoría?",
    a: "Busca en el directorio, filtra por institución, valoración o disponibilidad, entra al perfil del docente y elige la materia y uno o varios horarios consecutivos. Después confirmas el pago con el comprobante SINPE.",
  },
  {
    q: "¿Cómo pago?",
    a: "El único método habilitado es SINPE Móvil. Al crear la reserva verás el número receptor y el monto exacto. Haz el SINPE, sube la imagen o PDF del comprobante y espera la confirmación del equipo.",
  },
  {
    q: "¿Cuánto tiempo tengo para pagar?",
    a: "La plataforma define una ventana de pago (por defecto 60 minutos). Si no subes el comprobante dentro de esa ventana, la reserva expira y el horario vuelve a quedar libre.",
  },
  {
    q: "¿Qué pasa si necesito cancelar?",
    a: "Si cancelas con la anticipación mínima vigente (por defecto 12 horas antes del inicio), el monto se acredita a tu monedero para futuras reservas. Si cancelas más tarde, no procede el crédito porque el docente ya reservó ese tiempo.",
  },
  {
    q: "¿Puedo retirar el saldo de mi monedero?",
    a: "No. El saldo del monedero solo sirve para reservar nuevas tutorías en TutHoras; no se puede convertir en efectivo.",
  },
  {
    q: "¿Dónde veo el enlace de la videollamada?",
    a: "En tu panel de reservas, cuando la sesión está confirmada. El enlace se habilita unos minutos antes del inicio y se abre en una pestaña nueva.",
  },
  {
    q: "¿Cómo me convierto en tutor?",
    a: "Entra a “Conviértete en tutor”, completa el formulario con tus datos y sube tu título, certificaciones e identificación. El equipo revisa la documentación antes de publicar tu perfil.",
  },
  {
    q: "¿Cómo escribo a TutHoras?",
    a: "Usa el canal de soporte publicado al pie del sitio. Si el problema es con una reserva concreta, incluye el número de confirmación.",
  },
];

export default async function AyudaPage() {
  const content = await getLandingContent();

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-3xl px-6 py-12 lg:py-16">
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            Ayuda y preguntas frecuentes
          </h1>
          <p className="mt-3 text-body-lg text-on-surface-variant">
            Lo esencial para reservar, pagar y resolver dudas sin tener que esperar respuesta.
          </p>

          <div className="mt-10 flex flex-col gap-3">
            {FAQS.map((faq) => (
              <details
                key={faq.q}
                className="group rounded-xl border border-outline-variant/50 bg-surface-container-lowest p-5 open:shadow-sm"
              >
                <summary className="flex cursor-pointer list-none items-center justify-between gap-4 text-title-sm font-bold text-on-surface">
                  {faq.q}
                  <MaterialIcon
                    name="expand_more"
                    className="shrink-0 text-[20px] text-on-surface-variant transition-transform group-open:rotate-180"
                  />
                </summary>
                <p className="mt-3 text-body-md leading-relaxed text-on-surface-variant">{faq.a}</p>
              </details>
            ))}
          </div>

          <div className="mt-12 rounded-xl bg-surface-container-low p-6">
            <h2 className="text-title-md font-bold text-on-surface">¿Sigue sin resolverse?</h2>
            <p className="mt-2 text-body-md text-on-surface-variant">
              Escríbenos con el número de confirmación de tu reserva. El canal de soporte vigente
              aparece en el pie de página.
            </p>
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
