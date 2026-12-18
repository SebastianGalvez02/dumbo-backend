#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
compose=(docker compose -f compose.vm.yaml -f compose.mysql-primary.yaml)

run_mysql() {
    "${compose[@]}" exec -T db sh -ec 'export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"; exec mysql --protocol=socket -u root "$@"' sh "$@"
}

require_gtid() {
    local settings tls
    settings=$(run_mysql -BN -e 'SELECT @@GLOBAL.gtid_mode, @@GLOBAL.enforce_gtid_consistency, @@GLOBAL.log_bin, @@GLOBAL.binlog_format, @@GLOBAL.server_id')
    if [[ $settings != $'ON\tON\t1\tROW\t1' ]]; then
        echo 'El principal debe estar en GTID ON, binlog ROW y server-id 1. Revisa compose.mysql-primary.yaml.' >&2
        exit 1
    fi
    tls=$(run_mysql -BN -e "SELECT VALUE FROM performance_schema.tls_channel_status WHERE CHANNEL='mysql_main' AND PROPERTY='Enabled'")
    if [[ $tls != Yes ]]; then
        echo 'TLS del principal no está activo. Revisa el certificado y los permisos de su clave privada.' >&2
        exit 1
    fi
}

case "${1:-}" in
    prepare)
        # MySQL ve la IP de salida privada de la VM réplica, no la IP del contenedor.
        replica_ip=${2:-}
        if [[ ! $replica_ip =~ ^([0-9]{1,3}\.){3}[0-9]{1,3}$ ]]; then
            echo 'Uso: primary.sh prepare IP_PRIVADA_REPLICA' >&2
            exit 1
        fi
        password=${MYSQL_REPLICATION_PASSWORD:-}
        if [[ -z $password ]]; then
            read -rsp 'Contraseña de replicación (hexadecimal): ' password
            echo >&2
        fi
        if [[ ! $password =~ ^[A-Fa-f0-9]{32}$ ]]; then
            echo 'Genera una contraseña de 32 caracteres con openssl rand -hex 16.' >&2
            exit 1
        fi
        require_gtid
        run_mysql <<SQL
SET SESSION sql_log_bin = 0;
CREATE USER IF NOT EXISTS 'dumbo_replica'@'$replica_ip' IDENTIFIED BY '$password' REQUIRE SSL;
ALTER USER 'dumbo_replica'@'$replica_ip' IDENTIFIED BY '$password' REQUIRE SSL;
GRANT REPLICATION SLAVE ON *.* TO 'dumbo_replica'@'$replica_ip';
SQL
        echo 'Cuenta de replicación configurada con TLS obligatorio.'
        ;;
    snapshot)
        output=${2:-}
        if [[ -z $output || -e $output ]]; then
            echo 'Uso: primary.sh snapshot RUTA_SQL_NUEVA' >&2
            exit 1
        fi
        require_gtid
        umask 077
        temporary=$(mktemp "${output}.tmp.XXXXXX")
        trap 'rm -f -- "$temporary"' EXIT
        "${compose[@]}" exec -T db sh -ec '
            export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"
            exec mysqldump --protocol=socket -u root --single-transaction --source-data=2 \
                --set-gtid-purged=ON --routines --triggers --events --no-tablespaces \
                --hex-blob --databases dumbo
        ' > "$temporary"
        # Fallar si otro proceso creó el destino mientras se generaba el respaldo.
        ln "$temporary" "$output"
        echo "Snapshot consistente creado: $output"
        ;;
    status)
        run_mysql -e "SELECT @@hostname AS host, @@server_id AS server_id, @@server_uuid AS server_uuid, @@gtid_mode AS gtid_mode, @@read_only AS read_only; SELECT CHANNEL, VALUE AS tls_enabled FROM performance_schema.tls_channel_status WHERE CHANNEL='mysql_main' AND PROPERTY='Enabled'; SHOW REPLICAS;"
        ;;
    probe)
        operation=${2:-}
        token=${3:-}
        if [[ ! $token =~ ^[[:xdigit:]]{32}$ ]]; then
            echo 'Uso: primary.sh probe insert|update|delete TOKEN_HEXADECIMAL_32' >&2
            exit 1
        fi
        case "$operation" in
            insert)
                statement="CREATE TABLE IF NOT EXISTS prueba_replicacion (token CHAR(32) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY, estado VARCHAR(16) NOT NULL, creado_en TIMESTAMP DEFAULT CURRENT_TIMESTAMP) ENGINE=InnoDB;
INSERT INTO prueba_replicacion (token, estado) VALUES ('$token', 'insertado');"
                ;;
            update)
                statement="UPDATE prueba_replicacion SET estado='actualizado' WHERE token='$token' AND estado='insertado';"
                ;;
            delete)
                statement="DELETE FROM prueba_replicacion WHERE token='$token';"
                ;;
            *) echo 'Operación desconocida.' >&2; exit 1 ;;
        esac
        require_gtid
        result=$(run_mysql -BN --database=dumbo <<SQL
$statement
SELECT ROW_COUNT();
SELECT REPLACE(REPLACE(@@GLOBAL.gtid_executed, CHAR(10), ''), CHAR(13), '');
SQL
        )
        if [[ ${result%%$'\n'*} != 1 ]]; then
            echo 'La operación no afectó exactamente una fila.' >&2
            exit 1
        fi
        # Solo el conjunto GTID se escribe en stdout para poder copiarlo a la réplica.
        printf '%s\n' "${result#*$'\n'}"
        ;;
    *)
        echo 'Uso: primary.sh prepare IP_REPLICA | snapshot RUTA_SQL | status | probe insert|update|delete TOKEN' >&2
        exit 1
        ;;
esac
