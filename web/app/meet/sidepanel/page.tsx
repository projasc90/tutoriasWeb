import { SidePanelView } from "@/components/meet/side-panel";

/**
 * Entrada del panel lateral del add-on (`sidePanelUrl` del manifest).
 *
 * Server component a propósito: la vista vive en `components/meet/` porque
 * GOTCHA-050 — un `page.tsx` con `"use client"` no puede exportar `metadata` y
 * además impide que Next lo trate como frontera de servidor.
 */
export default function MeetSidePanelPage() {
  return <SidePanelView />;
}
