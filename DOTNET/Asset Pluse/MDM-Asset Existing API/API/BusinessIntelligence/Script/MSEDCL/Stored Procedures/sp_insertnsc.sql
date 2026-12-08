CREATE OR REPLACE PROCEDURE public.sp_insertnsc(
    IN aplctnid character varying,
    IN aplctndt timestamp without time zone,
        IN consumername character varying(200),
        IN consumerno character varying(100),
        IN InstlAdds character varying(500),
        IN mobile character varying(20),
        IN email character varying(50),
        IN phase character varying(20),
        IN paymentmode character varying(100),
        IN meteringmode character varying(100),
        IN ofchrchy character varying(50),
        IN requestdatetime timestamp without time zone,
        IN InstlType character varying(100),
        IN istod bit,
        IN trffctgry character varying(50),
        IN snctndload numeric(18,4),
        IN rawrequest  character varying
    )
    LANGUAGE 'plpgsql'
    AS $BODY$
    DECLARE 
    BEGIN
                INSERT INTO NewServiceConnection
                            (ApplicationID,ApplicationDate,
                            ConsumerName,ConsumerNo,InstallationAddress,MobileNo,EmailAddress,
                            Phase,PaymentMode,MeteringMode,OfcHrchy,RequestDateTime,InstallType,
                            TrffCtgry,SnctndLoad,istod,RawRequest)
                        VALUES(AplctnID,AplctnDt,
                            ConsumerName,ConsumerNo,InstlAdds,Mobile,Email,
                            Phase,PaymentMode,MeteringMode,OfcHrchy,RequestDateTime,InstlType,
                            TrffCtgry,SnctndLoad,(istod::text)::boolean ,RawRequest::jsonb);
                            
    end;
$BODY$;
	