"use client";

/**
 * Perfil del tutor (Stitch 02): layout 2 columnas.
 * Izquierda: header del perfil + enfoque pedagógico + materias (seleccionables)
 * + credenciales + reseñas. Derecha sticky: motor de reserva sincronizado
 * con la materia elegida. Datos reales: GET /api/tutors/{id} + /slots.
 */

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { SiteHeader } from "@/components/landing/site-header";
import { MaterialIcon } from "@/components/material-icon";
import { useTutor } from "@/hooks/use-tutor";
import { useTutorSlots } from "@/hooks/use-tutor-slots";
import { useReservation } from "@/hooks/use-reservation";
import { useAuth } from "@/hooks/use-auth";
import { useToast } from "@/hooks/use-toast";
import { fetchWallet } from "@/lib/api";
import type { Slot } from "@/lib/api";
import { TutorProfileHeader } from "@/components/tutor/tutor-profile-header";
import { SubjectCards } from "@/components/tutor/subject-cards";
import { BookingEngine } from "@/components/tutor/booking-engine";
import { StarRow, TutorRating } from "@/components/tutor/tutor-rating";
import { useTutorReviews } from "@/hooks/use-tutor-reviews";

export default function TutorDetailPage() {
  const params = useParams<{ id: string }>();
  const tutorId = params?.id ?? "";
  const router = useRouter();
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;
  const userId = authState.status === "authenticated" ? authState.session.id : null;

  const { tutor, isLoading, isError, error } = useTutor(tutorId || null);
  const { state: slotsState } = useTutorSlots(tutorId || null, token ?? undefined);
  const { state: reviewsState, loadMore } = useTutorReviews(tutorId || null);
  const reservation = useReservation();
  const toast = useToast();

  const [selectedSubject, setSelectedSubject] = useState<string | null>(null);
  const [selectedSlotIds, setSelectedSlotIds] = useState<string[]>([]);
  const [wallet, setWallet] = useState<number | null>(null);
  const [payWithWallet, setPayWithWallet] = useState(false);
  // Slot pendiente de preseleccionar tras volver del login (?slot=...)
  const [pendingSlotId, setPendingSlotId] = useState<string | null>(null);

  const isAnonymous = authState.status === "anonymous";

  // Saldo disponible solo con sesión (para el toggle de pago con monedero)
  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    (async () => {
      const result = await fetchWallet(token);
      if (cancelled) return;
      if (result.ok) setWallet(result.data.balanceCrc);
    })();
    return () => { cancelled = true; };
  }, [token]);

  // Retorno del login con slot preservado: preseleccionar cuando cargue el catálogo
  useEffect(() => {
    let cancelled = false;
    void (async () => {
      await Promise.resolve();
      const slotFromUrl = new URLSearchParams(window.location.search).get("slot");
      if (!cancelled && slotFromUrl) setPendingSlotId(slotFromUrl);
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (!pendingSlotId || slotsState.status !== "success") return;
    if (!slotsState.data.some((s) => s.id === pendingSlotId)) return;
    let cancelled = false;
    void (async () => {
      await Promise.resolve();
      if (!cancelled) {
        setSelectedSlotIds([pendingSlotId]);
        setPendingSlotId(null);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [pendingSlotId, slotsState]);

  const slots: Slot[] = slotsState.status === "success" ? slotsState.data : [];

  // Alterna una hora. El motor deshabilita las que romperían la continuidad, así
  // que aquí basta con marcar/desmarcar.
  const onToggleSlot = (id: string) => {
    setSelectedSlotIds((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id],
    );
  };

  const initials = useMemo(() => {
    if (!tutor) return "";
    return tutor.name
      .replace(/^(Dr\.|Dra\.|Ing\.|Prof\.|M\.Sc\.)\s+/, "")
      .split(" ")
      .slice(0, 2)
      .map((w) => w[0])
      .join("")
      .toUpperCase();
  }, [tutor]);

  const onReserve = async () => {
    // Validaciones previas: se avisan como toast además del estado del CTA,
    // para que el usuario vea el motivo aunque el botón esté fuera de pantalla.
    if (!selectedSubject) {
      toast.error("Elige la materia que quieres preparar antes de reservar.");
      return;
    }
    if (selectedSlotIds.length === 0) {
      toast.error("Selecciona al menos un horario disponible.");
      return;
    }
    if (!token || !userId) return;

    // Clave de idempotencia de longitud FIJA: la columna `idempotency_key` es
    // varchar(100) y una clave compuesta con los ids de los slots la desbordaba
    // (1 slot = 101 caracteres). El uuid no depende del número de sesiones.
    const idempotencyKey = `block-${crypto.randomUUID()}`;
    const result = await reservation.createBlock(token, {
      slotIds: selectedSlotIds,
      idempotencyKey,
      subject: selectedSubject,
      useWalletBalance: payWithWallet || undefined,
    });
    if (result.ok) {
      toast.success(
        selectedSlotIds.length > 1
          ? `Reserva creada con ${selectedSlotIds.length} sesiones.`
          : "Reserva creada.",
      );
      // Pagado con saldo: las reservas nacen Confirmed → directo al panel
      if (result.data.status === "Confirmed") {
        router.push("/estudiante/reservas");
      } else {
        router.push(`/checkout/${result.data.id}`);
      }
    } else {
      toast.error(result.error);
    }
  };

  if (isLoading) {
    return (
      <>
        <SiteHeader />
        <main className="flex min-h-screen flex-1 flex-col bg-background">
          <div className="mx-auto max-w-7xl px-6 py-16 text-center">
            <p className="text-body-lg text-on-surface-variant">Cargando tutor…</p>
          </div>
        </main>
      </>
    );
  }

  if (isError || !tutor) {
    return (
      <>
        <SiteHeader />
        <main className="flex min-h-screen flex-1 flex-col bg-background">
          <div className="mx-auto max-w-7xl px-6 py-16 text-center">
            <p className="text-body-lg text-on-surface-variant">{error ?? "Tutor no disponible"}</p>
            <Link href="/tutores" className="mt-4 inline-block text-primary hover:underline">
              Volver al directorio
            </Link>
          </div>
        </main>
      </>
    );
  }

  return (
    <>
      <SiteHeader />
      <main className="flex-1 bg-background">
        <div className="relative mx-auto w-full max-w-7xl px-4 py-8 sm:px-6 lg:px-12">
          {/* Glow ambiental (solo decorativo) */}
          <div className="pointer-events-none absolute -z-10 left-1/4 top-10 h-96 w-96 rounded-full bg-primary-fixed/30 blur-3xl" />

          {/* Breadcrumb */}
          <div className="mb-6 flex items-center gap-1.5 text-label-md text-on-surface-variant">
            <Link href="/tutores" className="flex items-center gap-1 transition-colors hover:text-primary">
              <MaterialIcon name="home" className="text-[16px]" />
              Tutores
            </Link>
            <MaterialIcon name="chevron_right" className="text-[14px]" />
            <span className="font-semibold text-on-surface">{tutor.name}</span>
          </div>

          {/* Grid 2 columnas */}
          <div className="grid grid-cols-1 items-start gap-8 lg:grid-cols-12">
            {/* Izquierda */}
            <div className="space-y-6 lg:col-span-7 xl:col-span-8">
              <TutorProfileHeader tutor={tutor} initials={initials} />

              {/* Enfoque pedagógico */}
              <div className="space-y-4 rounded-xl bg-surface-container-lowest p-6 shadow-sm">
                <div className="flex items-center justify-between">
                  <h2 className="flex items-center gap-2 text-headline-md text-on-surface">
                    <MaterialIcon name="psychology" className="text-primary" />
                    Enfoque Pedagógico &amp; Metodología
                  </h2>
                  <span className="rounded-full bg-surface-container px-2.5 py-0.5 text-label-sm font-bold text-on-surface">
                    12 Años de Cátedra
                  </span>
                </div>
                <p className="text-body-lg text-on-surface-variant">{tutor.bio}</p>
                <div className="grid grid-cols-1 gap-4 pt-2 md:grid-cols-3">
                  {[
                    ["Diagnóstico Conceptual", "Identificamos vacíos en pre-cálculo y álgebra previa que frenan la comprensión del tema actual."],
                    ["Resolución Guiada", "Trabajo en vivo en pizarra infinita: desarrollo sistemático paso a paso de problemas con trampas típicas de examen."],
                    ["Entregable Post-Sesión", "Envío inmediato del PDF indexado con ejercicios resueltos y banco de práctica."],
                  ].map(([t, d], i) => (
                    <div key={t} className="space-y-2 rounded-lg bg-surface-container-low p-4">
                      <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary-fixed font-bold text-primary">{i + 1}</div>
                      <h3 className="text-title-md text-on-surface">{t}</h3>
                      <p className="text-body-md text-on-surface-variant">{d}</p>
                    </div>
                  ))}
                </div>
              </div>

              {/* Materias (seleccionables → sincronizan el motor) */}
              <div className="space-y-2">
                <SubjectCards
                  subjects={tutor.subjects}
                  priceCrc={tutor.priceCrc}
                  selected={selectedSubject}
                  onSelect={setSelectedSubject}
                />
                {/* La materia es obligatoria y se guarda en la reserva: el tutor
                    necesita saber qué preparar antes de la sesión. */}
                {!selectedSubject && (
                  <p
                    role="status"
                    className="flex items-center gap-2 rounded-lg bg-surface-container-low px-3 py-2 text-label-md text-on-surface-variant"
                  >
                    <MaterialIcon name="info" className="text-[18px] text-primary" />
                    Elige una materia para habilitar la reserva.
                  </p>
                )}
              </div>

              {/* Credenciales */}
              <div className="space-y-4 rounded-xl bg-surface-container-lowest p-6 shadow-sm">
                <h2 className="flex items-center gap-2 text-headline-md text-on-surface">
                  <MaterialIcon name="workspace_premium" className="text-primary" />
                  Atestados y Credenciales Académicas
                </h2>
                <div className="flex items-start gap-3">
                  <div className="shrink-0 rounded-lg bg-surface-container p-2 text-primary">
                    <MaterialIcon name="school" className="text-[24px]" />
                  </div>
                  <div className="flex-1">
                    <div className="flex items-center justify-between">
                      <h4 className="text-title-md font-bold text-on-surface">{tutor.credentials}</h4>
                      <span className="flex items-center gap-1 text-label-sm font-bold text-primary">
                        <MaterialIcon name="verified" className="text-[14px]" /> Verificado por TutHoras
                      </span>
                    </div>
                    <p className="text-body-md text-on-surface-variant">{tutor.institution}</p>
                  </div>
                </div>
              </div>

              {/* Reseñas */}
              <div className="space-y-5 rounded-xl bg-surface-container-lowest p-6 shadow-sm">
                <div className="flex flex-col justify-between gap-2 sm:flex-row sm:items-center">
                  <div>
                    <h2 className="flex items-center gap-2 text-headline-md text-on-surface">
                      <MaterialIcon name="star" filled className="text-tertiary" />
                      Reseñas Verificadas de Estudiantes
                    </h2>
                    <p className="text-body-md text-on-surface-variant">
                      Solo alumnos que completaron sesiones pagadas pueden calificar.
                    </p>
                  </div>
                  <div className="flex items-center gap-2 rounded-lg bg-surface-container-low px-3 py-1.5">
                    {tutor.reviews > 0 ? (
                      <>
                        <StarRow stars={tutor.rating} />
                        <span className="font-bold text-on-surface">
                          {tutor.rating.toFixed(2)} / 5.0
                        </span>
                        <span className="text-label-sm text-on-surface-variant">
                          ({tutor.reviews})
                        </span>
                      </>
                    ) : (
                      <TutorRating rating={tutor.rating} reviews={tutor.reviews} size="md" />
                    )}
                  </div>
                </div>

                {reviewsState.status === "loading" && (
                  <p className="text-body-md text-on-surface-variant">Cargando reseñas…</p>
                )}

                {reviewsState.status === "error" && (
                  <p className="text-body-md text-error">{reviewsState.error}</p>
                )}

                {reviewsState.status === "success" && reviewsState.data.length === 0 && (
                  <div className="rounded-xl bg-surface-container-low p-6 text-center">
                    <MaterialIcon
                      name="rate_review"
                      className="text-[32px] text-on-surface-variant"
                    />
                    <p className="mt-2 text-body-md font-semibold text-on-surface">
                      Este tutor aún no tiene reseñas
                    </p>
                    <p className="text-label-md text-on-surface-variant">
                      Sé el primero en calificar una sesión completada.
                    </p>
                  </div>
                )}

                {reviewsState.status === "success" && reviewsState.data.length > 0 && (
                  <ul className="space-y-3">
                    {reviewsState.data.map((review) => (
                      <li key={review.id} className="rounded-xl bg-surface-container-low p-4 space-y-2">
                        <div className="flex flex-wrap items-center gap-3">
                          <div className="grid h-10 w-10 place-items-center rounded-full bg-primary-container text-label-md font-bold text-on-primary-container">
                            {review.studentDisplayName.slice(0, 2).toUpperCase()}
                          </div>
                          <div>
                            <h4 className="leading-tight text-title-md text-on-surface">
                              {review.studentDisplayName}
                            </h4>
                            <span className="text-label-sm text-secondary">
                              {new Date(review.createdAt).toLocaleDateString("es-CR", {
                                year: "numeric",
                                month: "long",
                                day: "numeric",
                              })}
                            </span>
                          </div>
                          <StarRow stars={review.stars} className="ml-auto" />
                        </div>
                        {review.comment && (
                          <p className="text-body-md text-on-surface-variant">“{review.comment}”</p>
                        )}
                        <div className="flex items-center gap-1 text-label-sm font-semibold text-primary">
                          <MaterialIcon name="check_circle" className="text-[14px]" />
                          Sesión verificada
                          {review.updatedAt && (
                            <span className="font-normal text-on-surface-variant">
                              · editada
                            </span>
                          )}
                        </div>
                      </li>
                    ))}
                  </ul>
                )}

                {reviewsState.status === "success" && reviewsState.loadError && (
                  <p role="alert" className="text-label-md text-error">
                    {reviewsState.loadError}
                  </p>
                )}

                {reviewsState.status === "success" && reviewsState.hasMore && (
                  <button
                    type="button"
                    onClick={() => void loadMore()}
                    disabled={reviewsState.isLoadingMore}
                    className="w-full rounded-lg border border-outline px-4 py-2.5 text-label-md font-semibold text-on-surface-variant transition-colors hover:border-primary hover:text-primary disabled:opacity-50"
                  >
                    {reviewsState.isLoadingMore
                      ? "Cargando…"
                      : `Ver más reseñas (${reviewsState.totalCount - reviewsState.data.length})`}
                  </button>
                )}
              </div>
            </div>

            {/* Derecha: motor de reserva sticky */}
            <div className="lg:col-span-5 xl:col-span-4">
              <BookingEngine
                tutorName={tutor.name}
                slots={slots}
                selectedSlotIds={selectedSlotIds}
                onToggleSlot={onToggleSlot}
                priceCrc={tutor.priceCrc}
                wallet={wallet}
                payWithWallet={payWithWallet}
                onPayWithWalletChange={setPayWithWallet}
                disabled={!token}
                loading={reservation.state.status === "loading"}
                onSubmit={onReserve}
                requiresLogin={isAnonymous}
                subject={selectedSubject}
                loginHref={
                  isAnonymous
                    ? `/login?redirect=${encodeURIComponent(`/tutores/${tutorId}`)}` +
                      (selectedSlotIds[0] ?? pendingSlotId ? `&slot=${selectedSlotIds[0] ?? pendingSlotId}` : "")
                    : null
                }
              />
            </div>
          </div>
        </div>
      </main>
    </>
  );
}
