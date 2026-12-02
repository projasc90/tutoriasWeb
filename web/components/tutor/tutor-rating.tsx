import { MaterialIcon } from "@/components/material-icon";

/**
 * Presentación del rating de un tutor.
 *
 * El rating se recalcula desde reseñas reales, así que un tutor sin reseñas
 * tiene 0 estrellas: en ese caso se muestra la insignia "Nuevo" en vez de
 * "0.00 / 5", que comunicaría una mala calificación.
 */
export function TutorRating({
  rating,
  reviews,
  size = "sm",
  showCount = true,
  labelClassName,
}: {
  rating: number;
  reviews: number;
  size?: "sm" | "md" | "lg";
  showCount?: boolean;
  labelClassName?: string;
}) {
  const iconSize = size === "lg" ? "text-[22px]" : size === "md" ? "text-[18px]" : "text-[14px]";
  const textSize = size === "lg" ? "text-title-md" : size === "md" ? "text-label-md" : "text-label-sm";

  if (reviews === 0) {
    return (
      <span
        className="inline-flex items-center gap-1 rounded-full bg-secondary-container px-2 py-0.5 text-label-sm font-semibold text-on-secondary-container"
        title="Este tutor aún no tiene reseñas verificadas"
      >
        <MaterialIcon name="fiber_new" className="text-[14px]" />
        Nuevo
      </span>
    );
  }

  return (
    <span className={`inline-flex items-center gap-1 ${textSize} ${labelClassName ?? ""}`}>
      <MaterialIcon name="star" filled className={`${iconSize} text-tertiary`} />
      <span className="font-bold text-on-surface">{rating.toFixed(2)}</span>
      {showCount && (
        <span className="text-on-surface-variant">
          ({reviews} {reviews === 1 ? "reseña" : "reseñas"})
        </span>
      )}
    </span>
  );
}

/**
 * Fila de 5 estrellas rellenas hasta `stars` (solo lectura, presentación).
 * Usa `aria-label` para que el lector de pantalla anuncie la calificación.
 */
export function StarRow({ stars, className }: { stars: number; className?: string }) {
  return (
    <span
      className={`inline-flex ${className ?? ""}`}
      role="img"
      aria-label={`${stars} de 5 estrellas`}
    >
      {[1, 2, 3, 4, 5].map((value) => (
        <MaterialIcon
          key={value}
          name="star"
          filled={value <= Math.round(stars)}
          className={`text-[16px] ${value <= Math.round(stars) ? "text-tertiary" : "text-outline-variant"}`}
        />
      ))}
    </span>
  );
}
