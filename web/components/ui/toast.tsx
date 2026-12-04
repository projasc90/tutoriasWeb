"use client";

/**
 * Sistema de mensajes emergentes (toasts) de TutHoras.
 *
 * Base: `@base-ui/react/toast` (ya instalado, sin dependencias nuevas). Los toasts
 * son globales: `ToastProvider` se monta una vez en el layout raíz y cualquier
 * componente llama a `useToast()` para avisar de un error de validación o de una
 * acción completada.
 *
 * Decisión de producto: el toast **no reemplaza** los mensajes inline que ya
 * existen junto a cada campo; los complementa. El inline da contexto local, el
 * toast garantiza que el usuario vea el problema aunque el campo esté fuera de
 * pantalla (por ejemplo, el motor de reserva sticky).
 */

import { Toast } from "@base-ui/react/toast";
import type { ReactNode } from "react";

/** Tipos de toast soportados (definen color e icono). */
export type ToastKind = "error" | "success" | "info";

const KIND_STYLES: Record<ToastKind, { shell: string; icon: string }> = {
  error: {
    shell: "border-error/40 bg-error-container text-on-error-container",
    icon: "error",
  },
  success: {
    shell: "border-success/40 bg-success text-on-success",
    icon: "check_circle",
  },
  info: {
    shell: "border-primary/30 bg-primary text-on-primary",
    icon: "info",
  },
};

export function ToastProvider({ children }: { children: ReactNode }) {
  return (
    <Toast.Provider>
      {children}
      <ToastViewport />
    </Toast.Provider>
  );
}

/** Contenedor de los toasts visibles (esquina inferior derecha). */
function ToastViewport() {
  const { toasts } = Toast.useToastManager();

  return (
    <Toast.Portal>
      <Toast.Viewport className="fixed bottom-4 right-4 z-[100] flex w-[min(24rem,calc(100vw-2rem))] flex-col gap-2">
        {toasts.map((toast) => {
          const kind = (toast.type as ToastKind) ?? "info";
          const style = KIND_STYLES[kind] ?? KIND_STYLES.info;

          return (
            <Toast.Root
              key={toast.id}
              toast={toast}
              className={`flex items-start gap-2.5 rounded-xl border px-4 py-3 shadow-lg ${style.shell}`}
            >
              <span
                aria-hidden
                className="material-symbols-outlined mt-0.5 shrink-0 text-[20px]"
              >
                {style.icon}
              </span>
              <div className="min-w-0 flex-1">
                {toast.title && (
                  <Toast.Title className="text-label-md font-bold">{toast.title}</Toast.Title>
                )}
                {toast.description && (
                  <Toast.Description className="text-label-md opacity-90">
                    {toast.description}
                  </Toast.Description>
                )}
              </div>
              <Toast.Close
                aria-label="Cerrar aviso"
                className="shrink-0 rounded p-0.5 opacity-70 transition-opacity hover:opacity-100"
              >
                <span aria-hidden className="material-symbols-outlined text-[18px]">
                  close
                </span>
              </Toast.Close>
            </Toast.Root>
          );
        })}
      </Toast.Viewport>
    </Toast.Portal>
  );
}
