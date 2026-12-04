"use client";

/**
 * Hook de avisos emergentes. Envuelve `Toast.useToastManager` para que los
 * componentes no dependan del API de Base UI:
 *
 * ```tsx
 * const toast = useToast();
 * toast.error("Elige una materia para continuar");
 * toast.success("Comprobante enviado");
 * ```
 *
 * Los toasts conviven con los mensajes inline: el inline da contexto del campo,
 * el toast asegura visibilidad aunque el campo esté fuera de pantalla.
 */

import { Toast } from "@base-ui/react/toast";
import { useMemo } from "react";
import type { ToastKind } from "@/components/ui/toast";

export type ToastApi = {
  error: (message: string, title?: string) => void;
  success: (message: string, title?: string) => void;
  info: (message: string, title?: string) => void;
};

const TIMEOUT_MS = 6000;

export function useToast(): ToastApi {
  const manager = Toast.useToastManager();

  return useMemo(() => {
    const push = (type: ToastKind, message: string, title?: string) => {
      manager.add({
        type,
        title: title ?? (type === "error" ? "No se pudo continuar" : undefined),
        description: message,
        timeout: TIMEOUT_MS,
        priority: type === "error" ? "high" : "low",
      });
    };

    return {
      error: (message, title) => push("error", message, title),
      success: (message, title) => push("success", message, title),
      info: (message, title) => push("info", message, title),
    };
  }, [manager]);
}
