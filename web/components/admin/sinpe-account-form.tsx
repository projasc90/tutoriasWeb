"use client";

/**
 * Formulario de la cuenta SINPE de la plataforma (solo Admin): número receptor,
 * nombre del titular y motivo que el estudiante debe escribir en el pase.
 *
 * Los tres valores se publican en el checkout, así que la validación replica los
 * rangos de `UpdateSinpeAccountValidator` (backend) para no enviar un 422.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { Field, inputClass } from "@/components/onboarding/shared";
import type { SinpeAccount, SinpeAccountInput } from "@/lib/api";

const MAX_NAME = 120;
const MAX_REASON = 40;

export function SinpeAccountForm(props: {
  initial: SinpeAccount;
  saving: boolean;
  saved: boolean;
  error: string | null;
  onSave: (account: SinpeAccountInput) => void;
}) {
  const [form, setForm] = useState<SinpeAccountInput>({
    receptorPhone: props.initial.receptorPhone,
    receptorName: props.initial.receptorName,
    paymentReason: props.initial.paymentReason,
  });
  const [localError, setLocalError] = useState<string | null>(null);

  // Tras guardar, el servidor devuelve el estado canónico y el hook recarga:
  // re-sincroniza el formulario. Patrón «adjust state during render» (React
  // docs) en lugar de un effect, que dispararía renders en cascada.
  const [lastInitial, setLastInitial] = useState(props.initial);
  if (lastInitial !== props.initial) {
    setLastInitial(props.initial);
    setForm({
      receptorPhone: props.initial.receptorPhone,
      receptorName: props.initial.receptorName,
      paymentReason: props.initial.paymentReason,
    });
  }

  const validate = (): string | null => {
    if (!/^\d{8}$/.test(form.receptorPhone)) {
      return "El número receptor debe tener exactamente 8 dígitos.";
    }
    if (form.receptorName.trim().length < 3) {
      return "El nombre del titular debe tener al menos 3 caracteres.";
    }
    if (form.paymentReason.trim().length < 3) {
      return "El motivo debe tener al menos 3 caracteres.";
    }
    return null;
  };

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    const err = validate();
    if (err) {
      setLocalError(err);
      return;
    }
    setLocalError(null);
    props.onSave({
      receptorPhone: form.receptorPhone,
      receptorName: form.receptorName.trim(),
      paymentReason: form.paymentReason.trim(),
    });
  };

  const message = localError ?? props.error;

  return (
    <form onSubmit={submit} className="flex flex-col gap-5 rounded-xl bg-surface-container-lowest p-6 shadow-sm">
      <header>
        <h2 className="flex items-center gap-2 text-headline-sm font-bold text-on-surface">
          <MaterialIcon name="smartphone" className="text-[22px] text-primary" />
          Cuenta SINPE Móvil
        </h2>
        <p className="mt-1 text-body-md text-on-surface-variant">
          Estos datos los ve el estudiante en el checkout para hacer el pase. El
          número sigue validándose al arrancar la API como red de seguridad.
        </p>
      </header>

      <Field
        label="Número receptor"
        htmlFor="sinpe-receptor-phone"
        hint="8 dígitos, sin espacios ni guiones. Ej. 60123456."
      >
        <input
          id="sinpe-receptor-phone"
          type="tel"
          inputMode="numeric"
          maxLength={8}
          placeholder="60123456"
          value={form.receptorPhone}
          onChange={(e) =>
            setForm((f) => ({ ...f, receptorPhone: e.target.value.replace(/\D/g, "").slice(0, 8) }))
          }
          className={`${inputClass} font-numeric`}
        />
      </Field>

      <Field
        label="Nombre del titular"
        htmlFor="sinpe-receptor-name"
        hint={`Tal como aparece en la app del banco (máx. ${MAX_NAME}).`}
      >
        <input
          id="sinpe-receptor-name"
          type="text"
          maxLength={MAX_NAME}
          placeholder="TutHoras Centroamérica S.A."
          value={form.receptorName}
          onChange={(e) => setForm((f) => ({ ...f, receptorName: e.target.value }))}
          className={inputClass}
        />
      </Field>

      <Field
        label="Motivo del SINPE"
        htmlFor="sinpe-payment-reason"
        hint={`Texto que el estudiante debe escribir en el pase (máx. ${MAX_REASON}).`}
      >
        <input
          id="sinpe-payment-reason"
          type="text"
          maxLength={MAX_REASON}
          placeholder="AURALEARN-TUTORIA"
          value={form.paymentReason}
          onChange={(e) => setForm((f) => ({ ...f, paymentReason: e.target.value }))}
          className={`${inputClass} font-mono uppercase`}
        />
      </Field>

      {message && (
        <p role="alert" className="rounded-lg bg-error-container/30 px-4 py-3 text-label-md text-error">
          {message}
        </p>
      )}

      <div className="flex items-center gap-3">
        <button
          type="submit"
          disabled={props.saving}
          className="rounded-lg bg-primary px-5 py-3 text-label-md font-bold text-on-primary transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
        >
          {props.saving ? "Guardando…" : "Guardar cuenta SINPE"}
        </button>
        {props.saved && !message && (
          <span className="flex items-center gap-1 text-label-md font-semibold text-success">
            <MaterialIcon name="check_circle" className="text-[18px]" />
            Guardado
          </span>
        )}
      </div>
    </form>
  );
}
