
CREATE OR REPLACE FUNCTION public.update_meterattribute_from_json(
	p_payload text,
	p_client_ip text)
    RETURNS TABLE(request_id bigint, meter_number text, consumer_number text, attribute text, status text, message text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000
 
AS $BODY$
 
DECLARE
    item JSONB;
    v_type TEXT;
    v_meter_number TEXT;
    v_consumer_number TEXT;
    v_effective_consumer TEXT;
    v_exists BOOLEAN;
	v_instltype TEXT;
    v_request_id BIGINT;
 
BEGIN
 
FOR item IN SELECT * FROM jsonb_array_elements(p_payload::jsonb)
LOOP
 
    v_meter_number := item->>'MeterNumber';
    v_consumer_number := item->>'ConsumerNumber';
    v_type := item->>'Attribute';
 
    -- v_effective_consumer := CASE 
    --     WHEN v_type IN ('DTRating','TypeOfDT') THEN 'DT Meter Consumer'
    --     WHEN v_type = 'TypeOfFeeder' THEN 'FEEDER CONSUMER'
    --     ELSE v_consumer_number
    -- END;
 
	IF COALESCE(TRIM(v_consumer_number), '') <> '' THEN
 
        -- Consumer provided in JSON
        v_effective_consumer := v_consumer_number;
 
    ELSE
 
        -- Fetch installation type
        SELECT mi.instltype
        INTO v_instltype
        FROM meterinstallation mi
        WHERE mi.mtrno = v_meter_number
        LIMIT 1;
 
        v_effective_consumer := CASE
            WHEN UPPER(v_instltype) = 'FEEDER METER'
                THEN 'FEEDER CONSUMER'
 
            WHEN UPPER(v_instltype) = 'DT METER'
                THEN 'DT Meter Consumer'
 
            ELSE NULL
        END;
 
    END IF;
 
    INSERT INTO meterchangerequest
        (meter_number, consumno, request_json, ip, error_message, status)
    VALUES
        (v_meter_number, v_effective_consumer, item, p_client_ip, NULL, 'pending')
    RETURNING id INTO v_request_id;
 
    BEGIN
 
        SELECT EXISTS (
            SELECT 1
            FROM meterinstallation
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer
        ) INTO v_exists;
 
        IF NOT v_exists THEN
 
            UPDATE meterchangerequest
            SET error_message = 'Meter number or Consumer number not found.',
                status = 'failed'
            WHERE id = v_request_id;
 
            RETURN QUERY
            SELECT v_request_id,
                   v_meter_number,
                   v_consumer_number,
                   v_type,
                   'failed',
                   'Meter number or Consumer number not found.';
 
        ELSE
 
        -------------------------------------------------
        -- ATTRIBUTE PROCESSING
        -------------------------------------------------
 
        IF v_type = 'MeteringMode' THEN
 
            UPDATE meter
            SET mtrngmode = item->>'ChangeValue'
            WHERE mtrno = v_meter_number;
 
            UPDATE meterinstallation
            SET meteringmode = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            UPDATE initialmastersync
            SET netmeterflag = CASE
                WHEN (item->>'ChangeValue') ILIKE 'F%' THEN 'N'
                ELSE 'Y'
            END
            WHERE metersrno = v_meter_number
            AND accountid = v_consumer_number;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','MeteringMode updated successfully.';
 
        ELSIF v_type = 'PaymentMode' THEN
 
            IF NOT item->>'ChangeValue' ~ '^\d+$' THEN
                RAISE EXCEPTION 'Invalid changeValue for PaymentMode: %',item->>'ChangeValue';
            END IF;
 
            UPDATE meter
            SET pymntmode = CASE 
                WHEN (item->>'ChangeValue')::int = 1 THEN 'prepaid'
                WHEN (item->>'ChangeValue')::int = 2 THEN 'postpaid'
                ELSE NULL
            END
            WHERE mtrno = v_meter_number;
 
            UPDATE meterinstallation
            SET isprepaid = CASE 
                WHEN (item->>'ChangeValue')::int = 1 THEN TRUE
                WHEN (item->>'ChangeValue')::int = 2 THEN FALSE
                ELSE NULL
            END
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            UPDATE initialmastersync
            SET prepaidpostpaidflag = item->>'ChangeValue'
            WHERE metersrno = v_meter_number
            AND accountid = v_consumer_number;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','PaymentMode updated successfully.';
 
        ELSIF v_type = 'SanctionedLoad' THEN
 
            UPDATE meterinstallation
            SET snctndload = (item->>'ChangeValue')::numeric
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','SanctionedLoad updated successfully.';
 
        -- ELSIF v_type = 'DTRating' THEN
 
        --     UPDATE public.dtmaster
        --     SET dtcapacity = (item->>'ChangeValue')::numeric
        --     WHERE dtcode = item->>'Code';
 
        --     RETURN QUERY
        --     SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','DTRating updated successfully.';
 
		ELSIF v_type = 'DTRating' THEN
 
    SELECT EXISTS (
        SELECT 1
        FROM meterinstallation mi
        WHERE mi.mtrno = v_meter_number
          AND mi.consumno = v_effective_consumer
          AND split_part(mi.nwdvccode, '/', 3) = item->>'Code'
    )
    INTO v_exists;
 
    IF NOT v_exists THEN
        RAISE EXCEPTION
            'Combination of Meter Number (%) and DT Code (%) does not match.',
            v_meter_number,
            item->>'Code';
    END IF;
 
    UPDATE public.dtmaster
    SET dtcapacity = (item->>'ChangeValue')::numeric
    WHERE dtcode = item->>'Code';
 
    RETURN QUERY
    SELECT
        v_request_id,
        v_meter_number,
        v_consumer_number,
        v_type,
        'success',
        'DTRating updated successfully.';

 
        ELSIF v_type = 'TypeOfDT' THEN
 
            UPDATE public.dtmaster
            SET typeofdt = item->>'ChangeValue'
            WHERE dtcode = item->>'Code';
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','TypeOfDT updated successfully.';
 
        ELSIF v_type = 'TypeOfFeeder' THEN
 
            UPDATE public.feedermaster
            SET typeoffeeder = item->>'ChangeValue'
            WHERE feedercode = item->>'Code';
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','TypeOfFeeder updated successfully.';
 
        ELSIF v_type = 'TariffCode' THEN
 
            UPDATE initialmastersyncrj
            SET tariffcode = item->>'ChangeValue'
            WHERE meterno = v_meter_number
            AND kno = v_consumer_number::bigint;
 
            UPDATE meterinstallation
            SET trffctgry = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','TariffCode updated successfully.';
 
        ELSIF v_type = 'CTRatio' THEN
 
            UPDATE meterinstallation
            SET ctratio = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','CTRatio updated successfully.';
 
        ELSIF v_type = 'PTRatio' THEN
 
            UPDATE meterinstallation
            SET ptratio = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','PTRatio updated successfully.';
 
        ELSIF v_type = 'ExCTRatio' THEN
 
            UPDATE meterinstallation
            SET externalctratio = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','ExCTRatio updated successfully.';
 
        ELSIF v_type = 'ExPTRatio' THEN
 
            UPDATE meterinstallation
            SET externalptratio = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','ExPTRatio updated successfully.';
 
        ELSIF v_type = 'MF' THEN
 
        DECLARE
            v_meter_type TEXT;
            v_meter_ct TEXT;
            v_meter_pt TEXT;
            v_line_ct TEXT;
            v_line_pt TEXT;
        BEGIN
 
            SELECT 
                mi.instltype,
                mi.ctratio,
                mi.ptratio,
                mi.externalctratio,
                mi.externalptratio
            INTO
                v_meter_type,
                v_meter_ct,
                v_meter_pt,
                v_line_ct,
                v_line_pt
            FROM meterinstallation mi
            WHERE mi.mtrno = v_meter_number
            AND mi.consumno = v_effective_consumer;
 
            IF v_meter_type IN ('LTCT Meter','HTCT Meter') THEN
                IF v_meter_ct IS NULL OR v_meter_ct = ''
                OR v_meter_pt IS NULL OR v_meter_pt = ''
                OR v_line_ct IS NULL OR v_line_ct = ''
                OR v_line_pt IS NULL OR v_line_pt = '' THEN
 
                    RAISE EXCEPTION 'MF update failed: CT/PT/ExCTRatio/ExPTRatio  Ratio Incomplete for Meter % Consumer %',
                    v_meter_number, v_effective_consumer;
 
                END IF;
            END IF;
 
            UPDATE meterinstallation
            SET mf = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','MF updated successfully.';
 
        END;
 
        ELSIF v_type = 'NOP' THEN
 
            UPDATE meterinstallation
            SET nop = item->>'ChangeValue'
            WHERE mtrno = v_meter_number
            AND consumno = v_effective_consumer;
 
            RETURN QUERY
            SELECT v_request_id,v_meter_number,v_consumer_number,v_type,'success','NOP updated successfully.';
 
        END IF;
 
        UPDATE meterchangerequest
        SET status = 'success'
        WHERE id = v_request_id;
 
        END IF;
 
    -- EXCEPTION WHEN OTHERS THEN
 
    --     UPDATE meterchangerequest
    --     SET error_message = SQLERRM,
    --         status = 'failed'
    --     WHERE id = v_request_id;
 
    --     RETURN QUERY
    --     SELECT v_request_id,
    --            v_meter_number,
    --            v_consumer_number,
    --            v_type,
    --            'failed',
    --            SQLERRM;
 
	EXCEPTION WHEN OTHERS THEN
 
    UPDATE meterchangerequest
    SET error_message = SQLERRM,
        status = 'failed'
    WHERE id = v_request_id;
 
    RETURN QUERY
    SELECT v_request_id,
           v_meter_number,
           v_consumer_number,
           v_type,
           'failed',
           SQLERRM;
 
    END;
 
END LOOP;
 
END;
$BODY$;





CREATE SEQUENCE IF NOT EXISTS public.meterchangerequest_id_seq
    INCREMENT 1
    START 1
    MINVALUE 1
    MAXVALUE 2147483647
    CACHE 1;


CREATE TABLE IF NOT EXISTS public.meterchangerequest
(
    id integer NOT NULL DEFAULT nextval('meterchangerequest_id_seq'::regclass),
    meter_number character varying(50) COLLATE pg_catalog."default",
    request_json jsonb NOT NULL,
    requested_date timestamp without time zone NOT NULL DEFAULT now(),
    error_message text COLLATE pg_catalog."default",
    ip character varying COLLATE pg_catalog."default",
    consumno character varying(50) COLLATE pg_catalog."default",
    status text COLLATE pg_catalog."default" DEFAULT 'pending'::text,
    CONSTRAINT meterchangerequest_pkey PRIMARY KEY (id)
)
 
