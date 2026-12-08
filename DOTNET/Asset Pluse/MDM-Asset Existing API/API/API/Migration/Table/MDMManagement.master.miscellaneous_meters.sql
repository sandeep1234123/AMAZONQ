-- Table: master.miscellaneous_meters

-- DROP TABLE IF EXISTS master.miscellaneous_meters;
CREATE TABLE IF NOT EXISTS master.miscellaneous_meters
(
    id bigint NOT NULL DEFAULT nextval('master.meters_id_seq'::regclass),

    meter_id character varying(100) COLLATE pg_catalog."default",
    phase_type character varying(20) COLLATE pg_catalog."default",
    meter_type integer,
    config_id integer,
    is_active boolean DEFAULT false,
    meter_category character varying(50) COLLATE pg_catalog."default",

    created_date timestamp without time zone,
    updated_date timestamp without time zone,

    client_id character varying(20) COLLATE pg_catalog."default",

    official_hierarchy character varying(200) COLLATE pg_catalog."default",
    network_hierarchy character varying(200) COLLATE pg_catalog."default",

    substation_code character varying(50) COLLATE pg_catalog."default",
    feeder_code character varying(50) COLLATE pg_catalog."default",
    dt_code character varying(50) COLLATE pg_catalog."default",

    installation_type character varying(20) COLLATE pg_catalog."default",
    communication_mode character varying(20) COLLATE pg_catalog."default",

    installation_date timestamp without time zone,
    installation_status character varying(30) COLLATE pg_catalog."default",

    metering_mode character varying(15) COLLATE pg_catalog."default",
    payment_mode character varying(15) COLLATE pg_catalog."default",

    relay_status character varying COLLATE pg_catalog."default",

    official_hierarchy_name text COLLATE pg_catalog."default",
    network_hierarchy_name text COLLATE pg_catalog."default",

    metering_mode_date timestamp without time zone,
    payment_mode_date timestamp without time zone,
    relay_status_date timestamp without time zone,

    santioned_load numeric,

    consumer_no character varying(50) COLLATE pg_catalog."default",
    consumer_name character varying(300) COLLATE pg_catalog."default",

    asset_install_date timestamp without time zone,

    tariff_code character varying(50) COLLATE pg_catalog."default",
    nop character varying(50) COLLATE pg_catalog."default",
    mf character varying(50) COLLATE pg_catalog."default",

    capacity numeric,

    current_rating character varying(50) COLLATE pg_catalog."default",

    santioned_load_unit character varying(10) COLLATE pg_catalog."default",

    provision_date timestamp without time zone,

    capacity_unit character varying(10) COLLATE pg_catalog."default",

    action_date timestamp without time zone,

    latitude numeric(18,6),
    longitude numeric(18,6),

    meter_role_id smallint,

    uan character varying(30) COLLATE pg_catalog."default",

    ofclhrchy integer,
    nethrchy integer,

    CONSTRAINT miscellaneous_meters_pkey PRIMARY KEY (id)
);

CREATE UNIQUE INDEX IF NOT EXISTS ix_master_miscellaneous_meters_meter_id
ON master.miscellaneous_meters
USING btree (
    meter_id COLLATE pg_catalog."default" ASC NULLS LAST
) ;