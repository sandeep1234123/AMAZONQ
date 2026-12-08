CREATE TABLE IF NOT EXISTS public.mcoexecldata
(
    id integer NOT NULL DEFAULT nextval('mcoexecldata_id_seq'::regclass),
    accountid character varying(100) COLLATE pg_catalog."default",
    createdate timestamp without time zone,
    errorfile text COLLATE pg_catalog."default",
    ismcoupdated boolean DEFAULT false,
    CONSTRAINT mcoexecldata_pkey PRIMARY KEY (id)
)

CREATE TABLE IF NOT EXISTS public.mcoexecldatasm
(
    id integer NOT NULL DEFAULT nextval('mcoexecldatasm_id_seq'::regclass),
    accountid character varying(100) COLLATE pg_catalog."default",
    createdate timestamp without time zone,
    errorfile text COLLATE pg_catalog."default",
    ismcoupdated boolean DEFAULT false,
    CONSTRAINT mcoexecldatasm_pkey PRIMARY KEY (id)
)

ALTER TABLE initialmastersm
ADD COLUMN ismcotype BOOLEAN DEFAULT FALSE;

ALTER TABLE initialmaster
ADD COLUMN ismcotype BOOLEAN DEFAULT FALSE;

ALTER TABLE initialmaster
ADD COLUMN isupdated BOOLEAN DEFAULT FALSE;

ALTER TABLE initialmastersm
ADD COLUMN isupdated BOOLEAN DEFAULT FALSE;

