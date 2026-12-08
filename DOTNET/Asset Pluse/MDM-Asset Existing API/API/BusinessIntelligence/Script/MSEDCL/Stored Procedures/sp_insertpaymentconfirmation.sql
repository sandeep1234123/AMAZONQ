-- PROCEDURE: public.sp_insertpaymentconfirmation(character varying, character varying)

-- DROP PROCEDURE IF EXISTS public.sp_insertpaymentconfirmation(character varying, character varying);

CREATE OR REPLACE PROCEDURE public.sp_insertpaymentconfirmation(
	IN rqstid character varying,
	IN pymtdtls character varying)
LANGUAGE 'plpgsql'
AS $BODY$
    DECLARE 
    BEGIN
         INSERT INTO pymntcnfrmtn (rqstid,pymtdtls) VALUES(rqstid,pymtdtls::jsonb);
    end;
$BODY$;
ALTER PROCEDURE public.sp_insertpaymentconfirmation(character varying, character varying)
    OWNER TO appadmin;
