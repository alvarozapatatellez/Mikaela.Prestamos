-- Reparación de consistencia: pagos anulados SIN distribución registrada (pagos_cuotas).
-- Causa: pagos registrados antes de la funcionalidad de recibos/anulación (commit 9b2de8c)
-- no guardan la distribución de cuotas, por lo que al anularse no se revirtieron las cuotas.
-- Este script reconstruye el reverso (FIFO inverso desde plan_pago_id) y recalcula saldos y estado.
-- Es idempotente: solo procesa pagos anulados sin filas en prestamos.pagos_cuotas.
-- Nota: aplicar con docker cp + psql -f para evitar problemas de encoding.

DO $$
DECLARE
    r record;
    monto_restante numeric;
    cuota_cursor record;
    v_tenant uuid;
    v_estado_pendiente uuid;
    v_estado_activo uuid;
    v_estado_mora uuid;
    v_estado_pagado uuid;
    v_estado_gestion_al_dia uuid;
    v_estado_gestion_en_mora uuid;
    v_tiene_vencidas boolean;
    v_todas_pagadas boolean;
BEGIN
    FOR r IN
        SELECT p.id AS pago_id, p.prestamo_id, p.monto_pagado, p.plan_pago_id
        FROM prestamos.pagos p
        WHERE p.anulado = true
          AND NOT EXISTS (SELECT 1 FROM prestamos.pagos_cuotas pc WHERE pc.pago_id = p.id)
    LOOP
        SELECT tenant_id INTO v_tenant FROM prestamos.prestamos WHERE id = r.prestamo_id;

        SELECT id INTO v_estado_pendiente FROM prestamos.estados_cuota
            WHERE nombre = 'Pendiente' AND tenant_id = v_tenant;
        SELECT id INTO v_estado_activo FROM prestamos.estados_prestamo
            WHERE nombre = 'Activo' AND tenant_id = v_tenant;
        SELECT id INTO v_estado_mora FROM prestamos.estados_prestamo
            WHERE nombre = 'Mora' AND tenant_id = v_tenant;
        SELECT id INTO v_estado_pagado FROM prestamos.estados_prestamo
            WHERE nombre = 'Pagado' AND tenant_id = v_tenant;
        SELECT id INTO v_estado_gestion_al_dia FROM prestamos.estados_gestion_cobranza
            WHERE nombre = 'AlDía' AND tenant_id = v_tenant;
        SELECT id INTO v_estado_gestion_en_mora FROM prestamos.estados_gestion_cobranza
            WHERE nombre = 'EnMora' AND tenant_id = v_tenant;

        monto_restante := r.monto_pagado;

        FOR cuota_cursor IN
            SELECT pp.id, pp.numero_cuota, pp.monto_cuota, pp.saldo_restante, ec.nombre AS estado
            FROM prestamos.planes_pago pp
            JOIN prestamos.estados_cuota ec ON ec.id = pp.estado_cuota_id
            WHERE pp.prestamo_id = r.prestamo_id
              AND (
                    r.plan_pago_id IS NULL
                    OR pp.numero_cuota <= (
                        SELECT pp2.numero_cuota FROM prestamos.planes_pago pp2 WHERE pp2.id = r.plan_pago_id
                    )
              )
            ORDER BY pp.numero_cuota DESC
        LOOP
            IF monto_restante <= 0.01 THEN EXIT; END IF;
            IF cuota_cursor.estado NOT IN ('Pagada', 'Parcial') THEN CONTINUE; END IF;

            monto_restante := monto_restante
                - CASE WHEN cuota_cursor.estado = 'Parcial'
                    THEN cuota_cursor.monto_cuota - COALESCE(cuota_cursor.saldo_restante, cuota_cursor.monto_cuota)
                    ELSE cuota_cursor.monto_cuota END;

            UPDATE prestamos.planes_pago
               SET estado_cuota_id = v_estado_pendiente,
                   saldo_restante = monto_cuota
             WHERE id = cuota_cursor.id;
        END LOOP;

        IF monto_restante > 0.01 THEN
            RAISE WARNING 'Pago % no reconciliado: faltan % por revertir. Revisar manualmente.',
                r.pago_id, monto_restante;
        END IF;

        SELECT
            EXISTS (SELECT 1 FROM prestamos.planes_pago pp
                    JOIN prestamos.estados_cuota ec ON ec.id = pp.estado_cuota_id
                    WHERE pp.prestamo_id = r.prestamo_id AND ec.nombre = 'Vencida'),
            NOT EXISTS (SELECT 1 FROM prestamos.planes_pago pp
                    JOIN prestamos.estados_cuota ec ON ec.id = pp.estado_cuota_id
                    WHERE pp.prestamo_id = r.prestamo_id AND ec.nombre <> 'Pagada')
        INTO v_tiene_vencidas, v_todas_pagadas;

        UPDATE prestamos.prestamos SET
            saldo_capital = COALESCE((
                SELECT SUM(pp.capital)
                FROM prestamos.planes_pago pp
                JOIN prestamos.estados_cuota ec ON ec.id = pp.estado_cuota_id
                WHERE pp.prestamo_id = r.prestamo_id AND ec.nombre <> 'Pagada'), 0),
            saldo_pendiente = COALESCE((
                SELECT SUM(CASE WHEN ec.nombre = 'Parcial'
                        THEN COALESCE(pp.saldo_restante, pp.monto_cuota)
                        ELSE pp.monto_cuota END)
                FROM prestamos.planes_pago pp
                JOIN prestamos.estados_cuota ec ON ec.id = pp.estado_cuota_id
                WHERE pp.prestamo_id = r.prestamo_id AND ec.nombre <> 'Pagada'), 0),
            estado_id = CASE
                WHEN v_todas_pagadas THEN v_estado_pagado
                WHEN v_tiene_vencidas THEN v_estado_mora
                ELSE v_estado_activo END,
            updated_at = now(),
            updated_by = 'seed-data-fix'
        WHERE id = r.prestamo_id;

        UPDATE prestamos.gestiones_cobranza SET
            estado_id = CASE WHEN v_tiene_vencidas THEN v_estado_gestion_en_mora ELSE v_estado_gestion_al_dia END,
            updated_at = now()
        WHERE prestamo_id = r.prestamo_id;

        RAISE NOTICE 'Pago % revertido correctamente.', r.pago_id;
    END LOOP;
END $$;
