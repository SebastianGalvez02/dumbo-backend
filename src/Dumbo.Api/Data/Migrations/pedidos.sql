CREATE TABLE pedidos (
    id BIGINT AUTO_INCREMENT PRIMARY KEY,
    usuario_id INT NOT NULL,
    clave_compra VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    estado ENUM('Pendiente', 'Pagado', 'Cancelado') NOT NULL DEFAULT 'Pendiente',
    creado_en DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    confirmado_en DATETIME(6) NULL,
    total DECIMAL(65,28) NOT NULL DEFAULT 0 CHECK (total >= 0),
    moneda CHAR(3) CHARACTER SET ascii COLLATE ascii_bin NOT NULL DEFAULT 'CLP',
    UNIQUE (usuario_id, clave_compra),
    CHECK (CHAR_LENGTH(TRIM(clave_compra)) > 0),
    CHECK ((estado = 'Pagado') = (confirmado_en IS NOT NULL)),
    INDEX ix_pedidos_ventas (estado, confirmado_en),
    FOREIGN KEY (usuario_id) REFERENCES usuarios(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/pedidos.sql';
