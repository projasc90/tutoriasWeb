import type { Metadata } from "next";
import Link from "next/link";
import { SiteHeader } from "@/components/landing/site-header";
import { getLandingContent } from "@/lib/landing/server";

export const metadata: Metadata = {
  title: "Política de Privacidad",
  description:
    "Qué datos recopila TutHoras, para qué los usa, con quién los comparte y cómo ejercer tus derechos sobre ellos.",
  alternates: { canonical: "/privacidad" },
  robots: { index: true, follow: true },
};

export const revalidate = 3600;

const LAST_UPDATED = "6 de diciembre de 2026";

export default async function PrivacidadPage() {
  const content = await getLandingContent();

  return (
    <>
      <SiteHeader chrome={content.chrome.nav} />
      <main className="flex-1 bg-surface">
        <div className="mx-auto max-w-3xl px-6 py-12 lg:py-16">
          <h1 className="text-headline-lg font-bold tracking-tight text-on-surface">
            Política de Privacidad
          </h1>
          <p className="mt-2 text-label-md text-on-surface-variant">
            Última actualización: {LAST_UPDATED}
          </p>

          <div className="mt-10 flex flex-col gap-8 text-body-md leading-relaxed text-on-surface-variant">
            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">1. Qué datos tratamos</h2>
              <ul className="ml-5 list-disc space-y-2">
                <li>
                  <strong className="text-on-surface">Identidad:</strong> nombre, correo y foto de
                  perfil que obtenemos de tu cuenta de Google al iniciar sesión.
                </li>
                <li>
                  <strong className="text-on-surface">Contacto:</strong> número de teléfono que
                  indiques en el comprobante de pago.
                </li>
                <li>
                  <strong className="text-on-surface">Reservas y pagos:</strong> sesiones, montos,
                  comprobantes SINPE subidos y el historial de tu monedero.
                </li>
                <li>
                  <strong className="text-on-surface">Documentos del docente:</strong> título,
                  certificaciones e identificación, usados solo para verificación.
                </li>
                <li>
                  <strong className="text-on-surface">Uso técnico:</strong> registros de acceso y
                  errores, con un identificador de petición para diagnóstico.
                </li>
              </ul>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">2. Para qué los usamos</h2>
              <p>
                Para operar la plataforma: crear y gestionar tu cuenta, procesar reservas y pagos,
                verificar tutores, habilitar el enlace de la videollamada, mostrarte tu historial y
                atender consultas. No vendemos tus datos.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">
                3. Con quién los compartimos
              </h2>
              <p>
                Solo con los proveedores necesarios para prestar el servicio: Google (inicio de
                sesión y videollamadas), el proveedor de base de datos y el de almacenamiento de
                archivos. El docente ve únicamente los datos necesarios para la sesión (por ejemplo,
                tu nombre y la materia reservada).
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">4. Cuánto tiempo</h2>
              <p>
                Conservamos los datos mientras tu cuenta esté activa. Los comprobantes de pago y el
                historial de reservas se conservan por el plazo necesario para atender
                reclamaciones y cumplir obligaciones contables.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">5. Seguridad</h2>
              <p>
                Las contraseñas no se almacenan: el acceso es con Google. Los archivos sensibles
                están en un almacenamiento privado y solo se descargan con autorización expresa. Los
                documentos de verificación solo los consulta el equipo de TutHoras.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">6. Tus derechos</h2>
              <p>
                Puedes solicitar acceso, corrección o eliminación de tus datos escribiendo al canal
                de contacto de la{" "}
                <Link href="/ayuda" className="text-primary font-semibold hover:underline">
                  página de ayuda
                </Link>
                . Si tu cuenta se desactiva, tus datos dejan de ser visibles públicamente.
              </p>
            </section>

            <section>
              <h2 className="mb-3 text-title-md font-bold text-on-surface">7. Cookies</h2>
              <p>
                Usamos almacenamiento local del navegador para mantener tu sesión iniciada. No
                utilizamos cookies publicitarias ni de seguimiento de terceros.
              </p>
            </section>
          </div>
        </div>
      </main>
    </>
  );
}
