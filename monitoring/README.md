# Monitoreo de Dumbo con Prometheus y Grafana

## Presentación en las VM reales

El monitoreo está desplegado y verificado en `dumbo-backend` (`192.168.56.10`) y `dumbo-frontend` (`192.168.56.11`, también réplica MySQL). Prometheus y Grafana se ejecutan en el backend. Se verificaron los 8 targets en UP, las 34 consultas/paneles provisionados con muestras reales, ambas conexiones MySQL, la replicación GTID con retraso de 0 s y la API y frontend con HTTP 200.

Desde Windows, si necesitas restablecer los servicios, abre SSH en las dos VM y utiliza los Compose completos:

```bash
# VM backend (ssh -p 2223 vboxuser@127.0.0.1)
cd /opt/dumbo-backend
sudo docker compose -f compose.vm.yaml -f compose.mysql-primary.yaml -f compose.monitoring.yaml up -d
sudo bash replication/primary.sh status
python3 monitoring/check.py --replica
```

```bash
# VM frontend/réplica (ssh -p 2222 vboxuser@127.0.0.1)
cd /opt/dumbo-backend
sudo docker compose -f compose.mysql-replica.yaml -f compose.monitoring-replica.yaml up -d
sudo docker compose -f compose.monitoring-exporters.yaml -f compose.monitoring-remote.yaml up -d
sudo bash replication/replica.sh status
```

Abre un túnel en otra terminal PowerShell y déjala activa:

```powershell
ssh -N -p 2223 -L 19090:127.0.0.1:9090 -L 13000:127.0.0.1:3000 vboxuser@127.0.0.1
```

- Prometheus: `http://localhost:19090/targets`, 8/8 UP, sin autenticación HTTP.
- Grafana: `http://localhost:13000`, usuario `admin`, contraseña `GRAFANA_ADMIN_PASSWORD` configurada en `/opt/dumbo-backend/.env`.
- En Grafana, abre los cuatro dashboards en la carpeta Dumbo. Selecciona la última ventana de 15 minutos y actualiza cada 15 segundos.

En otra ventana de PowerShell genera actividad sobre la API real:

```powershell
$api = 'http://127.0.0.1:18082'
1..20 | ForEach-Object {
    curl.exe -s -o NUL -w "Productos HTTP %{http_code}\n" "$api/api/productos"
    curl.exe -s -o NUL -w "Sin sesión HTTP %{http_code}\n" "$api/api/auth/yo"
    Start-Sleep -Seconds 1
}
```

Consulta `up`, `mysql_up`, `mysql_slave_status_seconds_behind_source{role="replica"}` y `sum by (code) (rate(http_requests_received_total[1m]))` en Prometheus. La demostración de escrituras replicadas está en la [guía de replicación](../replication/README.md).

La API desplegada utiliza `monitoring-local`, construida desde la revisión `6a30b073bbc03314afd029298124d7011c0bb6f7` de `develop` con la instrumentación Prometheus. El timer de actualización se encuentra activo y utiliza `monitoring/update-backend.sh` mediante el drop-in de systemd `dumbo-backend-update.service.d/monitoring.conf`. Conserva los tres archivos Compose y omite el pull de Docker Hub mientras se usa ese tag local. Cuando se publique una imagen oficial instrumentada, cambia `BACKEND_TAG` al tag publicado para reanudar la descarga automática.

## Arquitectura encontrada

Dumbo se organiza en dos repositorios y se despliega en máquinas virtuales Ubuntu independientes. Los comandos locales de despliegue registran los directorios `/opt/dumbo-frontend` y `/opt/dumbo-backend`, y accesos SSH de VirtualBox en los puertos 2222 y 2223. Consulta `hostname -I` en cada VM para identificar sus IP y `hostname` para identificar qué puerto SSH corresponde a cada una. Los archivos de clase emplean otras IP y un ejemplo FastAPI/PostgreSQL. La configuración de este proyecto corresponde a los siguientes servicios.

