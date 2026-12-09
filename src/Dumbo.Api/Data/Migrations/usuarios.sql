CREATE TABLE usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombres TEXT NOT NULL,
    apellidos TEXT NOT NULL,
    telefono VARCHAR(32) NOT NULL,
    correo VARCHAR(254) NOT NULL UNIQUE,
    contrasena_hash VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    rol ENUM('Cliente', 'Trabajador', 'Administrador') NOT NULL,
    habilitado BOOLEAN NOT NULL DEFAULT TRUE,
    debe_cambiar_contrasena BOOLEAN NOT NULL DEFAULT TRUE,
    fecha_creacion DATETIME(6) NOT NULL,
    token_recuperacion_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NULL,
    token_recuperacion_expira DATETIME(6) NULL,
    CHECK ((token_recuperacion_hash IS NULL) = (token_recuperacion_expira IS NULL)),
    INDEX ix_usuarios_rol (rol)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_as_ci COMMENT='dumbo/usuarios.sql';
