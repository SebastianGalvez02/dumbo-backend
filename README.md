# Dumbo Backend

Backend del sistema de ventas y logística de Dumbo Supermercados.

## Tecnologías

- C#
- .NET 10
- ASP.NET Core Web API con controladores
- OpenAPI

## Arquitectura

Backend monolítico organizado en capas, con frontend Next.js separado.

- Controllers: endpoints y respuestas HTTP.
- Services: lógica de negocio.
- Interfaces: contratos de servicios y dependencias.
- Models: entidades del negocio.
- DTOs: datos de entrada y salida.
- Data: acceso a datos.
- Integrations: correo y pasarela de pago.

La API incluye autenticación, usuarios, productos y correo SMTP. Si se configura
`ConnectionStrings:MySql`, verifica la conexión a MySQL al arrancar. Los
repositorios de usuarios y productos todavía almacenan sus datos en memoria.

## Desplegar backend y MySQL en Ubuntu

El repositorio incluye `Dockerfile`, `compose.vm.yaml` y `.env.example` para
publicar la API .NET 10 en Docker Hub y descargarla junto con MySQL 8.4 y
Mailpit dentro de una VM Ubuntu. Consulta [la guía de publicación y despliegue
manual](DEPLOYMENT.md) para construir y subir la imagen desde tu PC,
configurar los secretos y arrancar los contenedores. La VM solo necesita
Docker y los archivos de configuración del despliegue.

## Requisitos

- SDK de .NET 10.
- Git.

## Restaurar dependencias

Desde la raíz del repositorio:

```powershell
dotnet restore Dumbo.sln
```

## Compilar

```powershell
dotnet build Dumbo.sln
```

## Ejecutar en desarrollo

```powershell
dotnet run --project src/Dumbo.Api --launch-profile http
```

Dirección local configurada: http://localhost:5033

### Correos en desarrollo 
levantar Mailpit con:
```powershell
docker run -d --name mailpit -p 8025:8025 -p 1025:1025 axllent/mailpit
```
y ver los correos en http://localhost:8025.

```powershell
docker start mailpit   # iniciar
docker stop mailpit    # detener
docker ps              # ver si está corriendo
```

## Endpoints iniciales

- GET /openapi/v1.json: documento OpenAPI disponible en desarrollo.

## Detener la aplicación

Presionar Ctrl+C en la terminal donde se está ejecutando.

## Revisar dependencias vulnerables

```powershell
dotnet list src/Dumbo.Api/Dumbo.Api.csproj package --include-transitive --vulnerable
```
