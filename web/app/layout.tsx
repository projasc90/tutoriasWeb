import type { Metadata } from "next";
import { Plus_Jakarta_Sans, JetBrains_Mono } from "next/font/google";
import { MaterialSymbols } from "@/components/material-icon";
import { ToastProvider } from "@/components/ui/toast";
import { AuthProvider } from "@/hooks/use-auth";
import "./globals.css";

const plusJakartaSans = Plus_Jakarta_Sans({
  variable: "--font-plus-jakarta-sans",
  subsets: ["latin"],
  weight: ["400", "500", "600", "700", "800"],
  display: "swap",
});

// Cifras tabulares/mono para horarios, códigos y montos (₡) del spec tipográfico.
const jetbrainsMono = JetBrains_Mono({
  variable: "--font-numeric",
  subsets: ["latin"],
  weight: ["400", "700"],
  display: "swap",
});

export const metadata: Metadata = {
  title: "TutHoras — Tutorías para colegio y universidad",
  description:
    "Tutorías personalizadas 1-a-1 online para estudiantes de colegio y universidad, con docentes certificados de las principales instituciones de Costa Rica. Pizarra digital, SINPE Móvil y garantía de satisfacción.",
  metadataBase: new URL("https://auralearn.cr"),
  openGraph: {
    title: "TutHoras — Tutorías de Alto Rigor para Colegio y Universidad",
    description:
      "Domina tus materias más difíciles con profesores de élite. Reserva en menos de 2 minutos y paga en colones o dólares.",
    locale: "es_CR",
    type: "website",
  },
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html
      lang="es"
      className={`${plusJakartaSans.variable} ${jetbrainsMono.variable} h-full antialiased`}
    >
      <body className="min-h-full flex flex-col bg-background text-on-surface font-sans">
        <MaterialSymbols />
        <AuthProvider>
          {/* Toasts globales: cualquier componente puede avisar con useToast(). */}
          <ToastProvider>{children}</ToastProvider>
        </AuthProvider>
      </body>
    </html>
  );
}
