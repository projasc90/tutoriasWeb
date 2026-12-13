"use client";

/**
 * Checkout (Stitch 03): stepper 3 pasos + banner temporizador + layout 2 columnas.
 * Izquierda: detalles de la clase + método de pago (único método: SINPE Móvil,
 * ADR-014). Derecha sticky: tutor snapshot + resumen de orden + confirmación.
 * El endpoint POST /comprobante valida automáticamente y deja la reserva en
 * PendingPayment con el comprobante adjunto; polling cada 3s hasta confirmar.
 */

import { useEffect, useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { SiteHeader } from "@/components/landing/site-header";
import { MaterialIcon } from "@/components/material-icon";
import { useAuth } from "@/hooks/use-auth";
import { useReservation, useReservationPoll } from "@/hooks/use-reservation";
import { useToast } from "@/hooks/use-toast";
import { useTutor } from "@/hooks/use-tutor";
import { useSinpeAccount } from "@/hooks/use-sinpe-account";
import { uploadComprobante, updateReservationTopics, tutorPhotoUrl, timeZoneLabelOf } from "@/lib/api";
import { formatCrc } from "@/lib/time";
import type { Reservation } from "@/lib/api";
import { CheckoutStepper } from "@/components/checkout/checkout-stepper";
import { TimerBanner } from "@/components/checkout/timer-banner";
import { BookingDetails } from "@/components/checkout/booking-details";
import { PaymentMethodCard } from "@/components/checkout/payment-method-card";
import { OrderSummary, type SubmitStateLite } from "@/components/checkout/order-summary";
import {
  ConfirmedView,
  RejectedView,
  ExpiredView,
  CancelledView,
} from "@/components/checkout/terminal-views";

const POLL_MS = 3000;

export default function CheckoutPage() {
  const params = useParams<{ id: string }>();
  const reservationId = params?.id ?? "";
  const { state: authState } = useAuth();
  const token = authState.status === "authenticated" ? authState.session.token : null;

  const { reservation, error: pollError } = useReservationPoll(token, reservationId || null, POLL_MS);
  const reservationApi = useReservation();
  const toast = useToast();

  const [confirmationNumber, setConfirmationNumber] = useState("");
  const [phone, setPhone] = useState("");
  const [topics, setTopics] = useState("");
  const [topicsLoaded, setTopicsLoaded] = useState(false);
  const [proof, setProof] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);

  // Si el estudiante ya había escrito los temas (volvió al checkout), se
  // precargan una sola vez. Patrón «adjust state during render»: así el polling
  // no pisa lo que está escribiendo.
  if (!topicsLoaded && reservation) {
    setTopicsLoaded(true);
    setTopics(reservation.topics ?? "");
  }

  // El monto del comprobante es siempre el precio de la reserva (validación
  // exacta del backend); se muestra y envía tal cual.

  // Reloj para la cuenta regresiva: tick de 1 s (antes era de 30 s, así que el
  // contador ni siquiera bajaba al ritmo real).
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), 1_000);
    return () => clearInterval(t);
  }, []);

  if (!token) return <NotLoggedIn />;

  if (!reservation) {
    return (
      <Shell>
        <div className="mx-auto max-w-md px-6 py-16 text-center">
          <div className="rounded-xl bg-surface-container-lowest p-8 shadow-sm">
            <p className="text-body-lg text-on-surface-variant">{pollError ?? "Cargando reserva…"}</p>
          </div>
        </div>
      </Shell>
    );
  }

  if (reservation.status === "Confirmed") return <ConfirmedView reservation={reservation} />;
  if (reservation.status === "Rejected") return <RejectedView reservation={reservation} />;
  if (reservation.status === "Expired") return <ExpiredView />;
  if (reservation.status === "Cancelled") return <CancelledView />;

  return (
    <CheckoutForm
      reservation={reservation}
      confirmationNumber={confirmationNumber}
      setConfirmationNumber={setConfirmationNumber}
      phone={phone}
      setPhone={setPhone}
      topics={topics}
      setTopics={setTopics}
      proof={proof}
      setProof={setProof}
      uploading={uploading}
      setUploading={setUploading}
      now={now}
      submitState={reservationApi.state}
      submit={async () => {
        // El archivo del comprobante es obligatorio: se sube al storage primero
        // y su referencia viaja en el envío (el servidor valida tipo y tamaño
        // reales y que cuelgue del propio estudiante).
        if (!proof) {
          const message = "Adjunta el comprobante del pago antes de confirmar.";
          toast.error(message);
          return { ok: false, error: message };
        }
        if (!confirmationNumber.trim()) {
          const message = "Escribe el número de comprobante del SINPE.";
          toast.error(message);
          return { ok: false, error: message };
        }

        setUploading(true);
        const uploaded = await uploadComprobante(token, proof, reservation.id);
        setUploading(false);
        if (!uploaded.ok) {
          toast.error(uploaded.error);
          return { ok: false, error: uploaded.error };
        }

        // Los temas son opcionales y no bloquean el pago: si fallan se avisa y
        // se sigue (el estudiante puede reenviarlos al recargar el checkout).
        const trimmedTopics = topics.trim();
        if (trimmedTopics && trimmedTopics !== (reservation.topics ?? "")) {
          const topicsResult = await updateReservationTopics(token, reservation.id, trimmedTopics);
          if (!topicsResult.ok) toast.error(topicsResult.error);
        }

        const result = await reservationApi.submitComprobante(token, reservation.id, {
          confirmationNumber,
          // El comprobante es único para todo el bloque: se declara el monto total
          // (precio de las sesiones + cargo de servicio).
          amountCrc: reservation.paymentInfo?.amountCrc ?? reservation.group?.totalCrc ?? reservation.totalCrc,
          phone: phone || null,
          comprobante: uploaded.data,
        });

        if (result.ok) {
          toast.success("Comprobante enviado. Estamos revisándolo.");
        } else {
          toast.error(result.error);
        }
        return result;
      }}
      onSubmitted={() => setConfirmationNumber("")}
    />
  );
}

