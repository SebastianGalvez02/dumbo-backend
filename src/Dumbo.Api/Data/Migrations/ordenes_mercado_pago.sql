
CREATE TABLE ordenes_mercado_pago (
    pago_id BIGINT PRIMARY KEY,
    solicitud MEDIUMTEXT NOT NULL,
    orden_id VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin NULL UNIQUE,
    checkout_url TEXT NULL,
    FOREIGN KEY (pago_id) REFERENCES pagos(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci
COMMENT='dumbo/ordenes_mercado_pago.sql';
