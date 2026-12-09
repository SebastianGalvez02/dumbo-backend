CREATE TABLE pagos (
    id BIGINT AUTO_INCREMENT PRIMARY KEY,
    pedido_id BIGINT NOT NULL,
    proveedor VARCHAR(64) NOT NULL,
    referencia VARCHAR(200) COLLATE utf8mb4_bin NOT NULL,
    importe DECIMAL(65,28) NOT NULL CHECK (importe >= 0),
    moneda CHAR(3) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    estado ENUM('Pendiente', 'Aprobado', 'Rechazado') NOT NULL DEFAULT 'Pendiente',
    creado_en DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    resuelto_en DATETIME(6) NULL,
    pedido_activo BIGINT GENERATED ALWAYS AS
        (IF(estado IN ('Pendiente', 'Aprobado'), pedido_id, NULL)) STORED,
    UNIQUE (proveedor, referencia),
    UNIQUE (pedido_activo),
    CHECK (CHAR_LENGTH(TRIM(proveedor)) > 0 AND CHAR_LENGTH(TRIM(referencia)) > 0),
    CHECK ((estado = 'Pendiente') = (resuelto_en IS NULL)),
    FOREIGN KEY (pedido_id) REFERENCES pedidos(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/pagos.sql';
