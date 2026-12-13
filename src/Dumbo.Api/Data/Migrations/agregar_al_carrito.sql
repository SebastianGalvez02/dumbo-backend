CREATE PROCEDURE agregar_al_carrito(IN cliente INT, IN producto INT, IN unidades INT)
SQL SECURITY INVOKER
COMMENT 'dumbo/agregar_al_carrito.sql'
BEGIN
    DECLARE titular, carrito, disponible INT;
    DECLARE anterior INT DEFAULT 0;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    START TRANSACTION;
    SELECT id INTO titular FROM usuarios WHERE id = cliente AND rol = 'Cliente' AND habilitado FOR UPDATE;
    IF titular IS NULL OR unidades IS NULL OR unidades <= 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Cliente o cantidad inválidos';
    END IF;
    SELECT stock INTO disponible FROM productos WHERE id = producto FOR UPDATE;
    IF disponible IS NULL OR disponible = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Producto no disponible';
    END IF;
    INSERT INTO carritos (usuario_id) VALUES (cliente) ON DUPLICATE KEY UPDATE usuario_id = cliente;
    SELECT id INTO carrito FROM carritos WHERE usuario_id = cliente;
    SELECT cantidad INTO anterior FROM items_carrito WHERE carrito_id = carrito AND producto_id = producto FOR UPDATE;
    IF unidades > disponible - anterior THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La cantidad solicitada supera el stock disponible';
    END IF;
    INSERT INTO items_carrito (carrito_id, producto_id, cantidad) VALUES (carrito, producto, unidades)
    ON DUPLICATE KEY UPDATE cantidad = cantidad + unidades;
    COMMIT;
END;
