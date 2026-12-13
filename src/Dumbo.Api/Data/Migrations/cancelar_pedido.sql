CREATE PROCEDURE cancelar_pedido(IN pedido BIGINT)
SQL SECURITY INVOKER
COMMENT 'dumbo/cancelar_pedido.sql'
BEGIN
    DECLARE situacion VARCHAR(16);
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    START TRANSACTION;
    SELECT estado INTO situacion FROM pedidos WHERE id = pedido FOR UPDATE;
    IF situacion IS NULL OR situacion = 'Pagado' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El pedido no admite cancelación';
    END IF;
    IF situacion = 'Pendiente' THEN
        IF EXISTS (SELECT 1 FROM pagos WHERE pedido_id = pedido AND estado <> 'Rechazado') THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Hay un pago pendiente de conciliación';
        END IF;
        UPDATE productos p JOIN detalles_pedido d ON d.producto_id = p.id
        SET p.stock = p.stock + d.cantidad WHERE d.pedido_id = pedido;
        UPDATE pedidos SET estado = 'Cancelado' WHERE id = pedido;
    END IF;
    COMMIT;
END;
