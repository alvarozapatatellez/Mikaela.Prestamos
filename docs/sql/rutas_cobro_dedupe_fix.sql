-- Fix de duplicación de agendas en GenerarAsync (Fase B rutas de cobro).
--
-- Problema: el generador copiaba las agendas "PrimeraVisita" sueltas
-- (RutaVisitaId NULL) en cada ruta nueva en lugar de vincularlas, y la
-- misma gestión podía aparecer dos veces en una ruta (Cobro + PrimeraVisita),
-- violando la regla "una ruta no puede tener clientes duplicados".
--
-- El fix de código (GeneradorRutasCobroService) ya vincula la agenda original
-- en vez de copiarla y deduplica por gestión dentro de cada ruta. Este script
-- corrige los datos existentes:
--  1) Elimina las agendas duplicadas dentro de cada ruta, conservando UNA
--     por gestión (la creada primero). Las agendas sueltas originales
--     (RutaVisitaId NULL) quedan pendientes y serán vinculadas por el
--     generador en la siguiente ejecución.
--  2) Elimina las rutas automáticas que quedaron vacías tras el dedup.

BEGIN;

-- 1) Deduplicar por gestión dentro de cada ruta (conserva la agenda más antigua).
DELETE FROM prestamos.agendas_gestion a
USING prestamos.agendas_gestion b
WHERE a.id <> b.id
  AND a.ruta_visita_id IS NOT NULL
  AND a.ruta_visita_id = b.ruta_visita_id
  AND a.gestion_cobranza_id = b.gestion_cobranza_id
  AND (a.created_at > b.created_at
       OR (a.created_at = b.created_at AND a.id > b.id))
  AND a.is_active = true
  AND b.is_active = true;

-- 2) Eliminar rutas automáticas vacías (sin visitas) generadas por el bug.
DELETE FROM prestamos.rutas_visita r
WHERE r.es_ruta_cobro_automatica = true
  AND NOT EXISTS (
      SELECT 1
      FROM prestamos.agendas_gestion a
      WHERE a.ruta_visita_id = r.id
        AND a.is_active = true
  );

COMMIT;

-- Verificación: no debería quedar ninguna gestión repetida dentro de una ruta.
-- SELECT ruta_visita_id, gestion_cobranza_id, count(*)
-- FROM prestamos.agendas_gestion
-- WHERE ruta_visita_id IS NOT NULL
-- GROUP BY ruta_visita_id, gestion_cobranza_id
-- HAVING count(*) > 1;
