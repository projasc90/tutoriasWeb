import { ImageResponse } from "next/og";

/**
 * Icono del sitio (favicon moderno de 512×512), generado en build.
 *
 * No se usa un PNG estático para no añadir binarios al repo: la marca es un
 * monograma sobre el color primario, suficiente para la pestaña y el manifest.
 */
export const size = { width: 512, height: 512 };
export const contentType = "image/png";

export default function Icon() {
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
          fontSize: 260,
          fontWeight: 800,
          letterSpacing: -8,
          borderRadius: 96,
        }}
      >
        TH
      </div>
    ),
    { ...size },
  );
}
