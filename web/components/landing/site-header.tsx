"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { UserMenu } from "@/components/auth/user-menu";
import { MaterialIcon } from "@/components/material-icon";
import { useAuth } from "@/hooks/use-auth";
import { useLandingContent } from "@/hooks/use-landing-content";
import type { LandingNav } from "@/lib/types/landing";

/**
 * Header del producto. Los textos y enlaces del menú vienen de `chrome.nav`
 * (configurables desde /admin/landing); se usa en ~16 páginas, así que cuando no
 * se pasan por prop se leen del hook con los defaults embebidos — sin spinner ni
 * layout shift.
 *
 * Los enlaces se separan por tipo: `#ancla` navega a una sección de la portada
 * (desde otra ruta vuelve a `/` con el hash) y el resto son rutas reales.
 *
 * La zona de sesión tiene dos estados: sin sesión, un botón primario «Iniciar
 * sesión»; con sesión, el menú de cuenta (avatar + nombre) que contiene las
 * rutas del portal y «Cerrar sesión». No hay CTA fija al directorio: el acceso
 * ya está en el menú («Buscar Tutores»).
 */

/**
 * Filtra el CTA de postulación para quienes ya no son audiencia del wizard:
 * tutores y admins logueados (el rol viene de la sesión, no del JWT crudo).
 * Los enlaces ocultos desde el editor se descartan siempre.
 */
function visibleNavItems(nav: LandingNav, role: string | null) {
  const visible = nav.items.filter((item) => !item.hidden);

  if (role === "Tutor" || role === "Admin") {
    return visible.filter((item) => item.href !== "/postular");
  }
  return visible;
}

export function SiteHeader({ chrome }: { chrome?: LandingNav }) {
  const { state } = useAuth();
  const { content } = useLandingContent();
  const pathname = usePathname();
  const nav = chrome ?? content.chrome.nav;
  const role = state.status === "authenticated" ? state.session.role : null;
  const navItems = visibleNavItems(nav, role);
  const onHome = pathname === "/";

  /** Ancla en la portada; desde otra ruta vuelve a la landing con el hash. */
  const resolveHref = (href: string) =>
    href.startsWith("#") ? (onHome ? href : `/${href}`) : href;

  return (
    <header className="sticky top-0 z-50 w-full border-b border-outline-variant/60 bg-background/80 backdrop-blur-md">
      <div className="mx-auto flex max-w-[1400px] items-center justify-between gap-6 px-6 py-4 lg:px-12">
        <Logo brandLetter={nav.brandLetter} brandName={nav.brandName} />
        <nav
          aria-label="Navegación principal"
          className="hidden items-center gap-6 xl:flex"
        >
          {navItems.map((item, index) => (
            <Link
              key={`${item.label}-${index}`}
              href={resolveHref(item.href ?? "#")}
              className="whitespace-nowrap text-on-surface-variant hover:text-on-surface transition-colors text-sm font-semibold tracking-tight"
            >
              {item.label}
            </Link>
          ))}
        </nav>
        <div className="flex items-center gap-3">
          {state.status === "authenticated" ? (
            <UserMenu panelLabel={nav.panelLabel} logoutLabel={nav.logoutLabel} />
          ) : state.status === "anonymous" ? (
            <Link
              href="/login"
              className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg bg-primary px-4 py-2 text-on-primary text-sm font-semibold shadow-sm transition-colors hover:bg-on-primary-fixed-variant"
            >
              <MaterialIcon name="login" className="text-[18px]" aria-hidden />
              {nav.loginLabel}
            </Link>
          ) : null}
        </div>
      </div>
    </header>
  );
}

function Logo({ brandLetter, brandName }: { brandLetter: string; brandName: string }) {
  return (
    <Link href="/" className="flex items-center gap-2.5">
      <span
        aria-hidden
        className="grid h-8 w-8 place-items-center rounded-md bg-gradient-to-br from-primary to-primary-container text-on-primary text-lg font-extrabold leading-none"
      >
        {brandLetter}
      </span>
      <span className="text-headline-sm font-bold tracking-tight text-primary">
        {brandName}
      </span>
    </Link>
  );
}