| Componente | Tecnología y versión | Configuración existente |
|---|---|---|
| Frontend | Next.js 16.4.6, React 19.3.1, Node.js 24.22.1, npm 12.2.1, TypeScript 5.9.3, Tailwind 4.3.3 | Dockerfile multietapa, usuario `node`, servidor standalone :3000, Nginx 1.30.6-alpine :80; `BACKEND_URL` apunta a la API, `NEXT_PUBLIC_DATA_SOURCE=api` se fija al compilar la imagen. |
| API | ASP.NET Core 10, C#, MySqlConnector 2.6.1, JwtBearer/OpenAPI 10.0.1 | Dockerfile SDK/runtime .NET 10, ejecución :8080, publicación por defecto 127.0.0.1:5033; controladores, servicios, repositorios, JWT, migraciones SQL, Mercado Pago y SMTP. |
| Base | MySQL 8.4 | `db:3306`, volumen `mysql_data`, esquema `dumbo`, credenciales `MYSQL_PASSWORD` y `MYSQL_ROOT_PASSWORD`, migraciones automáticas al iniciar la API. |
| Correo | Mailpit (`axllent/mailpit:latest`) | `mailpit:1025` para SMTP, interfaz 127.0.0.1:8025. |
| Replicación opcional | MySQL 8.4 / GTID | `compose.mysql-primary.yaml` publica 3306 en IP privada y monta TLS; `compose.mysql-replica.yaml` crea `replica` de solo lectura y volumen `replica_data`. Son configuraciones disponibles en el repo; confirmar si están desplegadas. |

`compose.vm.yaml` define el proyecto Docker `dumbo-backend`. Su red bridge predeterminada resuelve `backend`, `db` y `mailpit` por DNS. El archivo de Compose del frontend en la carpeta superior define `frontend` y `nginx` en otra red bridge. GitHub Actions construye y publica imágenes amd64/arm64 en Docker Hub desde `develop` (tag `develop`) y `main` (tag `latest`). La documentación de las VM registra timers systemd `dumbo-frontend-update.timer` y `dumbo-backend-update.timer`. Las IP, estado de estos timers y contenido de sus unidades requieren comprobarse en las VM.

En la carpeta superior existe también un `compose.vm.yaml` de un backend Python/PostgreSQL distinto. Para Dumbo .NET usar el `compose.vm.yaml` de **dumbo-backend**.

Variables existentes de despliegue y ejecución:

| Servicio | Variables |
|---|---|
| Imagen backend | `DOCKERHUB_USERNAME`, `BACKEND_TAG` |
| API | `BACKEND_BIND_ADDRESS`, `BACKEND_PORT`, `FRONTEND_URL`, `JWT_KEY`, `MERCADO_PAGO_ACCESS_TOKEN_PRUEBA`, `MERCADO_PAGO_FIRMA_WEBHOOK`. Compose configura `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_HTTP_PORTS`, `ConnectionStrings__MySql`, `Jwt__Key`, `Frontend__Url`, `MercadoPago__*` y `Smtp__*`. |
| MySQL / correo | `MYSQL_ROOT_PASSWORD`, `MYSQL_PASSWORD`, `MAILPIT_PORT`; canal SMTP interno sin SSL para Mailpit. |
| Principal / réplica | `MYSQL_PRIMARY_BIND_ADDRESS`, `MYSQL_PRIMARY_TLS_DIR`, `MYSQL_REPLICA_ROOT_PASSWORD`, `MYSQL_REPLICA_BIND_ADDRESS`, `MYSQL_REPLICA_CA_FILE`. |
| Frontend | `DOCKERHUB_USERNAME` para la imagen, `BACKEND_URL` en ejecución, `NEXT_PUBLIC_DATA_SOURCE` durante la compilación. |

## Arquitectura con monitoreo

```mermaid
flowchart LR
  U[Navegador] --> N
  subgraph F[VM frontend]
    N[Nginx :80] --> FE[Next.js :3000]
    FN[Node Exporter :9100]
    FC[cAdvisor :8085]
  end
  subgraph B[VM backend]
    FE -->|HTTP :5033| A[API .NET :8080]
    A --> D[(MySQL :3306)]
    A --> M[Mailpit]
    E[MySQL Exporter :9104] --> D
    A --- AM[Métricas API :9464]
    BN[Node Exporter :9100]
    BC[cAdvisor :8080 interno]
    P[Prometheus :9090] -->|scrape| AM
    P --> E
    P --> BN
    P --> BC
    G[Grafana :3000] --> P
    P --- PV[(prometheus_data)]
    G --- GV[(grafana_data)]
    D --- DV[(mysql_data)]
  end
  P --> FN
  P --> FC
  subgraph R[VM réplica opcional]
    RDB[(MySQL réplica)]
    RE[MySQL Exporter :9104] --> RDB
    RN[Node Exporter :9100]
    RC[cAdvisor :8085]
  end
  D -. GTID/TLS .-> RDB
  P -. scrape opcional .-> RE
  P -. scrape opcional .-> RN
  P -. scrape opcional .-> RC
```

