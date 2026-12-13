CREATE TABLE productos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(255) NOT NULL UNIQUE,
    nombre TEXT NOT NULL,
    categoria TEXT NOT NULL,
    descripcion MEDIUMTEXT NULL,
    marca TEXT NULL,
    imagen MEDIUMTEXT NULL,
    precio DECIMAL(57,28) NOT NULL CHECK (precio >= 0),
    stock INT NOT NULL CHECK (stock >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/productos.sql';
