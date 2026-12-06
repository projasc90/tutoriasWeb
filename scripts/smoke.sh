#!/usr/bin/env bash
# Smoke post-deploy de TutHoras.
#
# Uso:
#   SMOKE_API_URL=https://api.example SMOKE_WEB_URL=https://sitio.example ./scripts/smoke.sh
#
# Comprueba lo mínimo que debe responder tras un despliegue real. Sale con
# código ≠ 0 ante el primer fallo para que el job de CI marque rojo.
set -euo pipefail

API="${SMOKE_API_URL:-}"
WEB="${SMOKE_WEB_URL:-}"

if [[ -z "$API" || -z "$WEB" ]]; then
  echo "::error title=Variables ausentes::Define SMOKE_API_URL y SMOKE_WEB_URL." >&2
  exit 1
fi

# Recorta slash final para no generar //api/...
API="${API%/}"
WEB="${WEB%/}"

failures=0

check() {
  local name="$1" url="$2" expect="${3:-200}"

  local status
  status=$(curl -sS -o /dev/null -w '%{http_code}' --max-time 20 "$url" || echo "000")

  if [[ "$status" == "$expect" ]]; then
    echo "✅ $name → $status  ($url)"
  else
    echo "❌ $name → $status (esperado $expect)  ($url)" >&2
    failures=$((failures + 1))
  fi
}

echo "── API ─────────────────────────────────────────────"
check "API liveness"   "$API/health/live" 200
check "API readiness"  "$API/health"      200
check "API catalogs"   "$API/api/catalogs" 200

echo "── Web ─────────────────────────────────────────────"
check "Portada"        "$WEB/"            200
check "Directorio"     "$WEB/tutores"     200
check "robots.txt"     "$WEB/robots.txt"  200
check "sitemap.xml"    "$WEB/sitemap.xml" 200
check "manifest"       "$WEB/manifest.webmanifest" 200

echo "── Cabeceras de seguridad ──────────────────────────"
headers=$(curl -sSI --max-time 20 "$WEB/" || true)
for header in "strict-transport-security" "x-content-type-options" "x-frame-options" "referrer-policy"; do
  if grep -qi "^$header:" <<<"$headers"; then
    echo "✅ $header presente"
  else
    echo "❌ $header ausente en la portada" >&2
    failures=$((failures + 1))
  fi
done

echo "────────────────────────────────────────────────────"
if (( failures > 0 )); then
  echo "Smoke falló con $failures problema(s)." >&2
  exit 1
fi

echo "Smoke OK."
