-- FUNCTION: public.sp_getnscdatacount(timestamp without time zone, timestamp without time zone)

-- DROP FUNCTION IF EXISTS public.sp_getnscdatacount(timestamp without time zone, timestamp without time zone);

CREATE OR REPLACE FUNCTION public.sp_getnscdatacount(
	fromdate timestamp without time zone,
	todate timestamp without time zone)
    RETURNS TABLE(returnrows bigint) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
BEGIN
    RETURN QUERY 
    SELECT count(1)
    FROM newserviceconnection n
    LEFT JOIN meterinstallation m ON m.consumno = n.applicationid
    WHERE n.rawrequest->>'requestType' = 'NSC'
      AND n.requestdatetime >= fromdate 
      AND n.requestdatetime <  todate;
END;
$BODY$;

ALTER FUNCTION public.sp_getnscdatacount(timestamp without time zone, timestamp without time zone)
    OWNER TO appadmin;
