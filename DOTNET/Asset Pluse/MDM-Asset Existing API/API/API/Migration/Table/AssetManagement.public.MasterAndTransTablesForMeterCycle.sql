CREATE SEQUENCE IF NOT EXISTS public.connection_change_reason_master_id_seq
    INCREMENT 1
    START 1
    MINVALUE 1
    MAXVALUE 32767
    CACHE 1;

CREATE SEQUENCE IF NOT EXISTS public.meter_installation_history_history_id_seq
    INCREMENT 1
    START 1
    MINVALUE 1
    MAXVALUE 9223372036854775807
    CACHE 1;


CREATE TABLE IF NOT EXISTS public.connection_change_reason_master
(
    id smallint NOT NULL DEFAULT nextval('connection_change_reason_master_id_seq'::regclass),
    reason_code character varying(20) COLLATE pg_catalog."default" NOT NULL,
    reason_name character varying(100) COLLATE pg_catalog."default" NOT NULL,
    description character varying(200) COLLATE pg_catalog."default",
    is_active boolean DEFAULT true,
    created_at timestamp without time zone DEFAULT now(),
    CONSTRAINT connection_change_reason_master_pkey PRIMARY KEY (id),
    CONSTRAINT connection_change_reason_master_reason_code_key UNIQUE (reason_code)
);


CREATE TABLE IF NOT EXISTS public.connection_type_master
(
    connection_type_id smallint NOT NULL,
    connection_type_name character varying(50) COLLATE pg_catalog."default" NOT NULL,
    description character varying(200) COLLATE pg_catalog."default",
    CONSTRAINT connection_type_master_pkey PRIMARY KEY (connection_type_id)
);

CREATE TABLE IF NOT EXISTS public.installation_type_master
(
    id smallint NOT NULL,
    installation_type_name character varying(50) COLLATE pg_catalog."default" NOT NULL,
    device_category character varying(20) COLLATE pg_catalog."default" NOT NULL,
    description character varying(200) COLLATE pg_catalog."default",
    is_active boolean DEFAULT true,
    created_at timestamp without time zone DEFAULT now(),
    CONSTRAINT installation_type_master_pkey PRIMARY KEY (id)
);




INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(1, 'Main', 'Primary consumer connection');
INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(2, 'Solar', 'Solar generation connection');
INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(3, 'Check', 'Check meter');
INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(4, 'Temporary', 'Temporary connection');
INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(5, 'Net Meter', 'Net metering');
INSERT INTO public.connection_type_master
(connection_type_id, connection_type_name, description)
VALUES(6, 'NetBill', 'Net Bill Meter');


CREATE TABLE IF NOT EXISTS public.lifecycle_source_master
(
    lifecycle_source_id smallint NOT NULL,
    source_code character varying(20) COLLATE pg_catalog."default" NOT NULL,
    source_name character varying(50) COLLATE pg_catalog."default" NOT NULL,
    description character varying(100) COLLATE pg_catalog."default",
    CONSTRAINT lifecycle_source_master_pkey PRIMARY KEY (lifecycle_source_id),
    CONSTRAINT lifecycle_source_master_source_code_key UNIQUE (source_code)
);

CREATE TABLE IF NOT EXISTS public.meter_role_master
(
    meter_role_id smallint NOT NULL,
    role_name character varying(50) COLLATE pg_catalog."default",
    role_code character varying(20) COLLATE pg_catalog."default",
    description character varying(80) COLLATE pg_catalog."default",
    CONSTRAINT meter_role_master_pkey PRIMARY KEY (meter_role_id),
    CONSTRAINT meter_role_master_description_key UNIQUE (description),
    CONSTRAINT meter_role_master_role_code_key UNIQUE (role_code)
);




INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(1, 'Consumer Meter', 'MAIN', 'Primary consumer meter used for billing');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(2, 'Check Meter', 'CHECK', 'Parallel meter used for verification');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(3, 'Feeder Meter', 'FEEDER', 'Meter installed at feeder level');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(4, 'DT Meter', 'DT', 'Distribution transformer meter');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(5, 'Solar Meter', 'SOLAR', 'Meter used for solar generation/net metering');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(6, 'Pole Monitoring Meter', 'MONITORING', 'Meter used for pole monitoring');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES(7, 'Boundary Meter', 'BOUNDARY', 'Meter installed at utility boundary/interconnection point');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES
(8, 'Pole Meter', 'POLE', 'Meter installed on poles for monitoring and energy measurement');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES
(9, 'Sub Meter', 'SUB', 'Meter installed downstream of a main meter for sub-consumption measurement');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES
(10, 'System Meter', 'SYS', 'Meter installed downstream of a main meter for system-consumption measurement');
INSERT INTO public.meter_role_master
(meter_role_id, role_name, role_code, description)
VALUES
(11, 'Generation Meter', 'GENERATION', 'Meter used to measure electricity generation from a source or plant');




CREATE TABLE IF NOT EXISTS public.operation_type_master
(
    operation_type_id smallint NOT NULL,
    operation_name character varying(50) COLLATE pg_catalog."default",
    CONSTRAINT operation_type_master_pkey PRIMARY KEY (operation_type_id)
);




INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(1, 'INSTALLATION');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(2, 'REMOVAL');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(3, 'REINSTALLATION');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(4, 'REPLACEMENT');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(5, 'LOAD_EXTENSION');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(6, 'LOAD_REDUCTION');
INSERT INTO public.operation_type_master
(operation_type_id, operation_name)
VALUES(7, 'PD_MOVEOUT');




CREATE TABLE IF NOT EXISTS public.connection_status_master
(
    connection_status_id smallint NOT NULL,
    status_name character varying(50) COLLATE pg_catalog."default" NOT NULL,
    description character varying(100) COLLATE pg_catalog."default",
    is_active boolean DEFAULT true,
    CONSTRAINT connection_status_master_pkey PRIMARY KEY (connection_status_id)
);





INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(1, 'Active', 'Connection is active and supplying electricity', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(2, 'Temporary Disconnection', 'Connection temporarily disconnected', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(3, 'Permanent Disconnection', 'Connection permanently disconnected', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(4, 'Suspended', 'Connection suspended due to non-payment or violation', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(5, 'Pending', 'Connection created but not yet activated', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(6, 'Disconnected', 'Disconnected by utility', true);
INSERT INTO public.connection_status_master
(connection_status_id, status_name, description, is_active)
VALUES(7, 'Closed', 'Connection permanently closed', true);



CREATE SEQUENCE IF NOT EXISTS public.service_connection_service_connection_id_seq
INCREMENT 1
START 1
MINVALUE 1
MAXVALUE 9223372036854775807
CACHE 1;


CREATE TABLE IF NOT EXISTS public.service_connection
(
    service_connection_id bigint NOT NULL DEFAULT nextval('service_connection_service_connection_id_seq'::regclass),
    consumer_no character varying(20) COLLATE pg_catalog."default",
    uan character varying(100) COLLATE pg_catalog."default" NOT NULL,
    connection_type_id smallint,
    created_on timestamp without time zone DEFAULT now(),
    connection_status smallint,
    connection_change_reason_id smallint,
    CONSTRAINT service_connection_pkey PRIMARY KEY (service_connection_id),
    CONSTRAINT service_connection_uan_key UNIQUE (uan),
    CONSTRAINT service_connection_connection_change_reason_id_fkey FOREIGN KEY (connection_change_reason_id)
        REFERENCES public.connection_change_reason_master (id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT service_connection_connection_status_fkey FOREIGN KEY (connection_status)
        REFERENCES public.connection_status_master (connection_status_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT service_connection_connection_type_id_fkey FOREIGN KEY (connection_type_id)
        REFERENCES public.connection_type_master (connection_type_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION
);

ALTER TABLE public.service_connection
ADD COLUMN updated_at TIMESTAMP null;

ALTER TABLE public.meterinstallation
ADD COLUMN meter_role_id SMALLINT references meter_role_master(meter_role_id);

ALTER TABLE public.meterinstallation
add column service_connection_id bigint references service_connection(service_connection_id);

ALTER TABLE public.meterinstallation
add column uan VARCHAR(100) UNIQUE;

UPDATE public.meterinstallation set meter_role_id = 1 where meter_role_id is null;

UPDATE public.meterinstallation set uan = consumno || '-1' where uan is null;

--WITH cte AS (
--    SELECT id,
--           consumno || '-' ||
--           ROW_NUMBER() OVER (
--               PARTITION BY consumno
--               ORDER BY id
--           ) AS new_uan
--    FROM public.meterinstallation
--    WHERE uan IS NULL
--)
--UPDATE public.meterinstallation mi
--SET uan = cte.new_uan
--FROM cte
--WHERE mi.id = cte.id;


CREATE TABLE IF NOT EXISTS public.meter_installation_history
(
    history_id bigint NOT NULL DEFAULT nextval('meter_installation_history_history_id_seq'::regclass),
    uan character varying(100) COLLATE pg_catalog."default" NOT NULL,
    mtrno character varying(50) COLLATE pg_catalog."default",
    meter_make character varying(50) COLLATE pg_catalog."default",
    meter_type character varying(50) COLLATE pg_catalog."default",
    mf character varying(50) COLLATE pg_catalog."default",
    ct_ratio character varying(20) COLLATE pg_catalog."default",
    pt_ratio character varying(20) COLLATE pg_catalog."default",
    meter_role_id smallint,
    installation_type_id smallint,
    connection_status_id smallint,
    operation_type_id smallint,
    old_meter_serial_number character varying(50) COLLATE pg_catalog."default",
    remarks text COLLATE pg_catalog."default",
    created_by integer,
    created_on timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    connection_change_reason_id smallint,
    lifecycle_source_id smallint,
    CONSTRAINT meter_installation_history_pkey PRIMARY KEY (history_id),
    CONSTRAINT meter_installation_history_connection_change_reason_id_fkey FOREIGN KEY (connection_change_reason_id)
        REFERENCES public.connection_change_reason_master (id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT meter_installation_history_connection_status_id_fkey FOREIGN KEY (connection_status_id)
        REFERENCES public.connection_status_master (connection_status_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT meter_installation_history_installation_type_id_fkey FOREIGN KEY (installation_type_id)
        REFERENCES public.installation_type_master (id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT meter_installation_history_lifecycle_source_id_fkey FOREIGN KEY (lifecycle_source_id)
        REFERENCES public.lifecycle_source_master (lifecycle_source_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT meter_installation_history_meter_role_id_fkey FOREIGN KEY (meter_role_id)
        REFERENCES public.meter_role_master (meter_role_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION,
    CONSTRAINT meter_installation_history_operation_type_id_fkey FOREIGN KEY (operation_type_id)
        REFERENCES public.operation_type_master (operation_type_id) MATCH SIMPLE
        ON UPDATE NO ACTION
        ON DELETE NO ACTION
);

ALTER TABLE meter_installation_history ALTER COLUMN uan DROP NOT NULL;
 
ALTER TABLE service_connection ALTER COLUMN uan DROP NOT NULL;

INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(1, 'QACF', 'Quality Check Failed', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(2, 'MTFR', 'Meter Firmware Upgrade Required', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(3, 'MERR', 'Meter Error / Calibration Fault (RTC Drift)', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(4, 'COMF', 'Communication Failure', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(5, 'RPLN', 'Repetitive Billing Anomalies', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(6, 'MTDM', 'Physical Damage', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(7, 'TCRQ', 'Tariff Category Reclassification', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(8, 'NCOM', 'Not Communicating After Installation', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(9, 'MTMP', 'Meter Tamper', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(10, 'LDCG', 'Meter Replacement due to Load Change', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(11, 'THEFT', 'Theft Suspected / Confirmed', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(12, 'MTBR', 'Meter Terminal Burnt', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(13, 'MHOL', 'Meter Hole', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(14, 'MDOT', 'Meter Display out', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(15, 'MBRN', 'Meter Burnt', NULL, true, '2026-04-17 12:53:06.763');
INSERT INTO public.connection_change_reason_master
(id, reason_code, reason_name, description, is_active, created_at)
VALUES(16, 'PDIS', 'Permanent Disconnection', NULL, true, '2026-04-17 12:53:06.763');


----meter_condition_master----------
ALTER TABLE meter
ADD COLUMN meter_condition_id SMALLINT DEFAULT 1;

CREATE TABLE meter_condition_master (
    id SMALLINT PRIMARY KEY,
    condition_code VARCHAR(30),
    description TEXT
);
INSERT INTO meter_condition_master (id, condition_code, description)
VALUES
(1, 'NEW', 'Brand new meter, first time in inventory, never used'),

(2, 'ACTIVE', 'Meter currently installed and in use at consumer location'),

(3, 'REMOVED', 'Meter removed from consumer but not yet inspected'),

(4, 'UNDER_INSPECTION', 'Meter is under testing or validation process'),

(5, 'REUSABLE', 'Meter inspected and approved for reuse'),

(6, 'FAULTY', 'Meter found defective and not suitable for reuse'),

(7, 'RESERVED', 'Meter reserved for installation but not yet installed'),

(8, 'SCRAPPED', 'Meter permanently discarded and not usable');

| Code             | Use Case                   |
| ---------------- | -------------------------- |
| NEW              | First-time inventory entry |
| ACTIVE           | Installed meter            |
| REMOVED          | Just removed (PD/LE/LR)    |
| UNDER_INSPECTION | Testing phase              |
| REUSABLE         | OK for reuse               |
| FAULTY           | Not usable                 |
| RESERVED         | Allocated for install      |
| SCRAPPED         | Permanently discarded      |

| Scenario               | meter_condition |
| ---------------------- | --------------- |
| First-time stock entry | NEW             |
| Installed first time   | ACTIVE          |
| Removed                | REMOVED         |
| Checked OK             | REUSABLE        |
| Faulty                 | FAULTY          |

| Step            | status    | meter_condition |
| --------------- | --------- | --------------- |
| First entry     | INVENTORY | NEW             |
| Installed       | INSTALLED | ACTIVE          |
| Removed         | INVENTORY | REMOVED         |
| API says OK     | INVENTORY | REUSABLE        |
| Installed again | INSTALLED | ACTIVE          |


--please check for the possible reasons as
--INSERT INTO connection_change_reason_master
--
--(reason_code, reason_name, description)
--
--VALUES
-- 
---- Permanent Disconnection (PD)
--
--('PD01','Permanent Disconnection - Consumer Request','Consumer requested permanent disconnection'),
--
--('PD02','Permanent Disconnection - Non Payment','Disconnected due to non payment'),
--
--('PD03','Permanent Disconnection - Premises Demolished','Property demolished'),
--
--('PD04','Permanent Disconnection - Safety Issue','Disconnection due to safety concerns'),
--
--('PD05','Permanent Disconnection - Illegal Connection','Illegal connection detected'),
-- 
---- Temporary Disconnection (TD)
--
--('TD01','Temporary Disconnection - Consumer Request','Consumer requested temporary disconnection'),
--
--('TD02','Temporary Disconnection - Non Payment','Temporarily disconnected due to payment default'),
--
--('TD03','Temporary Disconnection - Maintenance','Temporary shutdown for maintenance'),
--
--('TD04','Temporary Disconnection - Safety Hazard','Temporary disconnection due to hazard'),
-- 
---- Reconnection
--
--('RC01','Reconnection - Payment Cleared','Service restored after payment clearance'),
--
--('RC02','Reconnection - Consumer Request','Consumer requested reconnection'),
--
--('RC03','Reconnection - Issue Resolved','Service restored after issue resolution'),
-- 
---- Meter Replacement
--
--('MR01','Meter Replacement - Faulty','Meter replaced due to fault'),
--
--('MR02','Meter Replacement - Burnt','Meter burnt and replaced'),
--
--('MR03','Meter Replacement - Accuracy Issue','Meter replaced due to accuracy concerns'),
--
--('MR04','Meter Replacement - Upgrade','Meter replaced for technology upgrade'),
--
--('MR05','Meter Replacement - Tamper','Meter replaced due to tampering'),
-- 
---- Load Change
--
--('LC01','Load Enhancement','Consumer requested load increase'),
--
--('LC02','Load Reduction','Consumer requested load reduction'),
-- 
---- Tariff Change
--
--('TC01','Tariff Category Change','Tariff category updated'),
-- 
---- Consumer Amendment
--
--('CA01','Consumer Name Change','Consumer name corrected/updated'),
--
--('CA02','Address Correction','Consumer address updated'),
--
--('CA03','Mobile Number Update','Consumer mobile number updated'),
-- 
---- Service Closure
--
--('SC01','Service Connection Shift','Consumer shifted premises'),
--
--('SC02','Duplicate Connection Removal','Duplicate connection closed'),
--
--('SC03','Connection Merged','Connection merged with another service');
-- 