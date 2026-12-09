CREATE PROCEDURE preparar_pedido(IN cliente INT, IN clave VARCHAR(100))
SQL SECURITY INVOKER
COMMENT 'dumbo/preparar_pedido.sql'
BEGIN
    DECLARE titular, carrito, lineas INT;
    DECLARE pedido BIGINT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    START TRANSACTION;
    SELECT id INTO titular FROM usuarios WHERE id = cliente AND rol = 'Cliente' AND habilitado FOR UPDATE;
    IF titular IS NULL OR clave IS NULL OR CHAR_LENGTH(TRIM(clave)) = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Cliente o clave de compra inválidos';
    END IF;
    SELECT id INTO pedido FROM pedidos WHERE usuario_id = cliente AND clave_compra = BINARY clave FOR UPDATE;
    IF pedido IS NULL THEN
        SELECT id INTO carrito FROM carritos WHERE usuario_id = cliente FOR UPDATE;
        INSERT INTO pedidos (usuario_id, clave_compra) VALUES (cliente, clave);
        SET pedido = LAST_INSERT_ID();
        INSERT INTO detalles_pedido (pedido_id, producto_id, cantidad, precio_unitario)
        SELECT pedido, p.id, i.cantidad, p.precio FROM items_carrito i
        JOIN productos p ON p.id = i.producto_id WHERE i.carrito_id = carrito ORDER BY p.id FOR UPDATE;
        SET lineas = ROW_COUNT();
        IF lineas = 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El carrito está vacío';
        END IF;
        -- Reservar las unidades antes de salir a la pasarela evita cobrar stock ya comprometido.
        UPDATE productos p JOIN detalles_pedido d ON d.producto_id = p.id
        SET p.stock = p.stock - d.cantidad WHERE d.pedido_id = pedido AND p.stock >= d.cantidad;
        IF ROW_COUNT() <> lineas THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stock insuficiente al iniciar el pago';
        END IF;
        UPDATE pedidos SET total = (SELECT SUM(cantidad * precio_unitario) FROM detalles_pedido WHERE pedido_id = pedido)
        WHERE id = pedido;
        DELETE FROM items_carrito WHERE carrito_id = carrito;
    END IF;
    COMMIT;
    SELECT pedido AS pedido_id;
END;