| Servicio | Versión fijada | Función / endpoint |
|---|---|---|
| Prometheus | 3.13.7 LTS | Extrae muestras cada 15 s (timeout 10 s), las consulta con PromQL y conserva 30 días en volumen nombrado. |
| Grafana OSS | 13.4.0 | Dashboards automáticos, datasource `Prometheus` con UID `dumbo-prometheus`, persistencia en SQLite `/var/lib/grafana`. |
| Node Exporter | 1.13.1 | `/metrics` en :9100, CPU, memoria, disco y red del host Linux. Usa PID y red del host, raíz montada de solo lectura. |
| cAdvisor | 0.61.1 | `/metrics` interno :8080, recursos de cada contenedor. Usa montajes del host y modo privilegiado para acceder a cgroups y estadísticas Docker. |
| MySQL Exporter | 0.21.0 | `/metrics` :9104. Conecta a `db:3306` o `replica:3306`. Cuenta separada con máximo 3 conexiones y permisos oficiales de lectura/observación. |
| Instrumentación .NET | prometheus-net.AspNetCore 8.2.1 | Servidor independiente interno `backend:9464/metrics` activado por `Metrics__Port`. Registra conteo, códigos, duración e inflight con etiquetas de rutas MVC, método y estado. |

La API conserva su puerto 8080 y los endpoints habituales. La recolección en 9464 no atraviesa los controladores, la autenticación ni la redirección HTTPS, y no cuenta las consultas de Prometheus como solicitudes de negocio. El puerto 9464 se comparte por DNS interno, sin publicación en el host. Grafana y Prometheus se publican únicamente en loopback del backend. Los exporters remotos solo escuchan en la IP privada elegida; limita tráfico entrante a la IP privada del backend (en el firewall/red del hipervisor y, para puertos publicados por Docker, mediante las reglas de filtrado aplicables a Docker). Los accesos al Docker daemon que requiere cAdvisor son privilegiados. No publiques estos servicios en Internet.

## Archivos

| Archivo | Función |
|---|---|
| `src/Dumbo.Api/Program.cs`, `Dumbo.Api.csproj` | Servidor de métricas e instrumentación HTTP. |
| `compose.monitoring.yaml` | Complemento del Compose existente; crea Prometheus, Grafana y exporters del backend. |
| `compose.monitoring-exporters.yaml` | Definiciones reutilizables de exporters Linux/Docker. |
| `compose.monitoring-remote.yaml` | Publicación privada de exporters para VM frontend/réplica. |
| `compose.monitoring-replica.yaml` | Exporter de MySQL de la réplica opcional. |
| `.env.example` | Variables y puertos del monitoreo. |
| `monitoring/prometheus/prometheus.yml` y `targets/` | Scrapes locales por DNS y descubrimiento de VM remotas por IP. |
| `monitoring/grafana/provisioning/`, `dashboards/` | Fuente de datos y cuatro dashboards versionados. |
| `monitoring/provision-mysql.sh` | Alta o ajuste idempotente de `dumbo_metrics` en un volumen nuevo o existente. |
| `monitoring/register-remote.py` | Actualiza los targets remotos sin reiniciar Prometheus. |
| `monitoring/check.py` | Comprobación de targets, métricas y operaciones HTTP reales. |

## Desplegar desde cero o actualizar el backend

Requisitos en Ubuntu: Docker Engine con Compose v2 o superior, Python 3, `curl`, `openssl`, Git (si se construye desde fuentes), acceso a Docker Hub y GHCR. Para conocer el estado real de cada VM ejecuta `hostname`, `hostname -I`, `sudo docker version`, `sudo docker compose version` y `ip -4 addr show`. Trabaja en la VM backend.

Si los cambios todavía están en tu copia local de Windows, prepara un archivo con las fuentes y la configuración (excluyendo `.env`, `.git` y la salida de compilación). Primero ejecuta los dos SSH documentados con `hostname` para identificar el backend. Luego, desde la raíz local de `dumbo-backend` en PowerShell:

```powershell
$backendSsh = Read-Host 'Puerto SSH de la VM backend (2222 o 2223)'
$package = Join-Path $env:TEMP 'dumbo-monitoring-deploy.tar.gz'
tar.exe -czf $package --exclude='*/bin' --exclude='*/obj' Dockerfile .dockerignore Dumbo.sln src compose.vm.yaml compose.mysql-primary.yaml compose.mysql-replica.yaml compose.monitoring.yaml compose.monitoring-exporters.yaml compose.monitoring-remote.yaml compose.monitoring-replica.yaml monitoring .env.example README.md
scp -P $backendSsh $package vboxuser@127.0.0.1:/tmp/dumbo-monitoring-deploy.tar.gz
ssh -p $backendSsh vboxuser@127.0.0.1
```

