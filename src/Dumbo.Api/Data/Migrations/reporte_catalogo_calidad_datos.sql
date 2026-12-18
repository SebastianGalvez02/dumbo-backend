CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_catalogo AS
SELECT p.id AS producto_id,
       CASE WHEN a.id IS NOT NULL THEN CONCAT('art:', a.id)
            ELSE CONCAT('sku:', SHA2(CAST(JSON_ARRAY(
                LOWER(TRIM(REGEXP_REPLACE(p.categoria, '[[:space:]]+', ' '))),
                LOWER(TRIM(REGEXP_REPLACE(COALESCE(p.marca, ''), '[[:space:]]+', ' '))),
                TRIM(REGEXP_REPLACE(REGEXP_REPLACE(LOWER(REPLACE(p.nombre, ',', '.')),
                    '([0-9])[[:space:]]*(litros?|lts?|l)([[:space:]]|$)', '$1l$3'),
                    '[[:space:]]+', ' '))
            ) AS CHAR), 256)) END AS clave_articulo,
       TRIM(REGEXP_REPLACE(COALESCE(a.nombre, p.nombre), '[[:space:]]+', ' ')) AS nombre,
       LOWER(TRIM(REGEXP_REPLACE(COALESCE(a.categoria, p.categoria), '[[:space:]]+', ' '))) AS categoria
FROM productos p
LEFT JOIN equivalencias_producto e ON e.producto_id = p.id
LEFT JOIN articulos_reporte a ON a.id = e.articulo_id
WHERE p.stock >= 0 AND p.precio >= 0
  AND REGEXP_LIKE(COALESCE(a.nombre, p.nombre), '[^[:space:]]')
  AND REGEXP_LIKE(COALESCE(a.categoria, p.categoria), '[^[:space:]]');
