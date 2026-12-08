CREATE TABLE IF NOT EXISTS public.meter_swap_logs
(
    id integer NOT NULL DEFAULT nextval('meter_swap_id_seq'::regclass),
    entityid character varying(100) COLLATE pg_catalog."default" NOT NULL,
    operation character varying(20) COLLATE pg_catalog."default" NOT NULL,
    source_consumer_no text COLLATE pg_catalog."default",
    source_meter_no text COLLATE pg_catalog."default",
    target_consumer_no text COLLATE pg_catalog."default",
    target_meter_no text COLLATE pg_catalog."default",
    fullpayload text COLLATE pg_catalog."default",
    updatedat timestamp without time zone DEFAULT now(),
    statusremarks character varying(200) COLLATE pg_catalog."default" NOT NULL DEFAULT 'Received'::character varying,
    changes text COLLATE pg_catalog."default",
    CONSTRAINT meter_swap_logs_pkey PRIMARY KEY (id)
)