En el backend extrae los archivos en el directorio de despliegue. Si las VM ya tienen configuraciones específicas, revisa sus Compose actuales antes de reemplazar los archivos base. El paquete no incluye el `.env` actual de la VM.

```bash
sudo mkdir -p /opt/dumbo-backend
sudo tar -xzf /tmp/dumbo-monitoring-deploy.tar.gz -C /opt/dumbo-backend
```

```bash
cd /opt/dumbo-backend
# Para instalación nueva solamente:
sudo sh -c 'test -f .env || cp .env.example .env'
sudo chmod 600 .env
sudo nano .env
```

Completa `DOCKERHUB_USERNAME`, `BACKEND_TAG`, `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`, `JWT_KEY`, `FRONTEND_URL`, el bind/puerto de la API y, si corresponde, Mercado Pago. En una instalación existente conserva las credenciales y etiquetas vigentes del despliegue. Genera los dos nuevos secretos, por separado, con `openssl rand -hex 32` y pega el resultado en las respectivas variables `MYSQL_EXPORTER_PASSWORD` y `GRAFANA_ADMIN_PASSWORD`. El exporter requiere una cadena hexadecimal de al menos 32 caracteres para el script SQL. `GRAFANA_ADMIN_USER=admin`, `PROMETHEUS_PORT=9090` y `GRAFANA_PORT=3000` son los valores iniciales. Confirma el gateway que representa `host-gateway` en Docker Engine:

```bash
sudo docker network inspect bridge --format '{{(index .IPAM.Config 0).Gateway}}'
```

Configura `NODE_EXPORTER_BIND_ADDRESS` con ese valor (habitualmente `172.17.0.1`). Asegura que `BACKEND_BIND_ADDRESS` permita el acceso desde la VM frontend, normalmente la IP privada del backend o `0.0.0.0` con filtrado. `FRONTEND_URL` debe ser el origen real que utiliza el navegador.

En una prueba local bajo Docker Desktop, si su VM Linux no admite propagación `rslave` en `/`, configura `NODE_EXPORTER_ROOT_MOUNT_OPTIONS=ro` como alternativa de solo lectura y `NODE_EXPORTER_GATEWAY` con la IP del gateway bridge observado. Los datos de Node Exporter en ese entorno pertenecen a la VM Linux de Docker Desktop. Ubuntu con Docker Engine utiliza `ro,rslave` y `host-gateway` por defecto.

La API debe usar una imagen que ya incluya este cambio. Puedes compilarla en la VM una vez que hayas copiado o clonado la versión modificada del repositorio:

```bash
# En .env configura DOCKERHUB_USERNAME=sebastiangv02 y BACKEND_TAG=monitoring-local
sudo docker build -t docker.io/sebastiangv02/dumbo-backend:monitoring-local .
```

Para usar el mecanismo de publicación habitual, construye y publica la nueva versión mediante el workflow del repositorio y configura `BACKEND_TAG` con el tag efectivamente publicado. El tag `monitoring-local` corresponde a una compilación local y no está publicado en Docker Hub.

Usa estos comandos en Bash dentro del repositorio. La variable `dc` evita repetir opciones. Si ya tienes el MySQL principal configurado para replicar con TLS, añade al arreglo `-f compose.mysql-primary.yaml` **antes** de `-f compose.monitoring.yaml` y conserva sus variables TLS y de IP. Aplica los mismos archivos a todos los comandos que creen o actualicen contenedores.

```bash
dc=(sudo docker compose -f compose.vm.yaml -f compose.monitoring.yaml)
"${dc[@]}" config --quiet
"${dc[@]}" pull prometheus grafana node-exporter cadvisor mysql-exporter
"${dc[@]}" up -d --wait db
sudo bash monitoring/provision-mysql.sh primary
"${dc[@]}" up -d
"${dc[@]}" ps
"${dc[@]}" logs --tail=30 backend prometheus grafana mysql-exporter
"${dc[@]}" exec -T prometheus promtool check config /etc/prometheus/prometheus.yml
```

El script de provisionamiento conecta como administrador a través del socket interno de MySQL. Crea un usuario de servicio con `PROCESS`, `REPLICATION CLIENT`, `SELECT` y un límite de conexiones, sin permisos de escritura. Desactiva el binlog de esa sesión para que la cuenta y su secreto sean locales de cada nodo. Se puede repetir en cada nodo para rotar su secreto. No depende de los scripts de inicialización de un volumen vacío. Cuando se rota `MYSQL_EXPORTER_PASSWORD`, ejecuta `up -d --wait db`, repite el script y recrea `mysql-exporter`; usa el mismo Compose y los mismos volúmenes.

