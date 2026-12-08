ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN nethrchy integer;
 
ALTER TABLE master.meters
ADD COLUMN ofclhrchy integer;
 
 
ALTER TABLE master.meters
ADD COLUMN nethrchy integer;

ALTER  TABLE master.meters
ADD COLUMN meter_role_id smallint;
 
ALTER  TABLE master.meters
ADD COLUMN uan character varying(30); 
 
ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN meter_role_id smallint;
 
ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN service_connection_id bigint;
 
ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN uan character varying(30);
 
ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN is_active boolean DEFAULT true;
 
ALTER FOREIGN TABLE asm.meterinstallation
ADD COLUMN updated_at timestamp without time zone;
 
ALTER FOREIGN TABLE asm.hierarchy
ADD COLUMN is_active boolean DEFAULT true;
 
ALTER FOREIGN TABLE asm.hierarchy
ADD COLUMN created_at timestamp without time zone;
 
ALTER FOREIGN TABLE asm.hierarchy
ADD COLUMN updated_at timestamp without time zone;
 
 
ALTER FOREIGN TABLE asm.substation
ADD COLUMN is_active boolean DEFAULT true;
 
ALTER FOREIGN TABLE asm.substation
ADD COLUMN created_at timestamp without time zone;
 
ALTER FOREIGN TABLE asm.substation
ADD COLUMN updated_at timestamp without time zone;
 
 
ALTER FOREIGN TABLE asm.feedermaster
ADD COLUMN is_active boolean DEFAULT true;
 
ALTER FOREIGN TABLE asm.feedermaster
ADD COLUMN created_at timestamp without time zone;
 
ALTER FOREIGN TABLE asm.feedermaster
ADD COLUMN updated_at timestamp without time zone;
 
 
ALTER FOREIGN TABLE asm.dtmaster
ADD COLUMN is_active boolean DEFAULT true;
 
ALTER FOREIGN TABLE asm.dtmaster
ADD COLUMN created_at timestamp without time zone;
 
ALTER FOREIGN TABLE asm.dtmaster
ADD COLUMN updated_at timestamp without time zone;


CREATE TABLE asm.crawler_operation_types
(
    id SMALLSERIAL PRIMARY KEY,

    operation_code VARCHAR(20) UNIQUE NOT NULL,
    operation_name VARCHAR(100) NOT NULL,

    description TEXT,

    is_active BOOLEAN NOT NULL DEFAULT TRUE,

    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);


INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(1, 'INSERT', 'Insert Only', 'Inserts new records only', true, '2026-05-22 12:00:53.011');
INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(2, 'UPDATE', 'Update Only', 'Updates existing records only', true, '2026-05-22 12:00:53.011');
INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(3, 'DELETE', 'Delete Only', 'Deletes records from target', true, '2026-05-22 12:00:53.011');
INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(4, 'UPSERT', 'Insert or Update', 'Insert if not exists, otherwise update', true, '2026-05-22 12:00:53.011');
INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(5, 'FULL_SYNC', 'Full Synchronization', 'Complete refresh of target data', true, '2026-05-22 12:00:53.011');
INSERT INTO asm.crawler_operation_types
(id, operation_code, operation_name, description, is_active, created_at)
VALUES(6, 'DELTA_SYNC', 'Delta Synchronization', 'Sync only changed or incremental data', true, '2026-05-22 12:00:53.011');