#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
compose=(docker compose -f compose.mysql-replica.yaml)

run_mysql() {
    "${compose[@]}" exec -T replica sh -ec 'export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"; exec mysql --protocol=socket -u root "$@"' sh "$@"
}

require_replica() {
    local settings
    settings=$(run_mysql -BN -e 'SELECT @@GLOBAL.gtid_mode, @@GLOBAL.enforce_gtid_consistency, @@GLOBAL.server_id, @@GLOBAL.read_only')
    if [[ $settings != $'ON\tON\t2\t1' ]]; then
        echo 'La réplica debe estar en GTID ON, server-id 2 y read-only ON.' >&2
        exit 1
    fi
}

case "${1:-}" in
    restore)
        snapshot=${2:-}
        if [[ ! -s $snapshot ]]; then
            echo 'Uso: replica.sh restore ARCHIVO_SQL' >&2
            exit 1
        fi
        require_replica
        schemas=$(run_mysql -BN -e "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name NOT IN ('mysql','sys','performance_schema','information_schema')")
        channels=$(run_mysql -BN -e 'SELECT COUNT(*) FROM performance_schema.replication_connection_configuration')
        if [[ $schemas != 0 || $channels != 0 ]]; then
            echo 'La réplica ya contiene esquemas o canales. Usa un volumen nuevo para el bootstrap.' >&2
            exit 1
        fi

        # Los procedimientos Dumbo tienen definers del usuario de la API. La cuenta
        # local bloqueada conserva ese definer sin habilitar accesos de aplicación a la réplica.
        run_mysql <<'SQL'
SET SESSION sql_log_bin = 0;
CREATE USER IF NOT EXISTS 'dumbo'@'%' ACCOUNT LOCK;
GRANT ALL PRIVILEGES ON dumbo.* TO 'dumbo'@'%';
SQL
        # mysqldump contiene GTID_PURGED y deshabilita el binlog de la sesión de importación.
        run_mysql < "$snapshot"
        echo 'Snapshot restaurado. Configura la fuente con replica.sh connect.'
        ;;
    connect)
        host=${2:-}
        port=${3:-3306}
        if [[ ! $host =~ ^[A-Za-z0-9][A-Za-z0-9.-]*$ || ! $port =~ ^[0-9]{1,5}$ ]] || (( 10#$port < 1 || 10#$port > 65535 )); then
            echo 'Uso: replica.sh connect IP_O_DNS_PRINCIPAL [PUERTO]' >&2
            exit 1
        fi
        password=${MYSQL_REPLICATION_PASSWORD:-}
        if [[ -z $password ]]; then
            read -rsp 'Contraseña de replicación (hexadecimal): ' password
            echo >&2
        fi
        if [[ ! $password =~ ^[A-Fa-f0-9]{32}$ ]]; then
            echo 'Introduce la misma contraseña hexadecimal usada en el principal.' >&2
            exit 1
        fi
        require_replica
        schema=$(run_mysql -BN -e "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name='dumbo'")
        channels=$(run_mysql -BN -e 'SELECT COUNT(*) FROM performance_schema.replication_connection_configuration')
        if [[ $schema != 1 || $channels != 0 ]]; then
            echo 'Se requiere un snapshot restaurado y ningún canal previo. Revisa replica.sh status.' >&2
            exit 1
        fi
        run_mysql <<SQL
CHANGE REPLICATION SOURCE TO
    SOURCE_HOST='$host', SOURCE_PORT=$port,
    SOURCE_USER='dumbo_replica', SOURCE_PASSWORD='$password',
    SOURCE_AUTO_POSITION=1, SOURCE_SSL=1,
    SOURCE_SSL_CA='/etc/mysql/source-ca.pem', SOURCE_SSL_VERIFY_SERVER_CERT=1,
    SOURCE_CONNECT_RETRY=5, SOURCE_RETRY_COUNT=0;
START REPLICA;
SQL
        echo 'Canal GTID iniciado. Comprueba los hilos con replica.sh status.'
        ;;
    status)
        run_mysql -e 'SELECT @@hostname AS host, @@server_id AS server_id, @@server_uuid AS server_uuid, @@gtid_mode AS gtid_mode, @@read_only AS read_only; SHOW REPLICA STATUS\G'
        ;;
    verify)
        token=${2:-}
        expected=${3:-}
        gtid=${4:-}
        if [[ ! $token =~ ^[[:xdigit:]]{32}$ || ! $expected =~ ^(insertado|actualizado|eliminado)$ || ! $gtid =~ ^[A-Za-z0-9_:,.-]+$ ]]; then
            echo 'Uso: replica.sh verify TOKEN insertado|actualizado|eliminado CONJUNTO_GTID' >&2
            exit 1
        fi
        require_replica
        waited=$(run_mysql -BN -e "SELECT WAIT_FOR_EXECUTED_GTID_SET('$gtid', 60)")
        if [[ $waited != 0 ]]; then
            echo 'El GTID de la operación no llegó en 60 segundos. Revisa replica.sh status.' >&2
            exit 1
        fi
        result=$(run_mysql -BN --database=dumbo -e "SELECT COALESCE((SELECT estado FROM prueba_replicacion WHERE token='$token'), 'eliminado')")
        if [[ $result != "$expected" ]]; then
            echo "Se esperaba $expected y se obtuvo $result." >&2
            exit 1
        fi
        state=$(run_mysql -BN -e "SELECT CONCAT((SELECT SERVICE_STATE FROM performance_schema.replication_connection_status WHERE CHANNEL_NAME=''), '/', (SELECT SERVICE_STATE FROM performance_schema.replication_applier_status WHERE CHANNEL_NAME=''))")
        if [[ $state != 'ON/ON' ]]; then
            echo "Estado inesperado de los hilos de replicación: $state" >&2
            exit 1
        fi
        printf 'OK: %s -> %s; GTID aplicado; receptor/aplicador %s\n' "$token" "$result" "$state"
        ;;
    *)
        echo 'Uso: replica.sh restore ARCHIVO_SQL | connect HOST [PUERTO] | status | verify TOKEN ESTADO GTID' >&2
        exit 1
        ;;
esac
