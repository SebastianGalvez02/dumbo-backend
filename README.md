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

Actualmente se encuentra implementada la estructura inicial de la API.
La conexión a MySQL y los módulos de negocio están pendientes.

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