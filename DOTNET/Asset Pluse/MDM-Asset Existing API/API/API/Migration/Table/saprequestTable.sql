-- Table: public.saprequest

-- DROP TABLE IF EXISTS public.saprequest;

CREATE TABLE IF NOT EXISTS public.saprequest
(
    id bigint NOT NULL DEFAULT nextval('saprequest_id_seq'::regclass),
    messageid character varying(200) COLLATE pg_catalog."default" NOT NULL,
    utilitycode character varying(50) COLLATE pg_catalog."default" NOT NULL DEFAULT 'CSPDCL'::character varying,
    requesttype character varying(50) COLLATE pg_catalog."default" NOT NULL,
    bpnumber character varying(100) COLLATE pg_catalog."default",
    requestpayload jsonb NOT NULL,
    responsepayload jsonb,
    syncrequired boolean DEFAULT true,
    syncattempts integer DEFAULT 0,
    lastsync_date timestamp without time zone,
    status character varying(200) COLLATE pg_catalog."default",
    sapsuccess boolean,
    saperrorcode character varying(100) COLLATE pg_catalog."default",
    saperrormessage text COLLATE pg_catalog."default",
    isedited boolean DEFAULT false,
    createdby character varying(100) COLLATE pg_catalog."default" DEFAULT 'SYSTEM'::character varying,
    createdon timestamp without time zone DEFAULT CURRENT_TIMESTAMP,
    modifiedby character varying(100) COLLATE pg_catalog."default",
    modifiedon timestamp without time zone,
    mtrno character varying(50) COLLATE pg_catalog."default",
    pkgname character varying(255) COLLATE pg_catalog."default",
    CONSTRAINT saprequest_pkey PRIMARY KEY (id)
)

TABLESPACE pg_default;

ALTER TABLE IF EXISTS public.saprequest
    OWNER to postgres;