-- PROCEDURE: public.sp_insertnsc(character varying, timestamp without time zone, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, timestamp without time zone, character varying, bit, character varying, numeric, character varying)

-- DROP PROCEDURE IF EXISTS public.sp_insertnsc(character varying, timestamp without time zone, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, timestamp without time zone, character varying, bit, character varying, numeric, character varying);

CREATE OR REPLACE PROCEDURE public.sp_insertnsc(
	IN aplctnid character varying,
	IN aplctndt timestamp without time zone,
	IN consumername character varying,
	IN consumerno character varying,
	IN instladds character varying,
	IN mobile character varying,
	IN email character varying,
	IN phase character varying,
	IN paymentmode character varying,
	IN meteringmode character varying,
	IN ofchrchy character varying,
	IN requestdatetime timestamp without time zone,
	IN instltype character varying,
	IN istod bit,
	IN trffctgry character varying,
	IN snctndload numeric,
	IN rawrequest character varying)
LANGUAGE 'plpgsql'
AS $BODY$
    DECLARE 
	var_officeHierarchy character varying;
    BEGIN
	select l1 || '\' || l2 || '\' || l3 || '\' || l4 into var_officeHierarchy from hierarchy where l4 = ofchrchy;
 
                INSERT INTO NewServiceConnection
                            (ApplicationID,ApplicationDate,
                            ConsumerName,ConsumerNo,InstallationAddress,MobileNo,EmailAddress,
                            Phase,PaymentMode,MeteringMode,OfcHrchy,RequestDateTime,InstallType,
                            TrffCtgry,SnctndLoad,istod,RawRequest)
                        VALUES(AplctnID,AplctnDt,
                            ConsumerName,ConsumerNo,InstlAdds,Mobile,Email,
                            Phase,PaymentMode,MeteringMode,var_officeHierarchy,RequestDateTime,InstlType,
                            TrffCtgry,SnctndLoad,(istod::text)::boolean ,RawRequest::jsonb);
                            
    end;
$BODY$;
ALTER PROCEDURE public.sp_insertnsc(character varying, timestamp without time zone, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, character varying, timestamp without time zone, character varying, bit, character varying, numeric, character varying)
    OWNER TO postgres;
