CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_ventas_productos AS
SELECT DATE(p.confirmado_en) AS fecha_utc, c.clave_articulo, MIN(c.nombre) AS nombre, p.moneda,
       SUM(d.cantidad) AS unidades, SUM(d.cantidad * d.precio_unitario) AS importe
FROM pedidos p JOIN detalles_pedido d ON d.pedido_id = p.id
JOIN reporte_catalogo c ON c.producto_id = d.producto_id
WHERE p.estado = 'Pagado'
GROUP BY DATE(p.confirmado_en), c.clave_articulo, p.moneda;
