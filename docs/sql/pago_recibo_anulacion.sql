-- Aplicar manualmente a bases existentes (el app usa EnsureCreated, que solo
-- crea el esquema en BD nuevas; en BD existentes aplicar este script).
-- Alternativa para BD de desarrollo: recrear con DB_RECREATION=true.

ALTER TABLE prestamos.pagos
    ADD COLUMN IF NOT EXISTS anulado BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS fecha_anulacion TIMESTAMPTZ NULL,
    ADD COLUMN IF NOT EXISTS motivo_anulacion VARCHAR(500) NULL,
    ADD COLUMN IF NOT EXISTS numero_recibo VARCHAR(50) NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS usuario_anula VARCHAR(100) NULL;

CREATE TABLE IF NOT EXISTS prestamos.pagos_cuotas (
    id UUID NOT NULL,
    pago_id UUID NOT NULL,
    plan_pago_id UUID NOT NULL,
    numero_cuota INTEGER NOT NULL,
    monto_aplicado NUMERIC(18,2) NOT NULL,
    estado_anterior VARCHAR(50) NOT NULL,
    estado_nuevo VARCHAR(50) NOT NULL,
    saldo_restante_anterior NUMERIC(18,2) NULL,
    created_at TIMESTAMPTZ NOT NULL,
    created_by TEXT NOT NULL,
    updated_at TIMESTAMPTZ NULL,
    updated_by TEXT NULL,
    is_active BOOLEAN NOT NULL,
    tenant_id UUID NOT NULL,
    CONSTRAINT pk_pagos_cuotas PRIMARY KEY (id),
    CONSTRAINT fk_pagos_cuotas_pagos_pago_id FOREIGN KEY (pago_id)
        REFERENCES prestamos.pagos (id) ON DELETE CASCADE,
    CONSTRAINT fk_pagos_cuotas_planes_pago_plan_pago_id FOREIGN KEY (plan_pago_id)
        REFERENCES prestamos.planes_pago (id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS ix_pagos_cuotas_pago_id ON prestamos.pagos_cuotas (pago_id);
CREATE INDEX IF NOT EXISTS ix_pagos_cuotas_plan_pago_id ON prestamos.pagos_cuotas (plan_pago_id);
CREATE INDEX IF NOT EXISTS ix_pagos_cuotas_tenant_id ON prestamos.pagos_cuotas (tenant_id);

-- Backfill del número de recibo para pagos existentes (basado en orden por préstamo).
WITH numerados AS (
    SELECT p.id,
           'R-' || pr.codigo || '-' ||
           ROW_NUMBER() OVER (PARTITION BY p.prestamo_id ORDER BY p.fecha_pago, p.created_at) AS num
    FROM prestamos.pagos p
    JOIN prestamos.prestamos pr ON pr.id = p.prestamo_id
)
UPDATE prestamos.pagos
SET numero_recibo = numerados.num
FROM numerados
WHERE pagos.id = numerados.id;
