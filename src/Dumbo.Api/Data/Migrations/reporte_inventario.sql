CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_inventario AS
SELECT c.categoria, COUNT(DISTINCT c.clave_articulo) AS articulos, SUM(p.stock) AS stock_disponible
FROM reporte_catalogo c JOIN productos p ON p.id = c.producto_id GROUP BY c.categoria;
