"use client";

/**
 * Edición del perfil profesional de un tutor desde `/admin/usuarios`.
 *
 * Carga el tutor por usuario (`GET /api/admin/tutors?query=<email>`) para
 * obtener su `tutorId` y sus datos actuales, y guarda con
 * `PUT /api/admin/tutors/{id}`. El estado de la cuenta no se toca aquí: se
 * gestiona con el botón «Desactivar» de la fila.
 */

import { useEffect, useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { fetchAdminTutors, updateAdminTutor } from "@/lib/api";
import { tutorInstitutions } from "@/lib/institutions";
import type { AdminTutor, AdminUser } from "@/lib/api";

/** Mismo tope que el API (`InstitutionList.MaxItems`). */
const MAX_INSTITUTIONS = 5;

type FormState = {
  name: string;
  credentials: string;
  specialization: string;
  /** Centros educativos separados por coma (1-5). */
  institutions: string;
  priceCrc: string;
  bio: string;
  subjects: string;
  featured: boolean;
};

export function TutorEditDialog({
  user,
  token,
  onClose,
  onSaved,
}: {
  user: AdminUser;
  token: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const [tutor, setTutor] = useState<AdminTutor | null>(null);
  const [form, setForm] = useState<FormState | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      const result = await fetchAdminTutors(token, {
        query: user.email,
        pageSize: 20,
      });
      if (cancelled) return;

      if (!result.ok) {
        setLoadError(result.error);
        return;
      }

      const found = result.data.items.find((t) => t.userId === user.id);
      if (!found) {
        setLoadError("Este usuario no tiene un perfil de tutor asociado.");
        return;
      }

      setTutor(found);
      setForm({
        name: found.name,
        credentials: found.credentials,
        specialization: found.specialization ?? "",
        institutions: tutorInstitutions(found).join(", "),
        priceCrc: String(found.priceCrc),
        bio: found.bio,
        subjects: found.subjects.join(", "),
        featured: found.featured,
      });
    })();
    return () => {
      cancelled = true;
    };
  }, [token, user.email, user.id]);

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) => {
    setForm((prev) => (prev ? { ...prev, [key]: value } : prev));
    setError(null);
  };

  const handleSave = async () => {
    if (!tutor || !form) return;

    const price = Number(form.priceCrc);
    if (!Number.isInteger(price) || price < 7000 || price > 500_000) {
      setError("El precio debe estar entre ₡7.000 y ₡500.000.");
      return;
    }

    const institutions = form.institutions
      .split(",")
      .map((i) => i.trim())
      .filter((i) => i.length > 0);

    if (institutions.length < 1 || institutions.length > MAX_INSTITUTIONS) {
      setError(`Indica entre 1 y ${MAX_INSTITUTIONS} instituciones separadas por coma.`);
      return;
    }

    const subjects = form.subjects
      .split(",")
      .map((s) => s.trim())
      .filter((s) => s.length > 0);

    if (subjects.length < 1 || subjects.length > 12) {
      setError("Indica entre 1 y 12 materias separadas por coma.");
      return;
    }

    if (form.bio.trim().length < 20) {
      setError("La biografía debe tener al menos 20 caracteres.");
      return;
    }

    setSaving(true);
    const result = await updateAdminTutor(token, tutor.id, {
      name: form.name.trim(),
      credentials: form.credentials.trim(),
      specialization: form.specialization.trim(),
      institution: institutions[0] ?? "",
      institutions,
      priceCrc: price,
      bio: form.bio.trim(),
      subjects,
      featured: form.featured,
    });
    setSaving(false);

    if (result.ok) {
      onSaved();
      onClose();
    } else {
      setError(result.error);
    }
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="tutor-edit-title"
      className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto bg-black/40 p-6 backdrop-blur-xs"
    >
      <div className="my-8 w-full max-w-2xl rounded-2xl bg-surface-container-lowest p-6 shadow-lg">
        <div className="mb-5 flex items-start gap-3">
          <div className="grid h-10 w-10 shrink-0 place-items-center rounded-lg bg-secondary-container text-on-secondary-container">
            <MaterialIcon name="badge" className="text-[22px]" />
          </div>
          <div>
            <h2 id="tutor-edit-title" className="text-title-md font-bold text-on-surface">
              Perfil de tutor
            </h2>
            <p className="mt-0.5 text-body-md text-on-surface-variant">{user.email}</p>
          </div>
        </div>

        {loadError ? (
          <p role="alert" className="rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
            {loadError}
          </p>
        ) : !form ? (
          <div className="flex items-center gap-2 py-8 text-body-md text-on-surface-variant" aria-busy="true">
            <MaterialIcon name="progress_activity" className="animate-spin text-[20px]" />
            Cargando perfil del tutor…
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Field label="Nombre" htmlFor="tutor-name">
              <input
                id="tutor-name"
                value={form.name}
                maxLength={200}
                onChange={(e) => set("name", e.target.value)}
                className={inputClass}
              />
            </Field>

            <Field label="Credenciales" htmlFor="tutor-credentials">
              <input
                id="tutor-credentials"
                value={form.credentials}
                maxLength={200}
                onChange={(e) => set("credentials", e.target.value)}
                className={inputClass}
              />
            </Field>

            <Field label="Especialización (opcional)" htmlFor="tutor-specialization">
              <input
                id="tutor-specialization"
                value={form.specialization}
                maxLength={100}
                onChange={(e) => set("specialization", e.target.value)}
                className={inputClass}
              />
            </Field>

            <Field label="Instituciones (separadas por coma)" htmlFor="tutor-institution">
              <input
                id="tutor-institution"
                value={form.institutions}
                onChange={(e) => set("institutions", e.target.value)}
                placeholder="Ej. UCR, TEC"
                className={inputClass}
              />
            </Field>

            <Field label="Precio por sesión (₡)" htmlFor="tutor-price">
              <input
                id="tutor-price"
                type="number"
                min={7000}
                max={500000}
                step={500}
                value={form.priceCrc}
                onChange={(e) => set("priceCrc", e.target.value)}
                className={inputClass}
              />
            </Field>

            <Field label="Materias (separadas por coma)" htmlFor="tutor-subjects">
              <input
                id="tutor-subjects"
                value={form.subjects}
                onChange={(e) => set("subjects", e.target.value)}
                className={inputClass}
              />
            </Field>

            <div className="sm:col-span-2">
              <Field label="Biografía" htmlFor="tutor-bio">
                <textarea
                  id="tutor-bio"
                  value={form.bio}
                  rows={4}
                  maxLength={1000}
                  onChange={(e) => set("bio", e.target.value)}
                  className={`${inputClass} resize-none`}
                />
              </Field>
            </div>

            <label className="flex items-center gap-2 sm:col-span-2">
              <input
                type="checkbox"
                checked={form.featured}
                onChange={(e) => set("featured", e.target.checked)}
                className="h-4 w-4 rounded border-outline text-primary focus:ring-primary/30"
              />
              <span className="text-body-md text-on-surface">Destacado en la landing</span>
            </label>
          </div>
        )}

        {error && (
          <p role="alert" className="mt-4 rounded-lg bg-error-container p-3 text-label-md text-on-error-container">
            {error}
          </p>
        )}

        <div className="mt-6 flex justify-end gap-2">
          <button
            type="button"
            onClick={onClose}
            disabled={saving}
            className="rounded-lg border border-outline-variant px-4 py-2 text-label-md font-semibold text-on-surface transition-colors hover:bg-surface-container-low disabled:opacity-50"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={() => void handleSave()}
            disabled={saving || !form}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-semibold text-on-primary transition-colors hover:bg-on-primary-fixed-variant disabled:opacity-50"
          >
            {saving && <MaterialIcon name="progress_activity" className="animate-spin text-[18px]" />}
            Guardar cambios
          </button>
        </div>
      </div>
    </div>
  );
}

const inputClass =
  "w-full rounded-lg border border-outline-variant bg-surface-container-lowest px-3 py-2.5 text-body-md text-on-surface focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30";

function Field({
  label,
  htmlFor,
  children,
}: {
  label: string;
  htmlFor: string;
  children: React.ReactNode;
}) {
  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={htmlFor} className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant">
        {label}
      </label>
      {children}
    </div>
  );
}
