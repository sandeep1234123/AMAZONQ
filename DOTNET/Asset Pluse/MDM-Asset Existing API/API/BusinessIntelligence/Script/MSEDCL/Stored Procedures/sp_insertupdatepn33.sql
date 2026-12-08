CREATE OR REPLACE PROCEDURE public.sp_insertupdatepn33(
	IN consumernumber character varying DEFAULT NULL::character varying,
	IN consumerjson character varying DEFAULT NULL::character varying)
LANGUAGE 'plpgsql'
AS $BODY$
DECLARE 
	var_consumerRecordId integer;
BEGIN

    select into var_consumerRecordId id from pn33 where cnsmrdtl ->> 'consumer_NO' =  consumernumber;
	
	
	Raise notice 'var_consumerRecordId %',var_consumerRecordId;
	
    IF (var_consumerRecordId IS NULL)
    THEN	
		INSERT INTO pn33(cnsmrdtl, Createdon)
		values (consumerjson::jsonb, current_timestamp);
    ELSE
		UPDATE pn33 SET cnsmrdtl = consumerjson::jsonb, updatedon = current_timestamp WHERE id = var_consumerRecordId;
	
     
    END IF;
	 
end;
$BODY$;
ALTER PROCEDURE public.sp_insertupdatepn33(character varying, character varying)
    OWNER TO postgres;

