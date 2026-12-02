"use client";

/**
 * Diálogo de calificación de una sesión.
 *
 * Sigue el patrón de `components/admin/reject-dialog.tsx` (div con
 * role="dialog" + textarea nativo + validación en español). El servidor
 * revalida todo: aquí solo se evita un round-trip obvio.
 *
 * El comentario es opcional; si se escribe, exige el mínimo de 10 caracteres.
 */

import { useState } from "react";
import { MaterialIcon } from "@/components/material-icon";
import { StarRatingInput } from "@/components/reviews/star-rating-input";
import {
  REVIEW_MAX_COMMENT_LENGTH,
  REVIEW_MIN_COMMENT_LENGTH,
} from "@/lib/reviews";

export function ReviewDialog({
  tutorName,
  sessionLabel,
  initialStars = 0,
  initialComment = "",
  isEditing = false,
  submitting,
  serverError,
  onSubmit,
  onCancel,
}: {
  tutorName: string;
  sessionLabel: string;
  initialStars?: number;
  initialComment?: string;
  isEditing?: boolean;
  submitting: boolean;
  serverError: string | null;
  onSubmit: (stars: number, comment: string | null) => void;
  onCancel: () => void;
}) {
  const [stars, setStars] = useState(initialStars);
  const [comment, setComment] = useState(initialComment);
  const [error, setError] = useState<string | null>(null);

  const trimmed = comment.trim();

  const handleSubmit = () => {
    if (stars < 1) {
      setError("Selecciona de 1 a 5 estrellas.");
      return;
    }
    if (trimmed.length > 0 && trimmed.length < REVIEW_MIN_COMMENT_LENGTH) {
      setError(`El comentario debe tener al menos ${REVIEW_MIN_COMMENT_LENGTH} caracteres.`);
      return;
    }
    if (trimmed.length > REVIEW_MAX_COMMENT_LENGTH) {
      setError(`El comentario no puede superar los ${REVIEW_MAX_COMMENT_LENGTH} caracteres.`);
      return;
    }
    onSubmit(stars, trimmed.length > 0 ? trimmed : null);
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="review-dialog-title"
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-6 backdrop-blur-xs"
    >
      <div className="w-full max-w-md rounded-2xl bg-surface-container-lowest p-6 shadow-lg">
        <div className="mb-4 flex items-start gap-3">
          <div className="grid h-10 w-10 shrink-0 place-items-center rounded-lg bg-tertiary-container text-on-tertiary-container">
            <MaterialIcon name="rate_review" className="text-[22px]" />
          </div>
          <div>
            <h2 id="review-dialog-title" className="text-title-md font-bold text-on-surface">
              {isEditing ? "Editar reseña" : "Calificar sesión"}
            </h2>
            <p className="mt-0.5 text-body-md text-on-surface-variant">
              {tutorName} · {sessionLabel}
            </p>
          </div>
        </div>

        <div className="flex flex-col gap-4">
          <StarRatingInput value={stars} onChange={(v) => { setStars(v); setError(null); }} disabled={submitting} />

          <div className="flex flex-col gap-1.5">
            <label
              htmlFor="review-comment"
              className="text-label-sm font-semibold uppercase tracking-wider text-on-surface-variant"
            >
              Comentario (opcional)
            </label>
            <textarea
              id="review-comment"
              rows={4}
              maxLength={REVIEW_MAX_COMMENT_LENGTH}
              placeholder="¿Cómo fue la sesión? Menciona lo que más te ayudó…"
              value={comment}
              onChange={(e) => {
                setComment(e.target.value);
                setError(null);
              }}
              disabled={submitting}
              aria-invalid={!!error}
              aria-describedby="review-comment-help"
              className="w-full resize-none rounded-lg border border-outline-variant bg-surface-container-lowest px-3.5 py-2.5 text-sm text-on-surface placeholder:text-outline transition-colors focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 aria-invalid:border-error aria-invalid:ring-2 aria-invalid:ring-error/20"
            />
            <p id="review-comment-help" className="text-label-sm text-on-surface-variant">
              {trimmed.length}/{REVIEW_MAX_COMMENT_LENGTH} caracteres. Tu nombre aparece como
              «Nombre I.» en el perfil del tutor.
            </p>
            {error && (
              <p role="alert" className="text-label-md text-error">
                {error}
              </p>
            )}
            {!error && serverError && (
              <p role="alert" className="text-label-md text-error">
                {serverError}
              </p>
            )}
          </div>
        </div>

        <div className="mt-5 flex items-center justify-end gap-2">
          <button
            type="button"
            onClick={onCancel}
            disabled={submitting}
            className="rounded-lg border border-outline px-4 py-2 text-label-md font-semibold text-on-surface-variant transition-colors hover:border-primary hover:text-primary disabled:opacity-50"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={handleSubmit}
            disabled={submitting || stars < 1}
            className="inline-flex items-center gap-1.5 rounded-lg bg-primary px-4 py-2 text-label-md font-semibold text-on-primary shadow-sm transition-colors hover:bg-primary/90 disabled:opacity-50"
          >
            {submitting ? (
              <>
                <MaterialIcon name="progress_activity" className="animate-spin text-[16px]" />
                Publicando…
              </>
            ) : (
              <>
                <MaterialIcon name="send" className="text-[16px]" />
                {isEditing ? "Guardar cambios" : "Publicar reseña"}
              </>
            )}
          </button>
        </div>
      </div>
    </div>
  );
}
