"use client";

/**
 * Última frontera de error: reemplaza el layout raíz cuando el propio layout
 * falla. Debe traer sus propios `<html>` y `<body>`.
 */
export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  console.error("[web] Error global:", {
    message: error.message,
    digest: error.digest,
  });

  return (
    <html lang="es">
      <body
        style={{
          margin: 0,
          minHeight: "100vh",
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          justifyContent: "center",
          gap: 16,
          padding: 24,
          textAlign: "center",
          fontFamily: "system-ui, sans-serif",
          background: "#ffffff",
          color: "#1b1b1f",
        }}
      >
        <h1 style={{ fontSize: 24, fontWeight: 700, margin: 0 }}>
          La aplicación no pudo cargar
        </h1>
        <p style={{ maxWidth: 420, margin: 0, color: "#4a4b52" }}>
          Ocurrió un error crítico. Recarga la página para continuar.
        </p>
        {error.digest ? (
          <code style={{ fontSize: 12, color: "#6b6d78" }}>
            Referencia: {error.digest}
          </code>
        ) : null}
        <button
          type="button"
          onClick={reset}
          style={{
            marginTop: 8,
            border: "none",
            borderRadius: 999,
            padding: "12px 24px",
            background: "#1b1b1f",
            color: "#ffffff",
            fontSize: 15,
            fontWeight: 600,
            cursor: "pointer",
          }}
        >
          Reintentar
        </button>
      </body>
    </html>
  );
}
