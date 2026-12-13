CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_ventas_diarias AS
SELECT DATE(p.confirmado_en) AS fecha_utc, p.moneda, COUNT(*) AS pedidos, SUM(p.total) AS importe
FROM pedidos p WHERE p.estado = 'Pagado' GROUP BY DATE(p.confirmado_en), p.moneda;
