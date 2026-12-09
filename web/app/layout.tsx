import type { Metadata, Viewport } from "next";
import { Plus_Jakarta_Sans, JetBrains_Mono } from "next/font/google";
import { MaterialSymbols } from "@/components/material-icon";
import { ToastProvider } from "@/components/ui/toast";
import { AuthProvider } from "@/hooks/use-auth";
import { getSiteUrl } from "@/lib/env";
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

const SITE_URL = getSiteUrl();
const SITE_NAME = "TutHoras";
const SITE_DESCRIPTION =
  "Tutorías personalizadas 1-a-1 online para estudiantes de colegio y universidad, con docentes certificados de las principales instituciones de Costa Rica. Pizarra digital, SINPE Móvil y garantía de satisfacción.";

export const metadata: Metadata = {
  metadataBase: new URL(SITE_URL),
  title: {
    default: "TutHoras — Tutorías para colegio y universidad",
    // Las páginas hijas solo declaran su título; el sufijo lo añade el template.
    template: "%s · TutHoras",
  },
  description: SITE_DESCRIPTION,
  applicationName: SITE_NAME,
  alternates: {
    canonical: "/",
  },
  openGraph: {
    type: "website",
    locale: "es_CR",
    url: SITE_URL,
    siteName: SITE_NAME,
    title: "TutHoras — Tutorías de Alto Rigor para Colegio y Universidad",
    description:
      "Domina tus materias más difíciles con profesores de élite. Reserva en menos de 2 minutos y paga en colones o dólares.",
    images: [
      {
        url: "/opengraph-image",
        width: 1200,
        height: 630,
        alt: "TutHoras — Tutorías 1-a-1 online para colegio y universidad",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "TutHoras — Tutorías de Alto Rigor para Colegio y Universidad",
    description:
      "Domina tus materias más difíciles con profesores de élite. Reserva en menos de 2 minutos.",
    images: ["/opengraph-image"],
  },
  // Los `rel="icon"` y `rel="apple-touch-icon"` los emite Next desde los
  // archivos de convención `app/favicon.ico`, `app/icon.png` y
  // `app/apple-icon.png`; declararlos aquí los duplicaría.
  robots: {
    index: true,
    follow: true,
  },
};

// En Next 16 `themeColor`/`colorScheme` viven en `viewport`, no en `metadata`.
export const viewport: Viewport = {
  width: "device-width",
  initialScale: 1,
  themeColor: [
    { media: "(prefers-color-scheme: light)", color: "#ffffff" },
    { media: "(prefers-color-scheme: dark)", color: "#111318" },
  ],
  colorScheme: "light",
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
