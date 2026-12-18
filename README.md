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

La API incluye autenticación, usuarios, productos, carrito y correo SMTP.
La conexión `ConnectionStrings:MySql` es obligatoria y se verifica al aplicar
las migraciones al arrancar. Los repositorios consultan y actualizan MySQL.

## Desplegar backend y MySQL en Ubuntu

El repositorio incluye `Dockerfile`, `compose.vm.yaml` y `.env.example` para
publicar la API .NET 10 en Docker Hub y descargarla junto con MySQL 8.4 y
Mailpit dentro de una VM Ubuntu. Consulta [la guía de publicación y despliegue
manual](DEPLOYMENT.md) para construir y subir la imagen desde tu PC,
configurar los secretos y arrancar los contenedores. La VM solo necesita
Docker y los archivos de configuración del despliegue.

Para observar la API, MySQL, contenedores y VM Linux con Prometheus y Grafana,
consulta la [guía técnica de monitoreo](monitoring/README.md).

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

### Datos de prueba (seeder)

El seeder se ejecuta después de las migraciones y carga los datos directamente
en la base MySQL principal. En desarrollo está habilitado por defecto; se puede
desactivar con `Seeder__Habilitado=false`.

En una base de demostración vacía genera 17 usuarios (1 administrador, 4
trabajadores y 12 clientes), 35 productos en 5 categorías, 4 carritos con
productos y 60 pedidos (50 pagados, 5 pendientes y 5 cancelados). Los reportes
incluyen ventas de los últimos 90 días y tres grupos de productos equivalentes.
Los pedidos pendientes se pueden pagar o cancelar; los pagos históricos usan
el proveedor de prueba `Seeder`, sin consumir Mercado Pago ni enviar correos.

| Usuario | Contraseña inicial | Caso |
| --- | --- | --- |
| admin@dumbo.test | Admin1234 | Administrador |
| trabajador@dumbo.test | Trabajador123 | Trabajador |
| cliente@dumbo.test | Cliente123 | Cliente |
| cliente02@dumbo.test | Cliente123 | Cliente con carrito y pedidos |
| cliente09@dumbo.test | Cliente123 | Cliente con carrito vacío |
| deshabilitado@dumbo.test | Cliente123 | Cliente deshabilitado |
| nuevo@dumbo.test | JuanPerez | Cambio de contraseña pendiente |
| trabajador02@dumbo.test | Trabajador123 | Trabajador habilitado |
| trabajador03@dumbo.test | DiegoSilva | Cambio de contraseña pendiente |
| trabajador04@dumbo.test | Trabajador123 | Trabajador deshabilitado |
| cliente03@dumbo.test a cliente08@dumbo.test | Cliente123 | Clientes habilitados |
| cliente10@dumbo.test | Cliente123 | Cliente deshabilitado |

La carga se registra en `seed_ejecuciones` y se realiza en una transacción:
reiniciar no duplica datos ni restablece contraseñas, stock o carritos. Si ya
existen las cinco cuentas del seeder anterior, se conservan sin cambios y
los carritos y pedidos se asignan a clientes recién creados. Los códigos
`DEMO-001` a `DEMO-035` y los correos nuevos deben estar disponibles.
La réplica de reportes recibe los datos mediante la replicación de MySQL.

En la VM está deshabilitado por defecto. Solo en una base dedicada a
demostración, aislada de producción, se puede configurar
`SEEDER_HABILITADO=true` en el `.env` y recrear el contenedor del backend.
Deshabilitarlo después no elimina los datos ni las cuentas de prueba; no
deben utilizarse estas credenciales en una base con datos reales.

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

### Correos en producción (Resend)

El servicio SMTP existente usa Resend con STARTTLS en el puerto 587.
Verifica un dominio en Resend, genera una API key de envío y configura
`SMTP_REMITENTE` y `RESEND_API_KEY` en el .env de la VM. El remitente debe
pertenecer al dominio verificado. No guardes la clave en Git.

Si la VM se usa únicamente para pruebas con Mailpit, configura
`SMTP_HOST=mailpit`, `SMTP_PORT=1025`, `SMTP_USAR_SSL=false`,
`SMTP_USUARIO=`, `SMTP_REMITENTE=no-reply@dumbo.test` y deja
`RESEND_API_KEY` vacío.

