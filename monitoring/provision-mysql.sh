#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

case "${1:-}" in
  primary) service=db; compose=(docker compose -f compose.vm.yaml -f compose.monitoring.yaml) ;;
  replica) service=replica; compose=(docker compose -f compose.mysql-replica.yaml -f compose.monitoring-replica.yaml) ;;
  *) echo "Uso: $0 primary|replica" >&2; exit 1 ;;
esac

# Ejecutar por socket local con root. El usuario de observación solo vive en este nodo.
"${compose[@]}" exec -T "$service" sh -eu <<'SH'
case "$MYSQL_EXPORTER_PASSWORD" in
  ''|*[!0-9a-fA-F]*) echo 'Genera MYSQL_EXPORTER_PASSWORD con openssl rand -hex 32' >&2; exit 1 ;;
esac
if [ "${#MYSQL_EXPORTER_PASSWORD}" -lt 32 ]; then
    echo 'MYSQL_EXPORTER_PASSWORD debe contener al menos 32 caracteres hexadecimales' >&2
    exit 1
fi
MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql --protocol=socket -uroot <<SQL
SET SESSION sql_log_bin = 0;
CREATE USER IF NOT EXISTS 'dumbo_metrics'@'%' IDENTIFIED BY '$MYSQL_EXPORTER_PASSWORD' WITH MAX_USER_CONNECTIONS 3;
ALTER USER 'dumbo_metrics'@'%' IDENTIFIED BY '$MYSQL_EXPORTER_PASSWORD' WITH MAX_USER_CONNECTIONS 3;
GRANT PROCESS, REPLICATION CLIENT, SELECT ON *.* TO 'dumbo_metrics'@'%';
SQL
SH
echo "Usuario de monitoreo configurado para $service."