function Shell({ children }: { children: React.ReactNode }) {
  return (
    <>
      <SiteHeader />
      <main className="flex min-h-screen flex-1 flex-col bg-background">{children}</main>
    </>
  );
}

function NotLoggedIn() {
  return (
    <Shell>
      <div className="mx-auto max-w-md px-6 py-16 text-center">
        <div className="rounded-xl bg-surface-container-lowest p-8 shadow-sm">
          <div className="mx-auto grid h-16 w-16 place-items-center rounded-full bg-surface-container-high text-on-surface-variant">
            <MaterialIcon name="lock" className="text-[28px]" />
          </div>
          <h1 className="mt-4 text-headline-md font-bold text-on-surface">Inicia sesión para continuar</h1>
          <p className="mt-2 text-body-md text-on-surface-variant">
            Necesitas una cuenta para subir el comprobante y completar la reserva.
          </p>
          <Link href="/login" className="mt-6 inline-flex items-center gap-2 rounded-lg bg-primary px-5 py-3 text-label-md font-bold text-on-primary">
            Iniciar sesión
          </Link>
        </div>
      </div>
    </Shell>
  );
}

type CheckoutFormProps = {
  reservation: Reservation;
  confirmationNumber: string;
  setConfirmationNumber: (v: string) => void;
  phone: string;
  setPhone: (v: string) => void;
  topics: string;
  setTopics: (v: string) => void;
  proof: File | null;
  setProof: (file: File | null) => void;
  uploading: boolean;
  setUploading: (v: boolean) => void;
  now: number;
  submitState: SubmitStateLite;
  submit: () => Promise<{ ok: boolean; error?: string }>;
  onSubmitted: () => void;
};