Para instalaciones con timers, comprueba los comandos que ejecutan:

```bash
systemctl is-active docker dumbo-backend-update.timer
systemctl cat dumbo-backend-update.service
```

Actualiza la unidad o script de actualización existente para que los comandos Compose incluyan `-f compose.vm.yaml -f compose.monitoring.yaml` (y la configuración del principal si corresponde). Después de editar una unidad systemd ejecuta `sudo systemctl daemon-reload`. Si el servicio descarga imágenes del registro, usa un tag publicado con métricas y comprueba que el despliegue conserva el puerto 9464 interno. Los archivos de esas unidades viven en la VM y deben revisarse allí.

## VM frontend y exporters remotos

En la VM frontend conserva el Compose de `frontend` + `nginx`, su archivo `nginx.conf` y `BACKEND_URL=http://IP_PRIVADA_BACKEND:5033`. Desde cero, copia el `docker-compose.yaml` de la carpeta Proyecto y `dumbo-frontend/nginx.conf` a `/opt/dumbo-frontend`, define `DOCKERHUB_USERNAME=sebastiangv02` en su `.env` y configura el servicio `frontend` con `environment: { BACKEND_URL: 'http://IP_PRIVADA_BACKEND:5033' }` usando la IP real y la imagen de frontend con integración API publicada. Luego:

```bash
cd /opt/dumbo-frontend
sudo docker compose pull
sudo docker compose up -d
sudo docker compose ps
curl -fsS http://127.0.0.1/ -o /dev/null
```

Para vigilar la VM frontend, copia los dos archivos `compose.monitoring-exporters.yaml` y `compose.monitoring-remote.yaml` desde este repositorio a un directorio separado de la VM (por ejemplo `/opt/dumbo-monitoring`). Dentro de él crea un `.env` con `NODE_EXPORTER_BIND_ADDRESS=IP_PRIVADA_FRONTEND`. Utiliza la IP de un enlace privado accesible desde el backend. Los dos procesos de observación tienen su propio proyecto Compose y no recrean Nginx ni Next.js.

```bash
cd /opt/dumbo-monitoring
sudo docker compose -f compose.monitoring-exporters.yaml -f compose.monitoring-remote.yaml config --quiet
sudo docker compose -f compose.monitoring-exporters.yaml -f compose.monitoring-remote.yaml up -d
sudo docker compose -f compose.monitoring-exporters.yaml -f compose.monitoring-remote.yaml ps
```

De vuelta en la **VM backend**, usa los puertos privados 9100 y 8085 de la VM frontend. Comprueba primero que el firewall permite el acceso desde el backend. El registro de IP es dinámico, por lo que basta esperar hasta un minuto para ver los nuevos targets.

```bash
cd /opt/dumbo-backend
read -rp 'IP privada de frontend: ' FRONTEND_IP
curl -fsS "http://$FRONTEND_IP:9100/metrics" -o /dev/null
curl -fsS "http://$FRONTEND_IP:8085/metrics" -o /dev/null
sudo python3 monitoring/register-remote.py frontend "$FRONTEND_IP"
```

Si la VM réplica ya está en uso, instala allí los exporters de host de la misma manera con su propia IP privada. Copia también este repositorio a la réplica, configura las variables `MYSQL_REPLICA_ROOT_PASSWORD`, `MYSQL_REPLICA_BIND_ADDRESS`, `MYSQL_REPLICA_CA_FILE` existentes y `MYSQL_EXPORTER_PASSWORD` distinto al del principal, además de `NODE_EXPORTER_BIND_ADDRESS` con su IP privada. Conserva la configuración actual de réplica, volumen y certificados. En esa VM:

```bash
cd /opt/dumbo-backend
rep=(sudo docker compose -f compose.mysql-replica.yaml -f compose.monitoring-replica.yaml)
"${rep[@]}" up -d replica
"${rep[@]}" exec -T replica mysqladmin ping --silent
sudo bash monitoring/provision-mysql.sh replica
"${rep[@]}" up -d mysql-exporter
```

En el backend registra la réplica solamente después de comprobar que sus tres endpoints responden (9100, 8085 y 9104):

```bash
read -rp 'IP privada de réplica: ' REPLICA_IP
for port in 9100 8085 9104; do curl -fsS "http://$REPLICA_IP:$port/metrics" -o /dev/null || break; done
sudo python3 monitoring/register-remote.py replica "$REPLICA_IP"
```

Si una VM cambia de IP, vuelve a ejecutar el registro con la nueva IP. Para retirar una VM de la supervisión, elimina sus JSON del directorio `monitoring/prometheus/targets/`. Los targets locales siempre se mantienen por nombre de servicio y por `host.docker.internal`, que resuelve el gateway de Docker. Los archivos JSON de red específicos de tu instalación quedan ignorados por Git.

