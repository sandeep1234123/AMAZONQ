-- FUNCTION: public.sp_getnscdata(timestamp without time zone, timestamp without time zone, numeric, numeric)

-- DROP FUNCTION IF EXISTS public.sp_getnscdata(timestamp without time zone, timestamp without time zone, numeric, numeric);

CREATE OR REPLACE FUNCTION public.sp_getnscdata(
	fromdate timestamp without time zone,
	todate timestamp without time zone,
	plimit numeric,
	poffset numeric)
    RETURNS TABLE(applicationid character varying, meterid character varying, installationdate timestamp without time zone) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
BEGIN
    RETURN QUERY 
    SELECT n.applicationid, m.mtrno, m.instldate
    FROM newserviceconnection n
    LEFT JOIN meterinstallation m ON m.consumno = n.applicationid
    WHERE n.rawrequest->>'requestType' = 'NSC'
      AND n.requestdatetime >= fromdate 
      AND n.requestdatetime <  todate
    ORDER BY n.requestdatetime DESC
    LIMIT plimit OFFSET poffset;
END;
$BODY$;

ALTER FUNCTION public.sp_getnscdata(timestamp without time zone, timestamp without time zone, numeric, numeric)
    OWNER TO appadmin;
