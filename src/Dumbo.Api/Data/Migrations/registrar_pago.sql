CREATE PROCEDURE registrar_pago(IN pedido BIGINT, IN pasarela VARCHAR(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci,
    IN referencia_externa VARCHAR(200))
SQL SECURITY INVOKER
COMMENT 'dumbo/registrar_pago.sql'
BEGIN
    DECLARE estado_pedido VARCHAR(16);
    DECLARE intento, titular BIGINT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    START TRANSACTION;
    SELECT estado INTO estado_pedido FROM pedidos WHERE id = pedido FOR UPDATE;
    SELECT id, pedido_id INTO intento, titular FROM pagos
    WHERE proveedor = pasarela AND referencia = BINARY referencia_externa FOR UPDATE;
    IF intento IS NOT NULL AND titular <> pedido THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La referencia de pago pertenece a otro pedido';
    END IF;
    IF intento IS NULL THEN
        IF estado_pedido IS NULL OR estado_pedido <> 'Pendiente' THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El pedido no admite otro pago';
        END IF;
        INSERT INTO pagos (pedido_id, proveedor, referencia, importe, moneda)
        SELECT id, pasarela, referencia_externa, total, moneda FROM pedidos WHERE id = pedido;
        SET intento = LAST_INSERT_ID();
    END IF;
    COMMIT;
    SELECT intento AS pago_id;
END;
