CREATE OR REPLACE SQL SECURITY INVOKER VIEW reporte_catalogo AS
SELECT p.id AS producto_id,
       CASE WHEN a.id IS NOT NULL THEN CONCAT('art:', a.id)
            ELSE CONCAT('sku:', SHA2(CAST(JSON_ARRAY(
                LOWER(TRIM(p.categoria)), LOWER(TRIM(COALESCE(p.marca, ''))),
                REGEXP_REPLACE(REGEXP_REPLACE(LOWER(REPLACE(TRIM(p.nombre), ',', '.')),
                    '([0-9])[[:space:]]*(litros?|lts?|l)([[:space:]]|$)', '$1l$3'),
                    '[[:space:]]+', ' ')
            ) AS CHAR), 256)) END AS clave_articulo,
       COALESCE(a.nombre, TRIM(p.nombre)) AS nombre,
       COALESCE(a.categoria, TRIM(p.categoria)) AS categoria
FROM productos p
LEFT JOIN equivalencias_producto e ON e.producto_id = p.id
LEFT JOIN articulos_reporte a ON a.id = e.articulo_id
WHERE a.id IS NOT NULL OR (CHAR_LENGTH(TRIM(p.nombre)) > 0 AND CHAR_LENGTH(TRIM(p.categoria)) > 0);
