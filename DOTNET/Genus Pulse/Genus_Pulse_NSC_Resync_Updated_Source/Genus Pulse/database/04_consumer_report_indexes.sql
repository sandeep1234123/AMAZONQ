-- Run against each configured Consumer database (for example ConsumerManagement).
-- PostgreSQL does not allow CREATE INDEX CONCURRENTLY inside a transaction block.
-- Do not wrap this file in BEGIN/COMMIT or a migration transaction.

CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_consumer_exception_report_kno_normalized
    ON public.consumer ((LOWER(BTRIM(kno::text))))
    INCLUDE (mobile)
    WHERE kno IS NOT NULL
      AND BTRIM(kno::text) <> '';
