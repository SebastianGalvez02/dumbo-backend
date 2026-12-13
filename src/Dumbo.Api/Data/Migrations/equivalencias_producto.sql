CREATE TABLE equivalencias_producto (
    producto_id INT PRIMARY KEY,
    articulo_id INT NOT NULL,
    FOREIGN KEY (producto_id) REFERENCES productos(id),
    FOREIGN KEY (articulo_id) REFERENCES articulos_reporte(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/equivalencias_producto.sql';