## Acceso a las interfaces

En el PC, abre un túnel SSH a la VM backend, usando el puerto de VirtualBox que hayas verificado con `hostname`. Por ejemplo, si es el 2222:

```powershell
ssh -N -p 2222 -L 9090:127.0.0.1:9090 -L 3000:127.0.0.1:3000 vboxuser@127.0.0.1
```

Mantén la terminal abierta. En el navegador:

- [Prometheus](http://localhost:9090) y [Targets](http://localhost:9090/targets).
- [Grafana](http://localhost:3000). Usuario y contraseña definidos en `.env`. Abre **Dashboards → Dumbo**.

Si el puerto 3000 está ocupado en el PC, usa `-L 3300:127.0.0.1:3000` y abre `http://localhost:3300`. La contraseña de Grafana se aplica al inicializar el volumen; si cambias la variable una vez creado el volumen, usa la interfaz de administración de Grafana para cambiar la contraseña existente.

## Dashboards y demostración

| Dashboard | Paneles principales |
|---|---|
| **Servidores Linux** | Disponibilidad de Node Exporter, CPU %, RAM usada/disponible, capacidad de disco, lectura/escritura B/s, actividad %, red B/s por interfaz. |
| **Contenedores Docker** | cAdvisor UP, estado observado de contenedor (últimos 45 s; 1 hora de historial), CPU %, RAM working set, disco y red B/s por nombre y servidor. 100% de CPU representa un núcleo lógico. |
| **API ASP.NET Core** | UP, contador acumulado desde arranque, tasa total y por código, latencia promedio/p95/p99, errores 4xx/5xx %, tasa y p95 por controlador/acción/método y solicitudes simultáneas. |
| **MySQL** | `mysql_up`, conexiones conectadas/activas, consultas/s, COMMIT/ROLLBACK explícitos/s, tamaño estimado del esquema `dumbo`, operaciones de filas, B/s InnoDB, consultas lentas, uso de conexiones y retraso de réplica cuando existe. |

Los contadores se consultan con `rate()` para observar actividad por segundo y tolerar reinicios. Los porcentajes se muestran de 0 a 100, excepto CPU de contenedor que puede superar 100. El tamaño MySQL depende de las estadísticas de `information_schema`; cambios pequeños o recientes pueden tardar en verse. Las consultas MySQL incluyen el propio monitoreo y las transacciones explícitas no incluyen autocommit. P95/p99 necesitan tráfico y suficientes muestras. Los contenedores detenidos desaparecen después de la ventana de observación; usa `docker compose ps -a` para confirmar su estado histórico. La caída del exporter se refleja en su panel UP.

En la VM backend ejecuta:

```bash
cd /opt/dumbo-backend
python3 monitoring/check.py
# Cuando estén instalados también los exporters frontend:
python3 monitoring/check.py --frontend
# Si existe además una réplica monitorizada:
python3 monitoring/check.py --frontend --replica
```

Si modificaste puertos, usa `--prometheus http://127.0.0.1:PUERTO --api http://127.0.0.1:PUERTO_API` o la IP del bind real de la API. El script espera targets UP, métricas de hardware, contenedores y SQL, así como `mysql_up=1`. Ejecuta 10 consultas públicas de productos y 10 llamadas a `/api/auth/yo` sin JWT (200 y 401 respectivamente), y espera que crezcan las métricas HTTP observadas por Prometheus. Son operaciones de solo lectura.

En Prometheus consulta estas expresiones:

```promql
up
mysql_up
node_memory_MemAvailable_bytes
container_memory_working_set_bytes{name!=""}
sum by (code) (rate(http_requests_received_total[1m]))
histogram_quantile(0.95, sum by (le) (rate(http_request_duration_seconds_bucket[1m])))
mysql_info_schema_schema_size_bytes{schema="dumbo"}
mysql_global_status_threads_connected
```

En Grafana selecciona la última hora, refresco de 15 s. Ejecuta el script de prueba varias veces, abre el catálogo desde el frontend, inicia sesión con un usuario válido de prueba y realiza operaciones existentes de catálogo/carrito en datos de prueba. Observa los cambios temporales del tráfico, códigos HTTP, latencias y consultas MySQL. Para validar que la configuración es automática, abre los cuatro dashboards directamente desde la carpeta Dumbo sin importar archivos manualmente.

## Seeder

El código actual contiene `DatosPrueba.ObtenerUsuarios()` con cinco cuentas de demostración. `Migraciones.Aplicar()` las inserta en una transacción exclusivamente al iniciar la API con `ASPNETCORE_ENVIRONMENT=Development` y cuando `usuarios` está vacía. Las migraciones se serializan por bloqueo MySQL, y los datos de prueba no se vuelven a insertar en una base con usuarios. No existe en esta versión un comando de seeding masivo utilizable en producción.

Realiza una prueba inicial con las operaciones GET anteriores. Si necesitas observar el seeding actual, utiliza un proyecto Compose de prueba con un volumen MySQL vacío y credenciales independientes de las del despliegue. En el servicio `backend` de ese entorno establece `ASPNETCORE_ENVIRONMENT: Development` antes de su primer arranque. Observa el log de arranque y `SELECT COUNT(*) FROM usuarios;` en MySQL, y verifica que el contador permanece en cinco al reiniciar la API sin otras inserciones. Después consulta catálogo y autenticación para producir métricas HTTP. Prometheus debe estar activo antes del seeding para observar la actividad durante la operación.

Cuando el equipo termine el seeder, inicia los exporters y Prometheus, deja un minuto de línea base, ejecuta su comando real contra una base de pruebas con los mismos esquemas y variables del entorno, y registra la hora de inicio/fin y el resultado. Contrasta los gráficos de consultas/s, transacciones, filas, disco, conexiones, CPU/RAM y tamaño antes/durante/después; luego comprueba una consulta normal de la API. Si el seeder se conecta directamente a MySQL, su trabajo aparecerá en métricas de MySQL y recursos, mientras que las métricas HTTP cambiarán con las solicitudes a la API. No se incluye la prueba de 500 usuarios del Control 4.

## Iniciar, detener y comprobar persistencia

Desde `/opt/dumbo-backend`, vuelve a definir el arreglo Bash de Compose usado en el despliegue. Para operar solo el monitoreo:

```bash
dc=(sudo docker compose -f compose.vm.yaml -f compose.monitoring.yaml)
"${dc[@]}" up -d prometheus grafana node-exporter cadvisor mysql-exporter
"${dc[@]}" stop prometheus grafana node-exporter cadvisor mysql-exporter
"${dc[@]}" start prometheus grafana node-exporter cadvisor mysql-exporter
"${dc[@]}" restart prometheus grafana
"${dc[@]}" ps
```

Ejecuta `python3 monitoring/check.py`, espera dos intervalos de scrape y anota el instante. Reinicia Prometheus y Grafana. Comprueba que los dashboards continúan disponibles y consulta en Prometheus el mismo período anterior al reinicio. Verifica también `sudo docker volume ls --filter label=com.docker.compose.project=dumbo-backend`, que debe listar `mysql_data`, `prometheus_data` y `grafana_data` con prefijo del proyecto. `docker compose down` detiene toda la aplicación y conserva los volúmenes nombrados. El flag `-v` elimina esos datos, así que úsalo únicamente al limpiar un entorno de prueba desechable. Para que los contenedores vuelvan a iniciar el mismo Compose, usa `up -d` con todos sus archivos.

## Validación realizada

Se usó un despliegue aislado en la VM Linux de Docker Desktop 29.5.2, proyecto `dumbo-monitoring-validation`, con MySQL nuevo y puertos locales alternativos. El código se compiló con el SDK .NET 10.0.405 (cero errores y advertencias) y el Dockerfile del backend produjo una imagen ejecutable. Se descargaron las cinco imágenes de monitoreo con los tags definidos en Compose. Las configuraciones Compose del backend, principal GTID, réplica y exporters remotos pasaron `config --quiet`. `promtool check config` confirmó la sintaxis de Prometheus.

| Prueba | Resultado observado |
|---|---|
| Servicios principales | API, MySQL, Mailpit, Prometheus, Grafana, Node Exporter, cAdvisor y MySQL Exporter iniciados. |
| Targets locales | `api`, `node`, `cadvisor`, `mysql` y `prometheus` en UP. `mysql_up=1`. |
| Operaciones HTTP | 10 GET de catálogo con HTTP 200 y 10 GET de sesión sin token con HTTP 401; aumento de contador, códigos y duración observados. |
| Frontend | Una instancia aislada de la imagen `vm1-api-20261217-r3` devolvió HTTP 200 en `/api/productos` a través del proxy de Next.js. |
| Provisioning Grafana | Datasource saludable, cuatro dashboards disponibles (34 paneles), consultas PromQL válidas con muestras para todos los paneles locales; retraso de réplica vacío al no existir una réplica en el entorno de prueba. |
| Seeder de desarrollo | `usuarios` pasó de 0 a 5; tras reiniciar API y base de datos permanecieron 5. |
| Persistencia | Después de reiniciar Prometheus y Grafana la serie histórica anterior seguía disponible, los cuatro dashboards permanecieron accesibles y se observaron los tres volúmenes nombrados. Se repitió exitosamente la comprobación HTTP. |
| Configuración remota | Se verificó que el script genere los cinco JSON de descubrimiento para frontend y réplica con IP de prueba, en un directorio temporal. |

La prueba local necesitó `NODE_EXPORTER_ROOT_MOUNT_OPTIONS=ro` y `NODE_EXPORTER_GATEWAY=172.17.0.1` debido a la propagación de montajes de Docker Desktop. Después se desplegó y validó el monitoreo en las VM reales, como se detalla en la sección de presentación. Las pruebas locales usaron credenciales y volúmenes independientes de la instalación del proyecto. El panel de retraso usa la métrica `mysql_slave_status_seconds_behind_source` de MySQL 8.4 y admite la anterior `seconds_behind_master`.

## Solución de problemas

| Problema | Comprobación y solución |
|---|---|
| `api` DOWN | Verifica `backend` en `ps`, logs y `Metrics__Port=9464`. La imagen debe contener la biblioteca y el código nuevo; reconstruye o utiliza el tag correcto. |
| `node` DOWN | Confirma que el gateway `host-gateway` y `NODE_EXPORTER_BIND_ADDRESS` coinciden en el backend. Comprueba `ss -lntp` en Linux. En la VM remota verifica IP privada y firewall. |
| cAdvisor DOWN o sin containers | Revisa `logs cadvisor`, dispositivos `/dev/kmsg`, `/dev/disk`, cgroups y raíz real de almacenamiento de Docker (`sudo docker info --format '{{.DockerRootDir}}'`). Ajusta los montajes si el Docker de la VM usa otra ruta. Linux con Docker Engine es el entorno previsto. |
| MySQL exporter UP pero `mysql_up=0` | El endpoint HTTP responde, pero falla la conexión SQL. Repite el provisionamiento con la misma contraseña hexadecimal de `.env`; comprueba la salud de `db`/`replica` y logs del exporter. |
| No aparece una métrica de réplica | Comprueba el estado de replicación GTID con `SHOW REPLICA STATUS\G` en la réplica. El gráfico de retraso requiere que exista un canal replicando. |
| Grafana sin datos | Abre Targets en Prometheus, confirma datasource `dumbo-prometheus` y rango de tiempo. Espera al menos dos scrapes y genera tráfico real. Comprueba los logs de provisioning. |
| Puertos en uso | Cambia `PROMETHEUS_PORT` o `GRAFANA_PORT` en `.env` y recrea ese servicio. Mantén los puertos internos 9090/3000. Ajusta los túneles y los comandos de comprobación. |
| Exporter remoto inaccesible | Verifica IP de VM, interfaz privada y reglas que permitan conexiones desde el backend. Repite el registro cuando cambie la IP. |
| Prometheus pierde histórico | Confirma el volumen nombrado `prometheus_data`, la ruta `/prometheus`, el mismo nombre de proyecto Compose y el límite de retención de 30 días. |

## Referencias oficiales

- [Prometheus: configuración de scraping](https://prometheus.io/docs/prometheus/latest/configuration/configuration/) y [versiones LTS](https://prometheus.io/download/).
- [Grafana: provisioning](https://grafana.com/docs/grafana/latest/administration/provisioning/) y [Docker](https://grafana.com/docs/grafana/latest/setup-grafana/configure-docker/).
- [Node Exporter](https://github.com/prometheus/node_exporter/tree/v1.13.1) y [cAdvisor: configuración de ejecución](https://github.com/google/cadvisor/blob/v0.61.1/docs/running.md), [métricas cAdvisor](https://github.com/google/cadvisor/blob/v0.61.1/docs/storage/prometheus.md).
- [MySQL Exporter 0.21.0](https://github.com/prometheus/mysqld_exporter/tree/v0.21.0) y [MySQL 8.4: CREATE USER](https://dev.mysql.com/doc/refman/8.4/en/create-user.html).
- [prometheus-net 8.2.1](https://github.com/prometheus-net/prometheus-net/tree/v8.2.1), [paquete ASP.NET Core](https://www.nuget.org/packages/prometheus-net.AspNetCore/8.2.1).
- [ASP.NET Core 10: middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0).
- [Redes de Docker Compose](https://docs.docker.com/compose/how-tos/networking/) y [composición de múltiples archivos](https://docs.docker.com/compose/how-tos/multiple-compose-files/merge/).