function CheckoutForm(props: CheckoutFormProps) {
  const {
    reservation, confirmationNumber, setConfirmationNumber,
    phone, setPhone,
    topics, setTopics,
    proof, setProof, uploading,
    now, submitState, submit, onSubmitted,
  } = props;

  // Datos del tutor para el snapshot (catálogo real; null-safe si aún carga)
  const { tutor } = useTutor(reservation.tutorId || null);
  // Cuenta SINPE configurada por el Admin: número, titular y motivo.
  const { state: sinpeState } = useSinpeAccount();

  const payment = reservation.paymentInfo;
  // Prioridad: lo que devolvió la creación (201) → la cuenta configurada → vacío.
  const sinpeAccount = sinpeState.status === "success" ? sinpeState.data : null;
  const receptorPhone = payment?.receptorPhone ?? sinpeAccount?.receptorPhone ?? "";
  const receptorName = payment?.receptorName ?? sinpeAccount?.receptorName ?? "";
  const paymentReason = payment?.paymentReason ?? sinpeAccount?.paymentReason ?? "";
  // En un bloque, el comprobante cubre la suma de todas las sesiones (PaymentInfo
  // ya trae ese total en la respuesta de creación; Group lo repite al recargar).
  const group = reservation.group ?? null;
  // El comprobante debe cubrir el total (precio + cargo fijo). `totalCrc` y
  // `group.totalCrc` ya lo incluyen; el cargo se muestra aparte en el resumen.
  const platformFeeCrc = group?.platformFeeCrc ?? reservation.platformFeeCrc;
  const expectedAmount = payment?.amountCrc ?? group?.totalCrc ?? reservation.totalCrc;
  const subtotalCrc = Math.max(0, expectedAmount - platformFeeCrc);
  const sessionCount = group?.sessionCount ?? 1;
  const expiresAt = payment?.expiresAt ?? reservation.expiresAt;
  const submitted = !!reservation.confirmationNumber;
  // Segundos reales restantes (el banner los pinta como mm:ss).
  const secondsLeft = Math.max(0, Math.ceil((new Date(expiresAt).getTime() - now) / 1000));

  const onFormSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const result = await submit();
    if (result.ok) onSubmitted();
  };

  // El botón "Confirmar y Pagar" del resumen dispara el form del método de pago
  const confirmClick = () => {
    const form = document.getElementById("checkout-form") as HTMLFormElement | null;
    form?.requestSubmit();
  };

  const submitLabel = submitted
    ? "Comprobante enviado · en revisión"
    : submitState.status === "loading"
      ? "Enviando…"
      : `Confirmar y Pagar ${formatCrc(expectedAmount)}`;

  return (
    <>
      <SiteHeader />
      <main className="min-h-screen flex-1 bg-background">
        <div className="mx-auto w-full max-w-7xl px-6 py-6 lg:px-12">
          <CheckoutStepper />

          <div className="mt-4">
            <TimerBanner secondsLeft={secondsLeft} />
          </div>

          <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-12">
            {/* Columna izquierda: clase + método de pago */}
            <div className="space-y-6 lg:col-span-7 xl:col-span-8">
              <BookingDetails
                tutorName={reservation.tutorName}
                subject={reservation.subject ?? tutor?.subjects[0] ?? "Tutoría 1-a-1"}
                startAt={group?.startAt ?? reservation.startAt}
                endAt={group?.endAt ?? reservation.endAt}
                group={group}
                topics={topics}
                onTopicsChange={setTopics}
                timeZoneLabel={timeZoneLabelOf(tutor?.timeZoneId)}
              />

              <form id="checkout-form" onSubmit={onFormSubmit}>
                <PaymentMethodCard
                  receptorPhone={receptorPhone}
                  receptorName={receptorName}
                  paymentReason={paymentReason}
                  amountCrc={expectedAmount}
                  confirmationNumber={confirmationNumber}
                  setConfirmationNumber={setConfirmationNumber}
                  phone={phone}
                  setPhone={setPhone}
                  submitted={submitted}
                  proof={proof}
                  setProof={setProof}
                  uploading={uploading}
                />
                <button type="submit" className="sr-only" tabIndex={-1}>
                  Enviar comprobante
                </button>
                {submitState.status === "error" && (
                  <p className="mt-2 text-label-md text-error">{submitState.error}</p>
                )}
                {submitState.status === "success" && (
                  <p className="mt-2 text-label-md text-primary">
                    Comprobante recibido. Estamos revisándolo.
                  </p>
                )}
              </form>
            </div>

            {/* Columna derecha (sticky): tutor + resumen + confirmación */}
            <aside className="lg:col-span-5 xl:col-span-4">
              <OrderSummary
                tutorName={reservation.tutorName}
                tutorCredentials={tutor ? `${tutor.credentials} · ${tutor.institution}` : "Tutor verificado"}
                tutorPhotoUrl={tutor?.photoUrl ? tutorPhotoUrl(tutor.id) : null}
                tutorRating={tutor?.rating ?? 0}
                tutorReviews={tutor?.reviews ?? 0}
                priceCrc={subtotalCrc}
                sessionCount={sessionCount}
                platformFeeCrc={platformFeeCrc}
                secondsLeft={secondsLeft}
                submitState={submitState}
                submitLabel={submitLabel}
                onSubmit={confirmClick}
              />
            </aside>
          </div>

          <Link href="/tutores" className="mt-6 inline-flex items-center gap-2 text-label-md text-on-surface-variant hover:text-primary">
            <MaterialIcon name="arrow_back" />
            Volver al directorio
          </Link>
        </div>
      </main>
    </>
  );
}