El registro devuelve HTTP 201 cuando la cuenta se guarda en MySQL.
El campo `correoEnviado` indica si el servidor SMTP aceptó el mensaje.
Si el valor es false, el usuario puede solicitar un enlace mediante
`POST /api/auth/recuperar-contrasena` cuando el servicio de correo esté disponible.
La recuperación mantiene una respuesta general y el enlace vence en 30 minutos.
Un correo ya registrado devuelve HTTP 409. Si la dirección es incorrecta,
un administrador habilitado debe corregirla mediante `PUT /api/clientes/{id}`
tras verificar la identidad del cliente. Después se puede solicitar la recuperación
con el correo corregido.

## Endpoints iniciales

- GET /openapi/v1.json: documento OpenAPI disponible en desarrollo.

## Mercado Pago Checkout Pro con Orders en modo prueba

Para abrir Checkout Pro desde el carrito, basta con el Access Token de **Prueba** de la aplicación de Mercado Pago. Para confirmar el pago automáticamente en Dumbo, registra la URL HTTPS pública de la API con la ruta `/api/webhooks/mercadopago` en **Configuración de webhooks**, selecciona **Order (Mercado Pago)** y guarda para obtener la firma secreta.

Configura ambos valores en el backend. En desarrollo puedes usar User Secrets desde la raíz del repositorio.

```powershell
dotnet user-secrets set "MercadoPago:AccessTokenPrueba" "<access token de Prueba>" --project src/Dumbo.Api
dotnet user-secrets set "MercadoPago:FirmaWebhook" "<firma secreta>" --project src/Dumbo.Api
```

En la VM, define `MERCADO_PAGO_ACCESS_TOKEN_PRUEBA` en el archivo `.env` usado por Compose. Para habilitar el webhook, añade `MERCADO_PAGO_FIRMA_WEBHOOK` al mismo archivo. Mercado Pago emite credenciales de prueba con prefijo `APP_USR`. Copia el token desde la pestaña **Prueba**. La API solo entrega URLs y concilia IDs de órdenes del sandbox chileno.

1. Inicia sesión como cliente y agrega productos al carrito con `POST /api/carrito`.
2. Envía `POST /api/pedidos` con `{"claveCompra":"63d31a85-a86d-4af0-b755-7a274e826fc9"}` usando un UUID nuevo por compra y reutilizándolo al reenviar la misma solicitud. En MySQL se guardan los precios, se reservan las unidades y se vacía el carrito.
3. Envía `POST /api/pedidos/{id}/pago` con el mismo JWT y abre el campo `pago.checkoutUrl` en incógnito. Usa la tarjeta de prueba del panel con titular `APRO` para aprobación o `OTHE` para rechazo.
4. Consulta `GET /api/pedidos/{id}`. El webhook valida su firma y consulta la orden en Mercado Pago antes de registrar el estado. Con `processed/accredited` y el importe esperado, la API devuelve el pedido `Pagado` y el pago `Aprobado`.
5. Tras un rechazo o expiración, `POST /api/pedidos/{id}/pago` permite iniciar otro intento. `POST /api/pedidos/{id}/cancelacion` devuelve las unidades al stock cuando el pedido está pendiente y no hay un pago pendiente de conciliación.

Los endpoints de pedidos requieren JWT de cliente y verifican la propiedad del pedido. El webhook usa la firma de Mercado Pago. Para esta etapa, la confirmación cubre aprobación, rechazo, cancelación y expiración de la orden remota.

[Guía de Checkout Pro con Orders](https://www.mercadopago.cl/developers/es/docs/checkout-pro-orders/overview) · [Prueba con tarjetas](https://www.mercadopago.cl/developers/es/docs/checkout-pro-orders/integration-test/test-purchase-with-card)

## Detener la aplicación

Presionar Ctrl+C en la terminal donde se está ejecutando.

## Revisar dependencias vulnerables

```powershell
dotnet list src/Dumbo.Api/Dumbo.Api.csproj package --include-transitive --vulnerable
```
