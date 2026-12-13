CREATE TABLE articulos_reporte (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(255) NOT NULL CHECK (CHAR_LENGTH(TRIM(nombre)) > 0),
    categoria VARCHAR(255) NOT NULL CHECK (CHAR_LENGTH(TRIM(categoria)) > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/articulos_reporte.sql';
