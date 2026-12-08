CREATE OR REPLACE FUNCTION update_crawler_sync_job_status
(
    p_job_id SMALLINT,
    p_is_success BOOLEAN,
    p_error TEXT DEFAULT NULL
)
RETURNS VOID
LANGUAGE plpgsql
AS
$$
BEGIN

    IF p_is_success = TRUE THEN

        UPDATE crawler_sync_jobs
        SET
            is_running = FALSE,
            retry_count = 0,
            last_error = NULL,
            last_run_at = NOW(),
            last_success_at = NOW(),
            next_run_at =
                NOW()
                + (schedule_interval_minutes || ' minutes')::INTERVAL,
            updated_at = NOW()
        WHERE id = p_job_id;

    ELSE

        UPDATE crawler_sync_jobs
        SET
            is_running = FALSE,
            retry_count = retry_count + 1,
            last_error = p_error,
            last_run_at = NOW(),

            -- reuse SAME interval for retry delay
            next_run_at =
                NOW()
                + (schedule_interval_minutes || ' minutes')::INTERVAL,

            is_active =
                CASE
                    WHEN retry_count + 1 >= max_retry_count
                    THEN FALSE
                    ELSE TRUE
                END,

            updated_at = NOW()
        WHERE id = p_job_id;

    END IF;

END;
$$;