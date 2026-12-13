"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { MaterialIcon } from "@/components/material-icon";

/**
 * Sub-navegación del panel de administración (/admin/*).
 *
 * Se monta una sola vez en `app/admin/layout.tsx`; las páginas hijas ya no
 * renderizan su propio header ni su propio subnav.
 */
const LINKS = [
  { href: "/admin/pagos", label: "Pagos", icon: "payments" },
  { href: "/admin/ingresos", label: "Ingresos", icon: "percent" },
  { href: "/admin/tutores", label: "Tutores", icon: "verified" },
  { href: "/admin/usuarios", label: "Usuarios", icon: "groups" },
  { href: "/admin/liquidaciones", label: "Liquidaciones", icon: "account_balance_wallet" },
  { href: "/admin/landing", label: "Contenido", icon: "web" },
  { href: "/admin/configuracion", label: "Reglas", icon: "tune" },
  { href: "/admin/sinpe", label: "SINPE", icon: "smartphone" },
];

export function AdminSubnav() {
  const pathname = usePathname();

  return (
    <nav
      aria-label="Panel de administración"
      className="border-b border-outline-variant/40 bg-surface-container-lowest"
    >
      <div className="mx-auto flex max-w-7xl gap-1 overflow-x-auto px-4 sm:px-6">
        {LINKS.map((link) => {
          const active = pathname === link.href || pathname.startsWith(`${link.href}/`);
          return (
            <Link
              key={link.href}
              href={link.href}
              aria-current={active ? "page" : undefined}
              className={
                active
                  ? "flex shrink-0 items-center gap-1.5 border-b-2 border-primary px-3 py-3 text-label-md font-bold text-primary"
                  : "flex shrink-0 items-center gap-1.5 border-b-2 border-transparent px-3 py-3 text-label-md font-semibold text-on-surface-variant transition-colors hover:text-on-surface"
              }
            >
              <MaterialIcon name={link.icon} className="text-[18px]" />
              {link.label}
            </Link>
          );
        })}
      </div>
    </nav>
  );
}
