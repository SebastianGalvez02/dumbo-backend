CREATE PROCEDURE resolver_pago(IN pedido BIGINT, IN pasarela VARCHAR(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci,
    IN referencia_externa VARCHAR(200),
    IN resultado VARCHAR(16), IN monto DECIMAL(65,28), IN divisa CHAR(3))
SQL SECURITY INVOKER
COMMENT 'dumbo/resolver_pago.sql'
BEGIN
    DECLARE estado_pedido, estado_pago VARCHAR(16);
    DECLARE intento BIGINT;
    DECLARE importe_pactado DECIMAL(65,28);
    DECLARE moneda_pactada CHAR(3);
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    START TRANSACTION;
    SELECT estado INTO estado_pedido FROM pedidos WHERE id = pedido FOR UPDATE;
    SELECT id, estado, importe, moneda INTO intento, estado_pago, importe_pactado, moneda_pactada FROM pagos
    WHERE pedido_id = pedido AND proveedor = pasarela AND referencia = BINARY referencia_externa FOR UPDATE;
    IF intento IS NULL OR resultado IS NULL OR BINARY resultado NOT IN ('Aprobado','Rechazado')
       OR monto IS NULL OR monto <> importe_pactado OR divisa IS NULL OR BINARY divisa <> moneda_pactada THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El resultado no coincide con el intento de pago';
    END IF;
    IF estado_pago <> resultado THEN
        IF estado_pago <> 'Pendiente' OR estado_pedido <> 'Pendiente' THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El pago ya tiene una resolución distinta';
        END IF;
        UPDATE pagos SET estado = resultado, resuelto_en = UTC_TIMESTAMP(6) WHERE id = intento;
        IF resultado = 'Aprobado' THEN
            UPDATE pedidos SET estado = 'Pagado', confirmado_en = UTC_TIMESTAMP(6) WHERE id = pedido;
        END IF;
    END IF;
    COMMIT;
END;
