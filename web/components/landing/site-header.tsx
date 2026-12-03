"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";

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
 */

/**
 * Filtra el CTA de postulación para quienes ya no son audiencia del wizard:
 * tutores y admins logueados (el rol viene de la sesión, no del JWT crudo).
 */
function visibleNavItems(nav: LandingNav, role: string | null) {
  if (role === "Tutor" || role === "Admin") {
    return nav.items.filter((item) => item.href !== "/postular");
  }
  return nav.items;
}

export function SiteHeader({ chrome }: { chrome?: LandingNav }) {
  const { state, logout } = useAuth();
  const { content } = useLandingContent();
  const [panelOpen, setPanelOpen] = useState(false);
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
            <>
              <PanelMenu
                open={panelOpen}
                onToggle={() => setPanelOpen((v) => !v)}
                panelLabel={nav.panelLabel}
              />
              <button
                type="button"
                onClick={logout}
                className="hidden whitespace-nowrap sm:inline-flex items-center px-4 py-2 text-on-surface-variant hover:text-on-surface transition-colors text-sm font-semibold"
              >
                {nav.logoutLabel}
              </button>
            </>
          ) : state.status === "anonymous" ? (
            <Link
              href="/login"
              className="hidden whitespace-nowrap sm:inline-flex items-center px-4 py-2 text-on-surface-variant hover:text-on-surface transition-colors text-sm font-semibold"
            >
              {nav.loginLabel}
            </Link>
          ) : null}
          <Link
            href="/tutores"
            className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg bg-primary px-4 py-2 text-on-primary text-sm font-semibold hover:bg-on-primary-fixed-variant transition-colors shadow-sm"
          >
            {nav.ctaLabel}
          </Link>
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

/** Rutas del panel según el rol del JWT (Estudiante | Tutor | Admin). */
function PanelMenu({
  open,
  onToggle,
  panelLabel,
}: {
  open: boolean;
  onToggle: () => void;
  panelLabel: string;
}) {
  const { state } = useAuth();
  const role = state.status === "authenticated" ? state.session.role : "Estudiante";

  const items =
    role === "Admin"
      ? [
          { label: "Cola de pagos", href: "/admin/pagos", icon: "payments" },
          { label: "Aprobación de tutores", href: "/admin/tutores", icon: "verified" },
          { label: "Estudiantes", href: "/admin/estudiantes", icon: "groups" },
          { label: "Contenido de inicio", href: "/admin/landing", icon: "web" },
          { label: "Reglas de reserva", href: "/admin/configuracion", icon: "tune" },
        ]
      : role === "Tutor"
        ? [
            { label: "Mi perfil de tutor", href: "/tutor/perfil", icon: "badge" },
            { label: "Mis sesiones", href: "/tutor/sesiones", icon: "school" },
            { label: "Gestor de disponibilidad", href: "/tutor/disponibilidad", icon: "edit_calendar" },
            { label: "Mis documentos", href: "/tutor/documentos", icon: "folder_open" },
          ]
        : [
            { label: "Mis reservas", href: "/estudiante/reservas", icon: "event_available" },
            { label: "Mi monedero", href: "/estudiante/monedero", icon: "account_balance_wallet" },
          ];

  return (
    <div className="relative">
      <button
        type="button"
        onClick={onToggle}
        aria-expanded={open}
        aria-haspopup="menu"
        className="hidden sm:inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg bg-surface-container-low px-3 py-2 text-on-surface text-sm font-semibold hover:bg-surface-container-high transition-colors"
      >
        <MaterialIcon name="dashboard" className="text-[20px] text-primary" />
        {panelLabel}
        <MaterialIcon name={open ? "arrow_drop_up" : "arrow_drop_down"} className="text-[18px]" />
      </button>
      {open && (
        <div
          role="menu"
          className="absolute right-0 top-full z-50 mt-1 w-64 rounded-xl bg-surface-container-lowest p-1.5 shadow-xl ring-1 ring-outline-variant"
        >
          {items.map((item) => (
            <Link
              key={item.href}
              role="menuitem"
              href={item.href}
              onClick={onToggle}
              className="flex items-center gap-2.5 rounded-lg px-3 py-2.5 text-sm font-semibold text-on-surface hover:bg-surface-container-low transition-colors"
            >
              <MaterialIcon name={item.icon} className="text-[20px] text-primary" />
              {item.label}
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
