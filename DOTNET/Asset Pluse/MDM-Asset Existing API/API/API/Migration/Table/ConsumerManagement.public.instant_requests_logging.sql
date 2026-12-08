-- Table: public.instant_requests_logging

-- DROP TABLE IF EXISTS public.instant_requests_logging;

CREATE TABLE IF NOT EXISTS public.instant_requests_logging
(
    id integer NOT NULL DEFAULT nextval('instant_requests_logging_id_seq'::regclass),
    request_id character varying(100) COLLATE pg_catalog."default" NOT NULL,
    meter_id character varying(50) COLLATE pg_catalog."default" NOT NULL,
    payload jsonb,
    response jsonb,
    status integer,
    request_type integer,
    createdon timestamp with time zone NOT NULL DEFAULT now(),
    updatedon timestamp with time zone,
    CONSTRAINT instant_requests_logging_pkey PRIMARY KEY (id)
)

TABLESPACE pg_default;