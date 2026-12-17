"use client";

/**
 * Menú de la cuenta en el header: avatar + nombre del usuario autenticado.
 *
 * Sustituye al antiguo botón «Mi Panel» + «Cerrar sesión» sueltos. Al abrirse
 * muestra quién está logueado y, por rol, las mismas rutas del portal; «Cerrar
 * sesión» queda al final como última acción.
 *
 * Accesibilidad: `aria-expanded`/`aria-haspopup`, cierre con Escape, clic fuera
 * y cambio de ruta (si no, al navegar el menú quedaría abierto encima).
 */

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef, useState } from "react";

import { MaterialIcon } from "@/components/material-icon";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { useAuth } from "@/hooks/use-auth";
import { useHasTutorProfile } from "@/hooks/use-has-tutor-profile";
import { useUserAvatar } from "@/hooks/use-user-avatar";

type PanelItem = { label: string; href: string; icon: string };
type PanelGroup = { title?: string; items: PanelItem[] };

/** Rutas del panel de administración (orden = orden del subnav). */
const ADMIN_ITEMS: PanelItem[] = [
  { label: "Cola de pagos", href: "/admin/pagos", icon: "payments" },
  { label: "Aprobación de tutores", href: "/admin/tutores", icon: "verified" },
  { label: "Usuarios", href: "/admin/usuarios", icon: "groups" },
  { label: "Liquidaciones", href: "/admin/liquidaciones", icon: "account_balance_wallet" },
  { label: "Contenido de inicio", href: "/admin/landing", icon: "web" },
  { label: "Reglas de reserva", href: "/admin/configuracion", icon: "tune" },
  { label: "Cuenta SINPE", href: "/admin/sinpe", icon: "smartphone" },
];

/** Rutas del panel de tutor (las mismas que ve un Tutor, reutilizadas por el Admin). */
const TUTOR_ITEMS: PanelItem[] = [
  { label: "Mi perfil de tutor", href: "/tutor/perfil", icon: "badge" },
  { label: "Mis sesiones", href: "/tutor/sesiones", icon: "school" },
  { label: "Mi monedero", href: "/tutor/monedero", icon: "account_balance_wallet" },
  { label: "Gestor de disponibilidad", href: "/tutor/disponibilidad", icon: "edit_calendar" },
  { label: "Mis documentos", href: "/tutor/documentos", icon: "folder_open" },
];

const STUDENT_ITEMS: PanelItem[] = [
  { label: "Mis reservas", href: "/estudiante/reservas", icon: "event_available" },
  { label: "Mi monedero", href: "/estudiante/monedero", icon: "account_balance_wallet" },
  { label: "Mi perfil", href: "/estudiante/perfil", icon: "person" },
];

/**
 * Grupos del menú según el rol del JWT.
 *
 * El Admin ve **dos** grupos: su panel de administración y —si además tiene
 * perfil de tutor— el panel de tutor completo (el backend acepta `Admin` donde
 * exige `Tutor`, ADR-020). Si no tiene perfil de tutor, el grupo no aparece para
 * no ofrecer rutas que responderían 403.
 */
function panelGroupsFor(role: string, hasTutorProfile: boolean): PanelGroup[] {
  if (role === "Admin") {
    const groups: PanelGroup[] = [{ title: "Administración", items: ADMIN_ITEMS }];
    if (hasTutorProfile) groups.push({ title: "Mi panel de tutor", items: TUTOR_ITEMS });
    return groups;
  }
  if (role === "Tutor") return [{ items: TUTOR_ITEMS }];
  return [{ items: STUDENT_ITEMS }];
}

const ROLE_LABEL: Record<string, string> = {
  Admin: "Administrador",
  Tutor: "Tutor",
  Estudiante: "Estudiante",
};

/** Iniciales del nombre (máx. 2 palabras), como fallback del avatar. */
function initialsOf(fullName: string): string {
  return fullName
    .replace(/^(Dr\.|Dra\.|Ing\.|Prof\.|M\.Sc\.)\s+/, "")
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => word[0]?.toUpperCase() ?? "")
    .join("");
}

