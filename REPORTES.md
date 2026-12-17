# RF-008 — Reportes de ventas e inventario

Los reportes consultan la base de datos principal de MySQL mediante `ConnectionStrings:MySql`. Su acceso está reservado a administradores habilitados que hayan completado el cambio de contraseña pendiente.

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
- Cada consulta tiene un tiempo de espera de 15 segundos. Si ocurre un error al consultar la base de datos, el servicio responde HTTP 503.

Estos límites ayudan a reducir el impacto sobre la base de datos principal. El rendimiento dependerá del volumen de datos y de la carga del sistema.
