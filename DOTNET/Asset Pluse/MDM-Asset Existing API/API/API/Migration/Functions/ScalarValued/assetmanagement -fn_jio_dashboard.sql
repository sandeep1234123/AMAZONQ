CREATE OR REPLACE FUNCTION public.fn_jio_dashboard(
    p_fromdate timestamp DEFAULT NULL,
    p_todate timestamp DEFAULT NULL
)
RETURNS TABLE(
    total_requests BIGINT,
    synced_requests BIGINT,
    pending_requests BIGINT,
    failed_requests BIGINT
)
LANGUAGE plpgsql
AS
$$
BEGIN

RETURN QUERY
SELECT
    COUNT(distinct(accountid)) AS total_requests,

    COUNT(distinct(accountid)) FILTER (
        WHERE sync4 = 'UPDATED'
    ) AS synced_requests,

    COUNT(distinct(accountid)) FILTER (
        WHERE sync4 = 'RECEIVED'
    ) AS pending_requests,

    COUNT(distinct(accountid)) FILTER (
        WHERE sync4 = 'RECEIVED' and validationerror is not null
    ) AS failed_requests

FROM public.initialmastersync
WHERE
    (p_fromdate::date IS NULL OR createddate::date >= p_fromdate::date)
AND (p_todate::date IS NULL OR createddate::date < p_todate::date + INTERVAL '1 day');

END;
$$;