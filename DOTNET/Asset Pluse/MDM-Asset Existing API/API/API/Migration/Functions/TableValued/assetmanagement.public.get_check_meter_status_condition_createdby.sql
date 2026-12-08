-- FUNCTION: public.get_check_meter_status_condition_createdby(text)

 DROP FUNCTION IF EXISTS public.get_check_meter_status_condition_createdby(text);

CREATE OR REPLACE    FUNCTION public.get_check_meter_status_condition_createdby(
	p_mtrno text)
    RETURNS TABLE(meterstatus text, meterconditionid integer, createdby text,serviceConnectionId bigint) 
    LANGUAGE 'sql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
    SELECT 
        m.mtrstatus AS meterStatus,
        m.meter_condition_id as meterConditionId,
        mi.createdby,
		mi.service_connection_id as serviceConnectionId
    FROM meter m
    LEFT JOIN meterinstallation mi 
        ON m.mtrno = mi.mtrno
    WHERE m.mtrno = p_mtrno limit 1;
$BODY$;

 
