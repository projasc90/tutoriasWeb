import { ImageResponse } from "next/og";

/**
 * Icono para "Añadir a pantalla de inicio" en iOS (180×180, sin esquinas
 * redondeadas: iOS aplica su propia máscara).
 */
export const size = { width: 180, height: 180 };
export const contentType = "image/png";

export default function AppleIcon() {
  return new ImageResponse(
    (
      <div
        style={{
          width: "100%",
          height: "100%",
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          background: "linear-gradient(135deg, #1b1b1f 0%, #2f3037 100%)",
          color: "#ffffff",
          fontSize: 92,
          fontWeight: 800,
          letterSpacing: -3,
        }}
      >
        TH
      </div>
    ),
    { ...size },
  );
}
