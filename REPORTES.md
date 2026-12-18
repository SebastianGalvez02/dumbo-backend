# RF-008 — Reportes de ventas e inventario

Los reportes utilizan una conexión independiente mediante `ConnectionStrings:MySqlReportes`. Las operaciones de venta, las migraciones y la validación del administrador permanecen en la base principal. Solo pueden acceder administradores habilitados que hayan completado el cambio de contraseña pendiente.

## Configuración de conexión

| Variable del .env | Uso |
| --- | --- |
| `MYSQL_REPORTES_CONNECTION_STRING` | Cadena de conexión hacia la réplica. |
| `REPORTES_USAR_BASE_PRINCIPAL` | Permite utilizar temporalmente la principal si la cadena de la réplica está vacía. |

Mientras se prepara la segunda VM, deja la cadena vacía y `REPORTES_USAR_BASE_PRINCIPAL=true`. En desarrollo también se permite esta modalidad. Una vez configurada la réplica, usa `REPORTES_USAR_BASE_PRINCIPAL=false`. Si la réplica está configurada y falla, se devuelve HTTP 503 sin trasladar las consultas a la principal. La apertura de conexión tiene un límite de 5 segundos y el grupo de conexiones de la réplica admite hasta 10 conexiones.

## Reportes disponibles

| Ruta GET | Información y ajustes |
| --- | --- |
| `/api/reportes/ventas` | Agrupa los pedidos pagados por día UTC y moneda, mostrando la cantidad de pedidos y el importe. |
| `/api/reportes/productos-mas-vendidos` | Consolida productos equivalentes para evitar duplicados y devuelve hasta 10 resultados, ordenados por unidades vendidas y agrupados por moneda. |
| `/api/reportes/inventario` | Muestra los artículos distintos y el stock disponible por categoría. La agrupación se realiza en MySQL. |

## Límites y rendimiento

- Los reportes de ventas y productos más vendidos consultan por defecto los últimos 30 días UTC.
- Se puede indicar `desde` y `hasta` con formato `yyyy-MM-dd`. El intervalo incluye ambas fechas y admite un máximo de 90 días para evitar consultas demasiado extensas.
- Un rango inválido o superior al máximo devuelve HTTP 400.
- El límite de 10 resultados se aplica en MySQL para reducir los datos devueltos. La base de datos igualmente debe procesar los registros necesarios para calcular el ranking.
- Se excluyen del ranking y del inventario los productos con nombres o categorías vacíos, incluidos aquellos formados solo por espacios o tabulaciones. Los espacios de los nombres, categorías y marcas se normalizan para consolidar equivalencias.
- Cada consulta tiene un tiempo de espera de 15 segundos. Si ocurre un error al consultar la base de datos, el servicio responde HTTP 503.

Estos límites reducen la carga de las consultas. Con una réplica en otra VM también se separa el consumo de CPU, memoria y disco. La replicación es asíncrona, por lo que los reportes pueden presentar un pequeño desfase respecto de las transacciones. Una réplica no reemplaza un respaldo.

## Despliegue posterior de la réplica

Realiza esta configuración cuando estén disponibles ambas VMs. Conserva los volúmenes existentes de la principal y efectúa un respaldo antes de activar GTID.

1. Configura las IP privadas y el firewall. La réplica necesita acceder al puerto 3306 del principal y el backend al de la réplica. Usa certificados de servidor emitidos por la misma CA, con nombres o direcciones que coincidan con los hosts de conexión. Cada directorio TLS debe contener `ca.pem`, `server-cert.pem` y `server-key.pem`.
2. En la VM principal configura `MYSQL_PRIMARY_BIND_ADDRESS` y `MYSQL_PRIMARY_TLS_DIR`. En la VM secundaria configura `MYSQL_REPLICA_BIND_ADDRESS`, `MYSQL_REPLICA_ROOT_PASSWORD`, `MYSQL_REPLICA_CA_FILE` y `MYSQL_REPLICA_TLS_DIR`. Mantén `MYSQL_REPLICA_SUPER_READ_ONLY=OFF` durante la inicialización del volumen nuevo.

```bash
# VM principal
docker compose -f compose.vm.yaml -f compose.mysql-primary.yaml up -d

# VM secundaria
docker compose -f compose.mysql-replica.yaml up -d
```

