import type { ReactNode } from "react";
import { SiteHeader } from "@/components/landing/site-header";
import { AdminSubnav } from "@/components/admin/admin-subnav";

/**
 * Layout del panel de administración (/admin/*): header público + subnav con
 * las seis secciones del panel. Cada página aporta solo su contenido, sin
 * repetir `<SiteHeader />`.
 */
export default function AdminLayout({ children }: { children: ReactNode }) {
  return (
    <>
      <SiteHeader />
      <AdminSubnav />
      {children}
    </>
  );
}
