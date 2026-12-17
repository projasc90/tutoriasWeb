"use client";

/**
 * Formulario del perfil del estudiante: nombre visible editable y teléfono de
 * contacto opcional. El correo es solo lectura (es la llave con la cuenta de
 * Google). Validación espejo de `UpdateMyProfileValidator` (backend).
 */

import { useMemo, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { Field, inputClass } from "@/components/onboarding/shared";
import type { MyProfile, UpdateMyProfilePayload } from "@/lib/types/user-profile";

const MIN_NAME = 3;
const MAX_NAME = 200;

type FormState = {
  fullName: string;
  /** Teléfono tal como lo escribe el usuario (se envía crudo: el API normaliza). */
  phone: string;
};

const toForm = (profile: MyProfile): FormState => ({
  fullName: profile.fullName,
  phone: profile.phone ?? "",
});

/** 8 dígitos nacionales; acepta guiones, espacios y prefijo +506. */
function isPhoneValid(raw: string): boolean {
  const digits = raw.replace(/[^0-9]/g, "");
  const national = digits.length === 11 && digits.startsWith("506") ? digits.slice(3) : digits;
  return national.length === 8;
}

export function StudentProfileForm({
  profile,
  saving,
  saved,
  saveError,
  onSave,
}: {
  profile: MyProfile;
  saving: boolean;
  saved: boolean;
  saveError: string | null;
  onSave: (payload: UpdateMyProfilePayload) => void;
}) {
  const [form, setForm] = useState<FormState>(() => toForm(profile));
  const [errors, setErrors] = useState<Partial<Record<keyof FormState, string>>>({});

  // Tras guardar el perfil canónico cambia → re-sincroniza el baseline.
  // Patrón "adjust state during render" (mismo criterio que ProfileForm).
  const [lastProfile, setLastProfile] = useState(profile);
  if (lastProfile !== profile) {
    setLastProfile(profile);
    setForm(toForm(profile));
  }

  const dirty = useMemo(
    () => JSON.stringify(form) !== JSON.stringify(toForm(profile)),
    [form, profile],
  );

  const validate = (): boolean => {
    const next: Partial<Record<keyof FormState, string>> = {};
    const name = form.fullName.trim();
    if (name.length < MIN_NAME) next.fullName = `Escribe tu nombre (mínimo ${MIN_NAME} caracteres).`;
    if (name.length > MAX_NAME) next.fullName = `Máximo ${MAX_NAME} caracteres.`;
    if (form.phone.trim() && !isPhoneValid(form.phone)) {
      next.phone = "Escribe un teléfono de 8 dígitos (por ejemplo 8888-1234).";
    }
    setErrors(next);
    return Object.keys(next).length === 0;
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!validate()) return;

    // Cadena vacía = borrar el teléfono (semántica PATCH del backend).
    onSave({ fullName: form.fullName.trim(), phone: form.phone.trim() });
  };

  return (
    <form className="flex flex-col gap-5" onSubmit={handleSubmit} noValidate>
      <header>
        <h2 className="text-headline-sm font-bold text-on-surface">Datos personales</h2>
        <p className="mt-1 text-body-md text-on-surface-variant">
          Tu nombre se muestra en el menú y en tus reservas. El teléfono es opcional.
        </p>
      </header>

      <Field
        label="Nombre completo"
        htmlFor="student-profile-name"
        error={errors.fullName}
        hint={`${form.fullName.trim().length}/${MAX_NAME} caracteres.`}
      >
        <div className="flex items-center gap-2">
          <MaterialIcon name="person" className="text-[20px] text-on-surface-variant" />
          <input
            id="student-profile-name"
            type="text"
            autoComplete="name"
            maxLength={MAX_NAME}
            value={form.fullName}
            onChange={(e) => setForm((f) => ({ ...f, fullName: e.target.value }))}
            aria-invalid={!!errors.fullName}
            className={inputClass}
          />
        </div>
      </Field>

      <Field
        label="Correo electrónico"
        htmlFor="student-profile-email"
        hint="Viene de tu cuenta de Google y no se puede cambiar aquí."
      >
        <div className="flex items-center gap-2">
          <MaterialIcon name="mail" className="text-[20px] text-on-surface-variant" />
          <input
            id="student-profile-email"
            type="email"
            value={profile.email}
            disabled
            className={`${inputClass} cursor-not-allowed opacity-70`}
          />
        </div>
      </Field>

      <Field
        label="Teléfono (opcional)"
        htmlFor="student-profile-phone"
        error={errors.phone}
        hint="8 dígitos. Solo lo usamos para contactarte sobre tus tutorías."
      >
        <div className="flex items-center gap-2">
          <MaterialIcon name="smartphone" className="text-[20px] text-on-surface-variant" />
          <input
            id="student-profile-phone"
            type="tel"
            inputMode="numeric"
            autoComplete="tel-national"
            placeholder="8888-1234"
            maxLength={20}
            value={form.phone}
            onChange={(e) => setForm((f) => ({ ...f, phone: e.target.value }))}
            aria-invalid={!!errors.phone}
            className={inputClass}
          />
        </div>
      </Field>

      {saveError ? (
        <p role="alert" className="text-label-md font-semibold text-error">{saveError}</p>
      ) : saved && !dirty ? (
        <p role="status" className="flex items-center gap-1.5 text-label-md font-semibold text-success">
          <MaterialIcon name="check_circle" className="text-[18px]" />
          Cambios guardados.
        </p>
      ) : null}

      <div className="flex flex-wrap items-center justify-end gap-3 pt-2">
        <button
          type="button"
          onClick={() => {
            setForm(toForm(profile));
            setErrors({});
          }}
          disabled={!dirty || saving}
          className="rounded-xl border border-outline-variant px-4 py-2.5 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-50"
        >
          Descartar cambios
        </button>
        <button
          type="submit"
          disabled={!dirty || saving}
          className="inline-flex items-center gap-2 rounded-xl bg-primary px-5 py-2.5 text-label-md font-bold text-on-primary shadow-sm transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
        >
          <MaterialIcon
            name={saving ? "progress_activity" : "save"}
            className={`text-[18px] ${saving ? "animate-spin" : ""}`}
          />
          {saving ? "Guardando…" : "Guardar cambios"}
        </button>
      </div>
    </form>
  );
}
