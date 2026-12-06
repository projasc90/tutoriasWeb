import type { Metadata } from "next";
import Link from "next/link";
import { SiteHeader } from "@/components/landing/site-header";
import { getLandingContent } from "@/lib/landing/server";

export const metadata: Metadata = {
  title: "Términos y Condiciones",
  description:
    "Condiciones de uso de TutHoras: reservas, pagos por SINPE Móvil, política de cancelación y crédito al monedero, y obligaciones de tutores y estudiantes.",
  alternates: { canonical: "/terminos" },
  robots: { index: true, follow: true },
};

export const revalidate = 3600;

const LAST_UPDATED = "6 de diciembre de 2026";

export default async function TerminosPage() {
  const content = await getLandingContent();

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-3xl px-6 py-12 lg:py-16">
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            Términos y Condiciones
          </h1>
          <p className="mt-2 text-label-md text-on-surface-variant">
            Última actualización: {LAST_UPDATED}
          </p>

          <div className="mt-10 flex flex-col gap-8 text-body-md leading-relaxed text-on-surface-variant">
            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">1. Qué es TutHoras</h2>
              <p>
                TutHoras es una plataforma costarricense que conecta a estudiantes de colegio y
                universidad con docentes verificados para impartir tutorías individuales en línea.
                TutHoras actúa como intermediario: la tutoría la presta el docente, no la
                plataforma.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">2. Cuentas</h2>
              <p>
                El acceso se realiza con una cuenta de Google. Al iniciar sesión por primera vez se
                crea automáticamente una cuenta de estudiante. Eres responsable de la actividad de
                tu cuenta y de mantener el acceso a tu correo seguro.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                3. Reservas y horarios
              </h2>
              <p>
                Al reservar, el horario queda bloqueado para ti durante la ventana de pago que
                define la plataforma. Si no presentas el comprobante dentro de esa ventana, la
                reserva expira y el horario vuelve a quedar disponible. Puedes reservar bloques de
                hasta cuatro horas consecutivas con el mismo docente, que se pagan en un solo
                comprobante.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">4. Pagos por SINPE Móvil</h2>
              <p>
                El único método de pago habilitado es SINPE Móvil. El pago se realiza a la cuenta
                que la plataforma indica al crear la reserva y se confirma manualmente tras la
                revisión del comprobante. TutHoras no almacena credenciales bancarias.
              </p>
              <p className="mt-3">
                Un comprobante falso o que no corresponda al monto y la cuenta indicados puede
                provocar el rechazo de la reserva y la suspensión de la cuenta.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                5. Cancelaciones y monedero
              </h2>
              <p>
                Si el estudiante cancela con al menos el plazo de anticipación vigente (por defecto
                12 horas antes del inicio), el monto se acredita al monedero de TutHoras para
                futuras reservas. Si cancela dentro de ese plazo, no procede el crédito, porque el
                docente ya reservó ese tiempo.
              </p>
              <p className="mt-3">
                El saldo del monedero no es retirable en efectivo: solo se usa para reservar en la
                plataforma. Un pago realizado con saldo del monedero se confirma de inmediato.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                6. Obligaciones del docente
              </h2>
              <p>
                El docente debe acreditar su identidad, título y certificaciones, presentarse a las
                sesiones confirmadas y mantener información veraz en su perfil. La verificación la
                realiza el equipo de TutHoras y puede ser revocada si se detecta información falsa.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                7. Conducta y reseñas
              </h2>
              <p>
                Las reseñas solo pueden publicarse sobre sesiones efectivamente realizadas. No se
                permite contenido ofensivo, discriminatorio ni datos personales de terceros en las
                reseñas ni en los mensajes.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                8. Limitación de responsabilidad
              </h2>
              <p>
                TutHoras no garantiza resultados académicos. Su responsabilidad se limita al monto
                efectivamente pagado por la sesión afectada, en la medida que permita la legislación
                costarricense.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">9. Cambios</h2>
              <p>
                Podemos actualizar estos términos. La fecha de la última actualización aparece al
                inicio de esta página; el uso continuado de la plataforma implica su aceptación.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">10. Contacto</h2>
              <p>
                Para consultas sobre estos términos, visita la{" "}
                <Link href="/ayuda" className="text-primary font-semibold hover:underline">
                  página de ayuda
                </Link>
                .
              </p>
            </section>
          </div>
        </div>
      </main>
    </>
  );
}