3. Comprueba que GTID está habilitado y que las migraciones de la principal se aplicaron. Desde una sesión administrativa de MySQL en la principal, sin seleccionar una base de datos, crea un usuario exclusivo de replicación y limita su host a la IP privada de la réplica.

```sql
CREATE USER 'replicador'@'IP_PRIVADA_REPLICA' IDENTIFIED BY 'SECRETO_REPLICACION' REQUIRE SSL;
GRANT REPLICATION SLAVE ON *.* TO 'replicador'@'IP_PRIVADA_REPLICA';
```

4. Obtén una copia inicial consistente con GTID de la base `dumbo`, evitando ejecutar migraciones mientras se genera. Transfiere el archivo por un canal seguro e impórtalo únicamente en la réplica nueva, antes de iniciar la replicación. Protege el archivo porque contiene datos del sistema.

```bash
# VM principal
umask 077
docker compose -f compose.vm.yaml -f compose.mysql-primary.yaml exec -T db \
  sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysqldump -uroot --single-transaction --set-gtid-purged=ON --routines --triggers --events --databases dumbo' > dumbo-inicial.sql

# VM secundaria, después de transferir el archivo
docker compose -f compose.mysql-replica.yaml exec -T replica \
  sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -uroot' < dumbo-inicial.sql
```

5. Desde una sesión administrativa local en la réplica, crea una cuenta de solo lectura para el backend. Las vistas usan `SQL SECURITY INVOKER`, por lo que también necesitan acceso a las tablas de origen. Sustituye el host y los secretos por sus valores reales.

```sql
SET SESSION sql_log_bin = 0;
CREATE USER 'reportes'@'IP_PRIVADA_BACKEND' IDENTIFIED BY 'SECRETO_REPORTES' REQUIRE SSL;
GRANT SELECT ON dumbo.reporte_catalogo TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.reporte_ventas_diarias TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.reporte_ventas_productos TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.reporte_inventario TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.productos TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.pedidos TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.detalles_pedido TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.equivalencias_producto TO 'reportes'@'IP_PRIVADA_BACKEND';
GRANT SELECT ON dumbo.articulos_reporte TO 'reportes'@'IP_PRIVADA_BACKEND';
SET SESSION sql_log_bin = 1;

CHANGE REPLICATION SOURCE TO
    SOURCE_HOST='HOST_PRIVADO_PRINCIPAL',
    SOURCE_PORT=3306,
    SOURCE_USER='replicador',
    SOURCE_PASSWORD='SECRETO_REPLICACION',
    SOURCE_AUTO_POSITION=1,
    SOURCE_SSL=1,
    SOURCE_SSL_CA='/etc/mysql/source-ca.pem',
    SOURCE_SSL_VERIFY_SERVER_CERT=1;

START REPLICA;
SET GLOBAL super_read_only = ON;
SHOW REPLICA STATUS\G
```

6. Deja `MYSQL_REPLICA_SUPER_READ_ONLY=ON` en el .env de la réplica para mantener la protección después de reiniciar. Comprueba que `Replica_IO_Running` y `Replica_SQL_Running` indiquen `Yes`, que no existan errores y que los datos de prueba se propaguen. Supervisa `Seconds_Behind_Source` y el estado de ambos procesos; una réplica accesible puede contener datos atrasados si la replicación se interrumpe.
7. Configura la conexión en el .env privado de la VM principal y recrea el backend usando ambos archivos Compose. El nombre del servidor debe coincidir con el certificado y la CA ya se monta en el contenedor del backend mediante la configuración del principal.

```env
REPORTES_USAR_BASE_PRINCIPAL=false
MYSQL_REPORTES_CONNECTION_STRING='Server=HOST_PRIVADO_REPLICA;Port=3306;Database=dumbo;User ID=reportes;Password="SECRETO_REPORTES";SslMode=VerifyFull;SslCa=/etc/mysql/reportes-ca.pem'
```

Comprueba los tres reportes y simula una caída de la réplica en un entorno de pruebas. Las ventas deben continuar operativas y los reportes deben responder HTTP 503 hasta recuperar la conexión.
