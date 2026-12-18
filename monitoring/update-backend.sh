#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

compose=(docker compose -f compose.vm.yaml -f compose.mysql-primary.yaml -f compose.monitoring.yaml)
image=$("${compose[@]}" config --format json backend |
    python3 -c 'import json, sys; print(json.load(sys.stdin)["services"]["backend"]["image"])')

# Un tag local contiene la revisión instrumentada mientras se publica una nueva
# imagen oficial. No se intenta descargar ese tag desde el registro.
if [[ $image == *:monitoring-local ]]; then
    docker image inspect "$image" >/dev/null
else
    "${compose[@]}" pull backend
fi

"${compose[@]}" up -d --no-deps --wait --wait-timeout 180 backend
curl --fail --silent --show-error --retry 10 --retry-all-errors \
    --retry-delay 2 --retry-max-time 60 --max-time 10 --output /dev/null \
    http://127.0.0.1:5033/api/productos
