import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { TutorDetailView } from "@/components/tutor/tutor-detail-view";
import { fetchTutor } from "@/lib/api";
import { formatInstitutions } from "@/lib/institutions";

/**
 * Perfil público de un tutor.
 *
 * La vista interactiva (motor de reserva, reseñas) sigue en cliente, pero la
 * página resuelve el tutor en el servidor para emitir metadata propia (título,
 * descripción y OG con el nombre real) y para responder 404 cuando el id no
 * existe en lugar de mostrar un perfil vacío.
 */
type PageProps = { params: Promise<{ id: string }> };

export async function generateMetadata({ params }: PageProps): Promise<Metadata> {
  const { id } = await params;
  const result = await fetchTutor(id);

  if (!result.ok) {
    return {
      title: "Tutor no encontrado",
      robots: { index: false, follow: false },
    };
  }

  const tutor = result.data;
  const subjects = tutor.subjects.slice(0, 4).join(", ");
  const description = `${tutor.name} — ${tutor.credentials}, ${formatInstitutions(tutor) || tutor.institution}. Tutorías de ${subjects} a ₡${tutor.priceCrc.toLocaleString("es-CR")}/hora.`;

  return {
    title: `${tutor.name} — ${tutor.credentials}`,
    description,
    alternates: { canonical: `/tutores/${tutor.id}` },
    openGraph: {
      title: `${tutor.name} · TutHoras`,
      description,
      url: `/tutores/${tutor.id}`,
      type: "profile",
    },
  };
}

export default async function TutorDetailPage({ params }: PageProps) {
  const { id } = await params;
  const result = await fetchTutor(id);

  if (!result.ok) notFound();

  // El tutor ya está resuelto aquí: pasarlo evita que el cliente repita
  // `GET /api/tutors/{id}` (dos peticiones por visita antes de este cambio).
  return <TutorDetailView tutorId={id} tutor={result.data} />;
}
