START TRANSACTION;
ALTER TABLE prestamos.solicitudes_documentos ADD object_key text;

ALTER TABLE prestamos.solicitudes_documentos ADD public_url text;

ALTER TABLE prestamos.solicitudes_credito ADD firma_object_key text;

ALTER TABLE prestamos.solicitudes_credito ADD firma_url text;

ALTER TABLE prestamos.registros_gestion ADD evidencia_object_key text;

ALTER TABLE prestamos.registros_gestion ADD evidencia_url text;

ALTER TABLE prestamos.registros_gestion ADD firma_object_key text;

ALTER TABLE prestamos.registros_gestion ADD firma_url text;

ALTER TABLE prestamos.pagos ADD evidencia_object_key text;

ALTER TABLE prestamos.firmas_digitales ADD imagen_object_key text;

ALTER TABLE prestamos.firmas_digitales ADD imagen_url text;

ALTER TABLE prestamos.agendas_gestion ADD evidencia_object_key text;

ALTER TABLE prestamos.agendas_gestion ADD evidencia_url text;

ALTER TABLE prestamos.agendas_gestion ADD firma_object_key text;

ALTER TABLE prestamos.agendas_gestion ADD firma_url text;

INSERT INTO prestamos."__EFMigrationsHistory" (migration_id, product_version)
VALUES ('20260922002520_AddGarageFileStorageColumns', '10.0.4');

COMMIT;

