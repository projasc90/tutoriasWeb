import { MaterialIcon } from "@/components/material-icon";
import { HeroSearchCard } from "@/components/landing/hero-search-card";
import { API_URL } from "@/lib/env";
import type { LandingHero } from "@/lib/types/landing";
import type { PlatformRatingStats } from "@/lib/types/review";

/**
 * Hero de la portada. Todo el copy (titular, buscador y tarjetas flotantes)
 * llega por props desde `landing_settings`; antes vivía en constantes de este
 * archivo. La calificación del badge es la única excepción: es un agregado real
 * de reseñas que el servidor pasa por props (`null` = API sin datos).
 */
export function Hero({
  hero,
  rating,
}: {
  hero: LandingHero;
  rating: PlatformRatingStats | null;
}) {
  const { search, showcase } = hero;

  return (
    <section className="relative w-full overflow-hidden pb-16 lg:pb-24 pt-6 lg:pt-10">
      <div
        aria-hidden
        className="pointer-events-none absolute -top-32 -left-32 h-96 w-96 rounded-full bg-primary-container/10 blur-3xl"
      />
      <div
        aria-hidden
        className="pointer-events-none absolute top-1/2 -right-40 h-[30rem] w-[30rem] rounded-full bg-secondary-container/30 blur-3xl"
      />
      <div className="relative z-10 mx-auto max-w-[1400px] px-6 lg:px-12">
        <div className="grid grid-cols-1 items-center gap-12 lg:grid-cols-12 lg:gap-8">
          <div className="lg:col-span-7 flex flex-col items-start">
            <div className="mb-6 inline-flex items-center gap-2.5 rounded-full bg-surface-container-low px-3.5 py-1.5 text-primary shadow-sm">
              <span className="h-2 w-2 rounded-full bg-primary animate-pulse" />
              <span className="text-label-md tracking-wide font-semibold">
                {hero.eyebrow}
              </span>
            </div>
            <h1 className="mb-5 max-w-2xl text-display-lg font-extrabold tracking-tight text-on-surface text-4xl sm:text-5xl lg:text-6xl">
              {hero.titleLead}{" "}
              <span className="text-primary">{hero.titleHighlight}</span>
              {hero.titleTail}
            </h1>
            <p className="mb-8 max-w-xl text-body-lg leading-relaxed text-on-surface-variant">
              {hero.subtitle}
            </p>
            <HeroSearchCard search={search} />
            <div className="flex flex-wrap items-center gap-x-6 gap-y-2 text-on-surface-variant text-sm font-semibold">
              {hero.badges.map((badge) => (
                <span key={badge.text} className="inline-flex items-center gap-1.5">
                  <MaterialIcon name={badge.icon} className="text-primary text-[18px]" />
                  {badge.text}
                </span>
              ))}
            </div>
          </div>
          <div className="lg:col-span-5 relative">
            <HeroShowcase showcase={showcase} rating={rating} />
          </div>
        </div>
      </div>
    </section>
  );
}

