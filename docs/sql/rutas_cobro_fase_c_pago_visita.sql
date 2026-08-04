-- Fase C: Registro de pago dentro de la visita (Rutas de Cobro Dinámicas)
-- Aplicar a BD existentes (schema prestamos). Idempotente.

-- 1. Pago -> AgendaGestion (visita que originó el pago)
ALTER TABLE prestamos.pagos ADD COLUMN IF NOT EXISTS agenda_gestion_id uuid;
CREATE INDEX IF NOT EXISTS ix_pagos_agenda_gestion_id ON prestamos.pagos (agenda_gestion_id);
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_pagos_agendas_gestion_agenda_gestion_id'
    ) THEN
        ALTER TABLE prestamos.pagos
            ADD CONSTRAINT fk_pagos_agendas_gestion_agenda_gestion_id
            FOREIGN KEY (agenda_gestion_id) REFERENCES prestamos.agendas_gestion (id) ON DELETE SET NULL;
    END IF;
END $$;

-- 2. AgendaGestion -> Pago (pago registrado durante la visita)
ALTER TABLE prestamos.agendas_gestion ADD COLUMN IF NOT EXISTS pago_id uuid;
CREATE INDEX IF NOT EXISTS ix_agendas_gestion_pago_id ON prestamos.agendas_gestion (pago_id);
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_agendas_gestion_pagos_pago_id'
    ) THEN
        ALTER TABLE prestamos.agendas_gestion
            ADD CONSTRAINT fk_agendas_gestion_pagos_pago_id
            FOREIGN KEY (pago_id) REFERENCES prestamos.pagos (id) ON DELETE SET NULL;
    END IF;
END $$;

-- 3. RegistroGestion -> Pago (cuando el pago se hizo en la visita)
ALTER TABLE prestamos.registros_gestion ADD COLUMN IF NOT EXISTS pago_id uuid;
CREATE INDEX IF NOT EXISTS ix_registros_gestion_pago_id ON prestamos.registros_gestion (pago_id);
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_registros_gestion_pagos_pago_id'
    ) THEN
        ALTER TABLE prestamos.registros_gestion
            ADD CONSTRAINT fk_registros_gestion_pagos_pago_id
            FOREIGN KEY (pago_id) REFERENCES prestamos.pagos (id) ON DELETE SET NULL;
    END IF;
END $$;
