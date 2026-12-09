import { ImageResponse } from "next/og";
import { getSiteUrl } from "@/lib/env";
import { getLandingContent } from "@/lib/landing/server";

/**
 * Tarjeta Open Graph (1200×630) usada por WhatsApp, LinkedIn, X y Slack.
 *
 * Sin esto, las previews salían solo con texto: `openGraph.images` estaba
 * declarado en el layout pero no existía la imagen, así que la URL daba 404.
 *
 * El monograma y el nombre salen de `chrome.nav` (`landing_settings`) para que
 * la tarjeta no quede desfasada al cambiar la marca en `/admin/landing`.
 * `getLandingContent()` nunca lanza: si el API no responde usa los defaults.
 */
export const alt = "TutHoras — Tutorías 1-a-1 online para colegio y universidad";
export const size = { width: 1200, height: 630 };
export const contentType = "image/png";

export default async function OpengraphImage() {
  const { chrome } = await getLandingContent();
  const { brandLetter, brandName } = chrome.nav;
  return new ImageResponse(
    (
      <div
        style={{
          width: "100%",
          height: "100%",
          display: "flex",
          flexDirection: "column",
          justifyContent: "space-between",
          background: "linear-gradient(135deg, #14151a 0%, #2b2d36 60%, #3a3d49 100%)",
          color: "#ffffff",
          padding: 72,
          fontFamily: "sans-serif",
        }}
      >
        <div style={{ display: "flex", alignItems: "center", gap: 20 }}>
          <div
            style={{
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              width: 72,
              height: 72,
              borderRadius: 20,
              background: "#ffffff",
              color: "#14151a",
              fontSize: 34,
              fontWeight: 800,
            }}
          >
            {brandLetter}
          </div>
          <div style={{ fontSize: 38, fontWeight: 700, letterSpacing: -1 }}>{brandName}</div>
        </div>

        <div style={{ display: "flex", flexDirection: "column", gap: 24 }}>
          <div style={{ fontSize: 76, fontWeight: 800, lineHeight: 1.1, letterSpacing: -2 }}>
            Tutorías de alto rigor para colegio y universidad
          </div>
          <div style={{ fontSize: 32, color: "#c9ccd6", lineHeight: 1.3 }}>
            Docentes certificados · Pizarra digital · SINPE Móvil
          </div>
        </div>

        <div style={{ fontSize: 26, color: "#8d92a1" }}>{getSiteUrl().replace(/^https?:\/\//, "")}</div>
      </div>
    ),
    { ...size },
  );
}
