import Link from "next/link";

/**
 * Marca de TutHoras: monograma + nombre, ambos configurables desde
 * `/admin/landing` (`chrome.nav` o `chrome.footer` de `landing_settings`).
 *
 * Es presentacional a propósito (sin hooks ni `"use client"`) para poder usarse
 * tanto en componentes cliente (header, login) como en server components
 * (footer, tarjeta OG). La única diferencia entre contextos es el tamaño y si
 * el nombre va al lado o debajo.
 *
 * Antes el monograma estaba duplicado en cuatro sitios con letras literales
 * («T» en login y registro, «T» en header y footer): un cambio de marca dejaba
 * pantallas inconsistentes.
 */

export type BrandLogoSize = "sm" | "lg";

const MONOGRAM: Record<BrandLogoSize, { box: string; text: string }> = {
  /** Header y pie de página: monograma de 32 px con el nombre al lado. */
  sm: {
    box: "h-8 w-8 rounded-md text-lg",
    text: "text-headline-sm",
  },
  /** Cabecera de las pantallas de autenticación: 56 px, nombre debajo. */
  lg: {
    box: "h-14 w-14 rounded-xl text-2xl",
    text: "text-headline-md",
  },
};

export function BrandLogo({
  brandLetter,
  brandName,
  size = "sm",
  stacked = false,
  className = "",
}: {
  /** Monograma de una o dos letras. */
  brandLetter: string;
  /** Nombre visible de la marca. */
  brandName: string;
  size?: BrandLogoSize;
  /** Nombre debajo del monograma en lugar de al lado. */
  stacked?: boolean;
  className?: string;
}) {
  const scale = MONOGRAM[size];

  return (
    <Link
      href="/"
      className={`flex items-center gap-2.5 ${stacked ? "flex-col" : ""} ${className}`}
    >
      <span
        aria-hidden
        className={`grid shrink-0 place-items-center bg-gradient-to-br from-primary to-primary-container font-extrabold leading-none text-on-primary ${scale.box}`}
      >
        {brandLetter}
      </span>
      <span className={`font-bold tracking-tight text-primary ${scale.text}`}>{brandName}</span>
    </Link>
  );
}
