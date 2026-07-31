-- Revertir el pago de prueba R000001 (registrado con el bug del saldo) para
-- volver el prestamo PRES000001 a su estado previo y poder re-registrar.
-- Uso: docker cp docs/sql/pago_revert_registro_test.sql merakodesoft-auth-db:/tmp/ &&
--      docker exec merakodesoft-auth-db psql -U postgres -d PrestamosDb -v ON_ERROR_STOP=1 -f /tmp/pago_revert_registro_test.sql

BEGIN;

-- 1. Revertir cuota 1 a Pendiente con su saldo restante
UPDATE prestamos.planes_pago
SET estado_cuota_id = (SELECT id FROM prestamos.estados_cuota WHERE tenant_id = 'a2425be4-3419-450a-aa82-2056ebe0cab7' AND nombre = 'Pendiente'),
    saldo_restante = 275.33
WHERE id = '4e5155f0-5f87-4953-a37e-d67c87c138d0';

-- 2. Eliminar la distribucion de cuotas del pago
DELETE FROM prestamos.pagos_cuotas WHERE pago_id = '43714f81-d086-434c-9cf9-3b189f0ae386';

-- 3. Eliminar el pago R000001
DELETE FROM prestamos.pagos WHERE id = '43714f81-d086-434c-9cf9-3b189f0ae386';

-- 4. Restaurar saldos y estado del prestamo
UPDATE prestamos.prestamos
SET saldo_pendiente = 8259.90,
    saldo_capital = 6999.90,
    estado_id = (SELECT id FROM prestamos.estados_prestamo WHERE tenant_id = 'a2425be4-3419-450a-aa82-2056ebe0cab7' AND nombre = 'Activo')
WHERE id = '919dde79-4184-4c1a-aee5-84b6ac716da8';

-- 5. Reiniciar el consecutivo de recibos para reusar R000001
UPDATE prestamos.consecutivos
SET valor_actual = 0
WHERE tenant_id = 'a2425be4-3419-450a-aa82-2056ebe0cab7' AND entidad = 'Recibo';

COMMIT;
