-- Remove the incremental-load test data created in staging on 2026-11-10.
--
-- Test loans: TEST-CARGA-0001 and TEST-CARGA-0002.
-- Test client: PRUEBA CARGA UNO, document 99999999-0001.
-- The validate-only file used document 99999999-0002 and wrote nothing.
--
-- Usage (staging tenant database):
--   docker cp docs/sql/limpiar-carga-prueba-staging.sql global-postgres-postgis:/tmp/ &&
--   docker exec -i global-postgres-postgis psql -U postgres -d prestamos_prestamosmikaela -v ON_ERROR_STOP=1 -f /tmp/limpiar-carga-prueba-staging.sql
--
-- This script only matches the test codes and the test document, so it does not
-- touch real data. The receipt consecutivo is not reset on purpose: gaps are
-- harmless and other rows may already exist.

BEGIN;

-- Preview: 2 loans, 17 cuotas, 11 pagos expected.
SELECT p.id, p.codigo, p.cliente_id, p.saldo_pendiente
FROM prestamos.prestamos p
WHERE p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002')
ORDER BY p.codigo;

-- Dependents that would block the delete if they existed (the import does not
-- create them, but this keeps the script safe on any database).
DELETE FROM prestamos.registros_gestion rg
WHERE rg.pago_id IN (
        SELECT pg.id FROM prestamos.pagos pg
        JOIN prestamos.prestamos p ON p.id = pg.prestamo_id
        WHERE p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002'))
   OR rg.gestion_cobranza_id IN (
        SELECT gc.id FROM prestamos.gestiones_cobranza gc
        JOIN prestamos.prestamos p ON p.id = gc.prestamo_id
        WHERE p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002'));

DELETE FROM prestamos.agendas_gestion ag
WHERE ag.pago_id IN (
        SELECT pg.id FROM prestamos.pagos pg
        JOIN prestamos.prestamos p ON p.id = pg.prestamo_id
        WHERE p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002'))
   OR ag.gestion_cobranza_id IN (
        SELECT gc.id FROM prestamos.gestiones_cobranza gc
        JOIN prestamos.prestamos p ON p.id = gc.prestamo_id
        WHERE p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002'));

DELETE FROM prestamos.pagos_cuotas pc
USING prestamos.pagos pg, prestamos.prestamos p
WHERE pc.pago_id = pg.id
  AND pg.prestamo_id = p.id
  AND p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002');

DELETE FROM prestamos.pagos pg
USING prestamos.prestamos p
WHERE pg.prestamo_id = p.id
  AND p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002');

DELETE FROM prestamos.planes_pago pp
USING prestamos.prestamos p
WHERE pp.prestamo_id = p.id
  AND p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002');

DELETE FROM prestamos.gestiones_cobranza gc
USING prestamos.prestamos p
WHERE gc.prestamo_id = p.id
  AND p.codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002');

DELETE FROM prestamos.prestamos
WHERE codigo IN ('TEST-CARGA-0001', 'TEST-CARGA-0002');

-- Remove the test client only when no other loan references it.
DELETE FROM prestamos.clientes c
WHERE c.numero_documento IN ('99999999-0001', '99999999-0002')
  AND NOT EXISTS (SELECT 1 FROM prestamos.prestamos p WHERE p.cliente_id = c.id);

COMMIT;

-- Expected: both counters at 0.
SELECT COUNT(*) AS prestamos_test FROM prestamos.prestamos WHERE codigo LIKE 'TEST-CARGA-%';
SELECT COUNT(*) AS clientes_test FROM prestamos.clientes WHERE numero_documento LIKE '99999999-%';
