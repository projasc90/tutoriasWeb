"use client";

/**
 * Card "Método de Pago" del checkout (Stitch 03). SINPE Móvil es el **único**
 * método habilitado (ADR-014), así que no hay selector de método: receptor,
 * monto, emisor, nº de comprobante y **carga del comprobante**.
 *
 * El archivo es **obligatorio** (ADR-014/ADR-019): el nº de referencia solo no
 * prueba el pago. El dropzone es un `<input type="file">` real con validación
 * de tipo y tamaño en el cliente (el servidor vuelve a validarlos).
 */

import { useRef, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { PAYMENT_METHOD_LABELS } from "@/lib/payments";
import { formatCrc } from "@/lib/time";

/** Tipos y tamaño admitidos (espejo de ComprobanteLimits del backend). */
const ALLOWED_TYPES = ["application/pdf", "image/jpeg", "image/png"];
const MAX_BYTES = 5 * 1024 * 1024;

export function PaymentMethodCard(props: {
  receptorPhone: string;
  /** Nombre del titular configurado por el Admin (null = sin dato aún). */
  receptorName: string;
  /** Motivo que el estudiante debe escribir (configurado por el Admin). */
  paymentReason: string;
  amountCrc: number;
  confirmationNumber: string;
  setConfirmationNumber: (v: string) => void;
  phone: string;
  setPhone: (v: string) => void;
  submitted: boolean;
  /** Archivo ya subido (referencia del storage) o null si aún no se subió. */
  proof: File | null;
  setProof: (file: File | null) => void;
  /** true mientras el archivo se sube al almacenamiento. */
  uploading: boolean;
}) {
  const [copied, setCopied] = useState(false);
  const [fileError, setFileError] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);
  const {
    receptorPhone, receptorName, paymentReason, amountCrc,
    confirmationNumber, setConfirmationNumber,
    phone, setPhone,
    submitted,
    proof, setProof,
    uploading,
  } = props;

  const copyPhone = async () => {
    try {
      await navigator.clipboard.writeText(receptorPhone);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Portapapeles no disponible (http no seguro): no es un error de usuario
    }
  };

  const onPickFile = (picked: File | undefined) => {
    setFileError(null);
    if (!picked) return;

    if (!ALLOWED_TYPES.includes(picked.type)) {
      setFileError("Formato no permitido: usa PDF, JPG o PNG.");
      setProof(null);
      return;
    }
    if (picked.size > MAX_BYTES) {
      setFileError("El archivo supera 5 MB.");
      setProof(null);
      return;
    }
    setProof(picked);
  };

  return (
    <section className="rounded-xl bg-surface-container-lowest p-6 shadow-sm">
      <div className="mb-3 flex items-center gap-2">
        <MaterialIcon name="payments" className="text-[22px] text-primary" />
        <h2 className="text-headline-sm text-on-surface">Método de Pago</h2>
      </div>

      <div className="mb-4 flex items-center gap-2 rounded-lg bg-primary px-3 py-2.5 text-label-md font-bold text-on-primary shadow-sm">
        <MaterialIcon name="smartphone" className="text-[16px]" />
        <span>{PAYMENT_METHOD_LABELS.sinpe}</span>
        <span className="ml-auto rounded bg-on-primary/15 px-2 py-0.5 text-label-sm font-semibold">
          Único método disponible
        </span>
      </div>

      <div className="space-y-4">
        <div className="flex flex-col justify-between gap-4 rounded-xl bg-surface-container-low p-4 md:flex-row md:items-center">
          <div>
            <span className="text-label-sm font-bold uppercase tracking-wider text-primary">
              Transferencia Rápida Nacional
            </span>
            <p className="mt-0.5 text-title-md text-on-surface">{receptorName}</p>
            <div className="mt-1 flex items-center gap-2 text-on-surface">
              <span className="rounded bg-surface-container-highest px-2 py-0.5 font-mono font-bold tracking-wider text-primary">
                {receptorPhone}
              </span>
              <button
                type="button"
                onClick={copyPhone}
                title="Copiar número"
                className="ml-1 text-primary hover:text-on-surface"
                aria-label="Copiar número receptor"
              >
                <MaterialIcon name={copied ? "check" : "content_copy"} className="text-[16px]" />
              </button>
            </div>
          </div>
          <div className="rounded-lg bg-surface-container-lowest p-3 text-left shadow-sm md:text-right">
            <span className="text-label-sm block text-secondary">Monto exacto a transferir:</span>
            <span className="text-headline-md font-extrabold tracking-tight text-primary">
              {formatCrc(amountCrc)}
            </span>
            <span className="block text-label-sm text-on-surface-variant">
              Motivo: &quot;{paymentReason}&quot;
            </span>
          </div>
        </div>

        <div className="grid grid-cols-1 gap-4 pt-2 md:grid-cols-2">
          <div className="space-y-1.5">
            <label htmlFor="sinpe-phone" className="text-label-md text-on-surface">
              Número de teléfono de quien envía
            </label>
            <div className="relative">
              <span className="absolute left-3 top-1/2 -translate-y-1/2 text-outline">+506</span>
              <input
                id="sinpe-phone"
                type="tel"
                inputMode="numeric"
                maxLength={8}
                placeholder="87654321"
                disabled={submitted}
                value={phone}
                // SINPE Móvil usa 8 dígitos: se descarta cualquier otro carácter en
                // lugar de guardar un número que el banco no reconoce.
                onChange={(e) => setPhone(e.target.value.replace(/\D/g, "").slice(0, 8))}
                className="font-numeric w-full rounded-lg bg-surface-container-low py-2.5 pl-12 pr-3 text-on-surface placeholder:text-outline focus:outline-none focus:ring-2 focus:ring-primary/40 disabled:opacity-60"
              />
            </div>
            <p className="text-label-sm text-outline">
              El número de 8 dígitos desde el que se envió el pase SINPE.
            </p>
          </div>
          <div className="space-y-1.5">
            <label htmlFor="sinpe-ref" className="text-label-md text-on-surface">
              Número de comprobante / referencia (opcional)
            </label>
            <input
              id="sinpe-ref"
              type="text"
              disabled={submitted}
              value={confirmationNumber}
              onChange={(e) => setConfirmationNumber(e.target.value)}
              placeholder="Ej: 20241024098234"
              className="font-numeric w-full rounded-lg bg-surface-container-low px-3 py-2.5 text-on-surface placeholder:text-outline focus:outline-none focus:ring-2 focus:ring-primary/40 disabled:opacity-60"
            />
            <p className="text-label-sm text-outline">
              Opcional. Código de 6 a 16 dígitos que tu banco te dio. Si no lo tienes a mano, puedes enviar el comprobante igual.
            </p>
          </div>
        </div>

        <div className="space-y-1.5 pt-1">
          <span className="text-label-md text-on-surface">
            Subir captura o comprobante bancario (JPG, PNG o PDF)
          </span>
          <input
            ref={inputRef}
            id="sinpe-file"
            type="file"
            accept={ALLOWED_TYPES.join(",")}
            disabled={submitted || uploading}
            onChange={(e) => onPickFile(e.target.files?.[0])}
            className="sr-only"
          />
          <div
            className={`flex flex-col items-center justify-center rounded-xl bg-surface-container-low p-6 text-center transition-colors ${
              submitted ? "opacity-50" : uploading ? "opacity-50" : "cursor-pointer hover:bg-surface-container"
            }`}
            onClick={() => {
              if (!submitted && !uploading) inputRef.current?.click();
            }}
          >
            <div className="mb-2 flex h-12 w-12 items-center justify-center rounded-full bg-surface-container-high text-primary">
              <MaterialIcon
                name={uploading ? "progress_activity" : proof ? "task_alt" : "upload_file"}
                className={`text-[26px] ${uploading ? "animate-spin" : ""}`}
              />
            </div>
            {uploading ? (
              <p className="text-title-md text-on-surface">Subiendo el comprobante…</p>
            ) : proof ? (
              <>
                <p className="text-title-md text-on-surface">{proof.name}</p>
                <p className="text-label-sm text-outline">
                  Comprobante listo.{" "}
                  <button
                    type="button"
                    onClick={(e) => {
                      e.stopPropagation();
                      setProof(null);
                    }}
                    className="text-primary underline"
                  >
                    cambiar
                  </button>
                </p>
              </>
            ) : (
              <>
                <p className="text-title-md text-on-surface">
                  Arrastra el comprobante aquí o{" "}
                  <span className="text-primary underline">haz clic para examinar</span>
                </p>
                <p className="text-label-sm text-outline">
                  PDF, JPG o PNG de hasta 5 MB. Es obligatorio para validar el pago.
                </p>
              </>
            )}
          </div>
          {fileError && (
            <p role="alert" className="text-label-md text-error">
              {fileError}
            </p>
          )}
        </div>
      </div>
    </section>
  );
}
