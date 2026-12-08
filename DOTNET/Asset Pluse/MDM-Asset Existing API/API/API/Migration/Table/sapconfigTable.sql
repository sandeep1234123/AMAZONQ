-- Table: public.sapconfig

-- DROP TABLE IF EXISTS public.sapconfig;

CREATE TABLE IF NOT EXISTS public.sapconfig
(
    configkey character varying(100) COLLATE pg_catalog."default",
    url text COLLATE pg_catalog."default",
    requesttype character varying(50) COLLATE pg_catalog."default",
    timeoutinsecs integer,
    retrycount integer,
    retrydelayinsecs integer,
    vendorcode character varying(50) COLLATE pg_catalog."default",
    overrunprotectioninmins integer
)

TABLESPACE pg_default;

ALTER TABLE IF EXISTS public.sapconfig
    OWNER to postgres;