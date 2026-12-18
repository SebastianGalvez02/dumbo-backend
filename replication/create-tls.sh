#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 2 || ! $1 =~ ^[A-Za-z0-9][A-Za-z0-9.-]*$ ]]; then
    echo "Uso: $0 IP_O_DNS_PRINCIPAL DIRECTORIO_NUEVO" >&2
    exit 1
fi

source_host=$1
destination=$2
if [[ $source_host =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
    san="IP:$source_host"
else
    san="DNS:$source_host"
fi

# Solo se genera un juego de certificados nuevo; no se reemplazan claves existentes.
umask 077
mkdir -m 700 "$destination"
mkdir -m 755 "$destination/server"
mkdir -m 700 "$destination/ca-private"
openssl req -x509 -newkey rsa:3072 -nodes -sha256 -days 3650 \
    -subj '/CN=Dumbo MySQL Replication CA' \
    -addext 'basicConstraints=critical,CA:TRUE' \
    -addext 'keyUsage=critical,keyCertSign,cRLSign' \
    -keyout "$destination/ca-private/ca-key.pem" \
    -out "$destination/server/ca.pem"

openssl req -new -newkey rsa:3072 -nodes -sha256 \
    -subj "/CN=$source_host" \
    -keyout "$destination/server/server-key.pem" \
    -out "$destination/ca-private/server.csr"

openssl x509 -req -sha256 -days 825 \
    -in "$destination/ca-private/server.csr" \
    -CA "$destination/server/ca.pem" \
    -CAkey "$destination/ca-private/ca-key.pem" \
    -CAserial "$destination/ca-private/ca.srl" -CAcreateserial \
    -extfile <(printf 'subjectAltName=%s\nbasicConstraints=CA:FALSE\nextendedKeyUsage=serverAuth\n' "$san") \
    -out "$destination/server/server-cert.pem"

# El certificado es público; la clave del servidor solo es legible por root y mysql.
mysql_gid=${MYSQL_TLS_GID:-}
if [[ -z $mysql_gid ]]; then
    mysql_gid=$(docker run --rm --entrypoint id mysql:8.4 -g mysql)
fi
if [[ ! $mysql_gid =~ ^[0-9]+$ ]]; then
    echo 'No se pudo determinar el GID del usuario mysql.' >&2
    exit 1
fi
chgrp "$mysql_gid" "$destination/server/server-key.pem"
chmod 644 "$destination/server/ca.pem" "$destination/server/server-cert.pem"
chmod 640 "$destination/server/server-key.pem"
openssl verify -CAfile "$destination/server/ca.pem" "$destination/server/server-cert.pem"
printf 'Directorio TLS: %s/server\nCA pública para la réplica: %s/server/ca.pem\n' "$destination" "$destination"