export function UserMenu({
  panelLabel,
  logoutLabel,
}: {
  /** Etiqueta accesible del menú («Mi Panel»), configurable desde /admin/landing. */
  panelLabel: string;
  logoutLabel: string;
}) {
  const { state, logout } = useAuth();
  const pathname = usePathname();

  // El menú se modela como "abierto en esta ruta": al navegar, el estado se
  // vuelve falso solo (sin efecto ni setState durante el render).
  const [openOn, setOpenOn] = useState<string | null>(null);
  const open = openOn === pathname;
  const setOpen = (next: boolean) => setOpenOn(next ? pathname : null);
  const containerRef = useRef<HTMLDivElement>(null);

  const session = state.status === "authenticated" ? state.session : null;
  const { photoUrl } = useUserAvatar(session);

  // Un Admin solo ve el grupo «Mi panel de tutor» si tiene perfil de tutor: la
  // sonda es la misma que usa el portal del tutor (404 = sin perfil).
  const hasTutorProfile = useHasTutorProfile(session?.token ?? null);

  // Cierre por clic fuera y por Escape (igual que cualquier menú nativo).
  useEffect(() => {
    if (!open) return;

    const onPointerDown = (event: PointerEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) setOpenOn(null);
    };
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") setOpenOn(null);
    };

    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
    };
  }, [open]);

  if (!session) return null;

  const groups = panelGroupsFor(session.role, hasTutorProfile);

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        onClick={() => setOpen(!open)}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-label={`${panelLabel}: ${session.fullName}`}
        className="flex items-center gap-2 rounded-full bg-surface-container-low py-1 pl-1 pr-1 text-on-surface transition-colors hover:bg-surface-container-high focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 sm:pr-3"
      >
        <Avatar size="default">
          {photoUrl && <AvatarImage src={photoUrl} alt="" aria-hidden />}
          <AvatarFallback className="bg-primary-container text-on-primary-container text-label-md font-bold">
            {initialsOf(session.fullName)}
          </AvatarFallback>
        </Avatar>
        <span className="hidden max-w-[10rem] truncate text-sm font-semibold sm:inline">
          {session.fullName}
        </span>
        <MaterialIcon
          name={open ? "arrow_drop_up" : "arrow_drop_down"}
          className="hidden text-[18px] sm:inline"
        />
      </button>

      {open && (
        <div
          role="menu"
          className="absolute right-0 top-full z-50 mt-2 w-72 overflow-hidden rounded-xl bg-surface-container-lowest shadow-xl ring-1 ring-outline-variant"
        >
          <div className="flex items-center gap-3 border-b border-outline-variant/60 px-4 py-3">
            <Avatar size="lg">
              {photoUrl && <AvatarImage src={photoUrl} alt="" aria-hidden />}
              <AvatarFallback className="bg-primary-container text-on-primary-container font-bold">
                {initialsOf(session.fullName)}
              </AvatarFallback>
            </Avatar>
            <div className="min-w-0">
              <p className="truncate text-title-md font-bold text-on-surface">{session.fullName}</p>
              <p className="truncate text-label-md text-on-surface-variant">{session.email}</p>
              <p className="mt-0.5 text-label-sm font-semibold text-primary">
                {ROLE_LABEL[session.role] ?? session.role}
              </p>
            </div>
          </div>

          <div className="p-1.5">
            {groups.map((group, index) => (
              <div key={group.title ?? `grupo-${index}`}>
                {group.title && (
                  <p className="px-3 pb-1 pt-2 text-label-sm font-bold uppercase tracking-wide text-on-surface-variant/70">
                    {group.title}
                  </p>
                )}
                {group.items.map((item) => (
                  <Link
                    key={item.href}
                    role="menuitem"
                    href={item.href}
                    className="flex items-center gap-2.5 rounded-lg px-3 py-2.5 text-sm font-semibold text-on-surface transition-colors hover:bg-surface-container-low"
                  >
                    <MaterialIcon name={item.icon} className="text-[20px] text-primary" />
                    {item.label}
                  </Link>
                ))}

                {index < groups.length - 1 && (
                  <div className="my-1 border-t border-outline-variant/60" />
                )}
              </div>
            ))}

            <div className="my-1 border-t border-outline-variant/60" />

            <button
              type="button"
              role="menuitem"
              onClick={logout}
              className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2.5 text-left text-sm font-semibold text-on-surface-variant transition-colors hover:bg-surface-container-low hover:text-on-surface"
            >
              <MaterialIcon name="logout" className="text-[20px]" />
              {logoutLabel}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