function HeroShowcase({
  showcase,
  rating,
}: {
  showcase: LandingHero["showcase"];
  rating: PlatformRatingStats | null;
}) {
  const showLiveLabel = showcase.showLiveLabel ?? true;
  const showSessionCard = showcase.showSessionCard ?? true;
  const showRating = showcase.showRating ?? true;
  const imagePath = showcase.imagePath ?? null;

  // Sin reseñas reales no se muestra nada: nunca una calificación inventada.
  const visibleRating = showRating && rating && rating.count > 0 ? rating : null;

  // Ruta del storage → endpoint público del API (versionado por la propia ruta
  // para que reemplazar la imagen invalide la caché); URL absoluta → tal cual.
  const imageSrc = imagePath
    ? /^https?:\/\//i.test(imagePath)
      ? imagePath
      : `${API_URL}/api/landing/hero-image?v=${encodeURIComponent(imagePath)}`
    : null;

  return (
    <div className="relative mx-auto max-w-md lg:max-w-none">
      <div className="absolute inset-0 translate-y-3 rotate-2 rounded-2xl bg-primary-container/10" />
      <div className="relative overflow-hidden rounded-2xl bg-surface-container-lowest shadow-elev-xl">
        {imageSrc ? (
          // eslint-disable-next-line @next/next/no-img-element -- el origen es dinámico (Blob o URL externa)
          <img
            src={imageSrc}
            alt={showcase.sessionTitle}
            className="h-[460px] w-full object-cover"
          />
        ) : (
          <div
            aria-hidden
            className="h-[460px] w-full bg-gradient-to-br from-primary-container/30 via-secondary-container/40 to-tertiary-fixed/40"
          />
        )}
        <div className="absolute inset-0 bg-gradient-to-t from-inverse-surface/80 via-transparent to-transparent" />
        {showSessionCard ? (
          <div className="absolute bottom-4 left-4 right-4 rounded-xl bg-surface-container-lowest/95 p-4 shadow-lg backdrop-blur-md">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-3">
                <div className="grid h-10 w-10 place-items-center rounded-full bg-primary-fixed text-primary font-bold">
                  {showcase.sessionInitials}
                </div>
                <div>
                  <span className="block text-label-sm uppercase tracking-wider text-primary font-bold">
                    {showcase.sessionEyebrow}
                  </span>
                  <p className="text-title-md font-semibold text-on-surface">
                    {showcase.sessionTitle}
                  </p>
                </div>
              </div>
              {showLiveLabel ? (
                <span className="inline-flex items-center gap-1 rounded-md bg-surface-container-low px-2.5 py-1 text-on-surface-variant text-xs font-semibold">
                  <span className="mr-1 h-2 w-2 rounded-full bg-error animate-ping" />
                  {showcase.liveLabel}
                </span>
              ) : null}
            </div>
          </div>
        ) : showLiveLabel ? (
          // Sin tarjeta de sesión la píldora flota sola en la esquina.
          <span className="absolute bottom-4 right-4 inline-flex items-center gap-1 rounded-md bg-surface-container-lowest/95 px-2.5 py-1 text-on-surface-variant text-xs font-semibold shadow-lg backdrop-blur-md">
            <span className="mr-1 h-2 w-2 rounded-full bg-error animate-ping" />
            {showcase.liveLabel}
          </span>
        ) : null}
      </div>
      {visibleRating ? (
        <div className="absolute -top-4 -right-4 sm:-right-6 flex animate-bounce items-center gap-2.5 rounded-full bg-surface-container-lowest px-4 py-2 shadow-elev-pill [animation-duration:4s]">
          <div className="grid h-7 w-7 place-items-center rounded-full bg-tertiary-fixed">
            <MaterialIcon name="star" filled className="text-tertiary text-[18px]" />
          </div>
          <div className="pr-1 leading-tight">
            <span className="block text-title-md font-bold text-on-surface">
              {visibleRating.average.toFixed(2)} / 5.0
            </span>
            <span className="block text-label-sm text-on-surface-variant">
              {visibleRating.count.toLocaleString("es-CR")}{" "}
              {visibleRating.count === 1 ? "evaluación" : "evaluaciones"}
            </span>
          </div>
        </div>
      ) : null}
      <div className="absolute top-1/3 -left-6 hidden rounded-xl bg-surface-container-lowest p-3 shadow-elev-pill sm:flex items-center gap-3">
        <div className="grid h-9 w-9 place-items-center rounded-lg bg-surface-container-low text-primary">
          <MaterialIcon name="bolt" className="text-[22px]" />
        </div>
        <div>
          <p className="text-label-md font-bold text-on-surface">{showcase.instantTitle}</p>
          <p className="text-label-sm text-on-surface-variant">{showcase.instantSubtitle}</p>
        </div>
      </div>
    </div>
  );
}
