"use client";

/**
 * Diálogo de registro de un giro al tutor (ADR-019).
 *
 * Carga el comprobante al storage y luego crea el lote. El monto arranca en el
 * total calculado por el servidor y el backend lo vuelve a verificar: si alguien
 * lo cambia a mano, el API responde 422 con el total esperado.
 */

import { useRef, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { createPayout, uploadPayoutComprobante } from "@/lib/api";
import { formatCrc, formatSlotEsCr } from "@/lib/time";
import type { PendingTutorPayout } from "@/lib/api";

const ALLOWED_TYPES = ["application/pdf", "image/jpeg", "image/png"];
const MAX_BYTES = 5 * 1024 * 1024;

export function PayoutDialog({
  token,
  tutorName,
  rows,
  onClose,
  onCreated,
}: {
  token: string;
  /** Nombre del tutor destino (todas las filas son del mismo tutor). */
  tutorName: string;
  rows: PendingTutorPayout[];
  onClose: () => void;
  onCreated: () => void;
}) {
  const total = rows.reduce((sum, r) => sum + r.amountCrc, 0);

  const [confirmationNumber, setConfirmationNumber] = useState("");
  const [amount, setAmount] = useState(String(total));
  // El teléfono del tutor viene del perfil: el Admin lo corrige solo si hace falta
  // (por ejemplo si el número del pase viene con otro formato).
  const [phone, setPhone] = useState(rows[0]?.tutorPhone ?? "");
  const [notes, setNotes] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const onPickFile = (picked: File | undefined) => {
    setFileError(null);
    if (!picked) return;

    if (!ALLOWED_TYPES.includes(picked.type)) {
      setFileError("Formato no permitido: usa PDF, JPG o PNG.");
      setFile(null);
      return;
    }
    if (picked.size > MAX_BYTES) {
      setFileError("El archivo supera 5 MB.");
      setFile(null);
      return;
    }
    setFile(picked);
  };

  const handleSubmit = async () => {
    setError(null);

    if (confirmationNumber.trim().length < 3) {
      setError("Escribe el número de comprobante del SINPE (mínimo 3 caracteres).");
      return;
    }
    const amountValue = Number(amount);
    if (!Number.isInteger(amountValue) || amountValue <= 0) {
      setError("El monto debe ser un entero positivo en colones.");
      return;
    }
    if (!file) {
      setError("Adjunta el comprobante del SINPE.");
      return;
    }

    setSubmitting(true);

    const uploaded = await uploadPayoutComprobante(token, file);
    if (!uploaded.ok) {
      setSubmitting(false);
      setError(uploaded.error);
      return;
    }

    const result = await createPayout(token, {
      reservationIds: rows.map((r) => r.reservationId),
      confirmationNumber: confirmationNumber.trim(),
      amountCrc: amountValue,
      phone: phone.trim() || undefined,
      comprobante: uploaded.data,
      notes: notes.trim() || undefined,
    });

    setSubmitting(false);

    if (result.ok) {
      onCreated();
    } else {
      setError(result.error);
    }
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="payout-dialog-title"
      className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto bg-black/40 p-6 backdrop-blur-xs"
    >
      <div className="my-8 w-full max-w-2xl rounded-2xl bg-surface-container-lowest p-6 shadow-lg">
        <div className="mb-5 flex items-start gap-3">
          <div className="grid h-10 w-10 shrink-0 place-items-center rounded-lg bg-primary-container text-on-primary-container">
            <MaterialIcon name="send" className="text-[22px]" />
          </div>
          <div>
            <h2 id="payout-dialog-title" className="text-title-md font-bold text-on-surface">
              Girar a {tutorName}
            </h2>
            <p className="mt-0.5 text-body-md text-on-surface-variant">
              {rows.length} sesión{rows.length === 1 ? "" : "es"} · total {formatCrc(total)}
            </p>
          </div>
        </div>

        <div className="mb-5 rounded-lg bg-surface-container-low p-3">
          <ul className="flex flex-col gap-1">
            {rows.map((row) => (
              <li key={row.reservationId} className="flex items-center justify-between gap-2 text-label-md">
                <span className="truncate text-on-surface-variant">
                  {formatSlotEsCr(row.startAt)} · {row.studentName}
                </span>
                <span className="font-semibold text-on-surface">{formatCrc(row.amountCrc)}</span>
              </li>
            ))}
          </ul>
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-1.5">
            <label htmlFor="payout-confirmation" className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
              Nº de comprobante SINPE
            </label>
            <input
              id="payout-confirmation"
              value={confirmationNumber}
              maxLength={64}
              onChange={(e) => {
                setConfirmationNumber(e.target.value);
                setError(null);
              }}
              placeholder="Ej. 2026120312345"
              className={inputClass}
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <label htmlFor="payout-amount" className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
              Monto transferido (₡)
            </label>
            <input
              id="payout-amount"
              type="number"
              min={1}
              step={1}
              value={amount}
              onChange={(e) => {
                setAmount(e.target.value);
                setError(null);
              }}
              className={inputClass}
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <label htmlFor="payout-phone" className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
              Teléfono del comprobante
            </label>
            <input
              id="payout-phone"
              value={phone}
              maxLength={20}
              onChange={(e) => setPhone(e.target.value)}
              placeholder="8888-1234"
              className={inputClass}
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <label htmlFor="payout-notes" className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
              Nota (opcional)
            </label>
            <input
              id="payout-notes"
              value={notes}
              maxLength={500}
              onChange={(e) => setNotes(e.target.value)}
              className={inputClass}
            />
          </div>

          <div className="sm:col-span-2 flex flex-col gap-1.5">
            <span className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
              Comprobante (PDF, JPG o PNG · máx. 5 MB)
            </span>
            <input
              ref={fileInputRef}
              type="file"
              accept={ALLOWED_TYPES.join(",")}
              onChange={(e) => onPickFile(e.target.files?.[0])}
              className="sr-only"
              id="payout-proof"
            />
            <div className="flex items-center gap-3">
              <button
                type="button"
                onClick={() => fileInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 rounded-lg border border-outline-variant px-3 py-2 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low"
              >
                <MaterialIcon name="upload_file" className="text-[18px]" />
                Elegir archivo
              </button>
              <span className="truncate text-label-md text-on-surface-variant">
                {file ? file.name : "Sin archivo seleccionado"}
              </span>
            </div>
            {fileError && (
              <p role="alert" className="text-label-md text-error">
                {fileError}
              </p>
            )}
          </div>
        </div>

        {error && (
          <p role="alert" className="mt-4 rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
            {error}
          </p>
        )}

        <div className="mt-6 flex justify-end gap-2">
          <button
            type="button"
            onClick={onClose}
            disabled={submitting}
            className="rounded-lg border border-outline-variant px-4 py-2 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-50"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={() => void handleSubmit()}
            disabled={submitting}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-semibold text-on-primary transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
          >
            {submitting && <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />}
            Registrar giro
          </button>
        </div>
      </div>
    </div>
  );
}

const inputClass =
  "w-full rounded-lg border border-outline-variant bg-surface-container-lowest px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30";
