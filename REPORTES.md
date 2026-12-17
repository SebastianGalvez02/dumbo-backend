# RF-008 · Reportes de ventas e inventario

Los reportes usan la conexión principal de MySQL (`ConnectionStrings:MySql`). Solo pueden consultarlos administradores habilitados. Cada consulta tiene un tiempo de espera de 15 segundos.

| Ruta GET | Ajuste aplicado |
| --- | --- |
| `/api/reportes/ventas` | MySQL agrupa los pedidos pagados por día UTC y moneda. |
| `/api/reportes/productos-mas-vendidos` | MySQL consolida productos equivalentes y devuelve hasta 10 resultados ordenados por unidades vendidas. |
| `/api/reportes/inventario` | MySQL devuelve el total de artículos distintos y el stock por categoría. |

Los dos reportes de ventas consultan los últimos 30 días UTC por defecto. Los parámetros `desde` y `hasta` usan el formato `yyyy-MM-dd` y el intervalo incluye ambas fechas. Los rangos inválidos o de más de 90 días devuelven HTTP 400.
