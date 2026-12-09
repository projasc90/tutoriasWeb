import { MainStageView } from "@/components/meet/main-stage";

/**
 * Escenario principal del add-on. Meet lo abre con la URL que envía
 * `startActivity({ mainStageUrl })` desde el panel lateral.
 *
 * Server component a propósito: la vista es cliente y vive en `components/meet/`
 * (GOTCHA-050: un `page.tsx` con `"use client"` no puede exportar `metadata`).
 */
export default function MeetMainStagePage() {
  return <MainStageView />;
}
