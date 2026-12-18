CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_catalogo AS
SELECT p.id AS producto_id,
       CASE WHEN a.id IS NOT NULL THEN CONCAT('art:', a.id)
            ELSE CONCAT('sku:', SHA2(CAST(JSON_ARRAY(
                LOWER(REGEXP_REPLACE(TRIM(p.categoria), '[[:space:]]+', ' ')),
                LOWER(REGEXP_REPLACE(TRIM(COALESCE(p.marca, '')), '[[:space:]]+', ' ')),
                REGEXP_REPLACE(REGEXP_REPLACE(LOWER(REPLACE(TRIM(p.nombre), ',', '.')),
                    '([0-9])[[:space:]]*(litros?|lts?|l)([[:space:]]|$)', '$1l$3'),
                    '[[:space:]]+', ' ')
            ) AS CHAR), 256)) END AS clave_articulo,
       COALESCE(TRIM(a.nombre), TRIM(p.nombre)) AS nombre,
       LOWER(REGEXP_REPLACE(TRIM(COALESCE(a.categoria, p.categoria)), '[[:space:]]+', ' ')) AS categoria
FROM productos p
LEFT JOIN equivalencias_producto e ON e.producto_id = p.id
LEFT JOIN articulos_reporte a ON a.id = e.articulo_id
WHERE p.stock >= 0 AND p.precio >= 0
  AND CHAR_LENGTH(TRIM(COALESCE(a.nombre, p.nombre))) > 0
  AND CHAR_LENGTH(TRIM(COALESCE(a.categoria, p.categoria))) > 0;
