CREATE FOREIGN TABLE IF NOT EXISTS asm.network_hierarchy(
    id integer NOT NULL,
    l1 text COLLATE pg_catalog."default" NOT NULL,
    l2 text COLLATE pg_catalog."default",
    l3 text COLLATE pg_catalog."default",
    l4 text COLLATE pg_catalog."default",
    hash text COLLATE pg_catalog."default",
	created_at timestamp without time zone,
	updated_at timestamp without time zone,
    ofclhrchy integer
)
    SERVER assetmanagement_db_wrapper
    OPTIONS (schema_name 'public', table_name 'network_hierarchy');
