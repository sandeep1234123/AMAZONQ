-- FUNCTION: public.get_meter_installation_status(character varying, character varying, character varying)
 
-- DROP FUNCTION IF EXISTS public.get_meter_installation_status(character varying, character varying, character varying);
 
CREATE OR REPLACE FUNCTION public.get_meter_installation_status(
	p_lookup_key character varying,
	p_lookup_value character varying,
	p_amisp_code character varying)
    RETURNS TABLE(mdm_status character varying, mdm_to_ubs_rms_status character varying, ubs_rms_status character varying, mdm_kno_status character varying) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000
 
AS $BODY$
DECLARE
    v_consumer_no    VARCHAR;
    v_mtr_no         VARCHAR;
    v_nsc_app_id     VARCHAR;
    v_nsc_consumer   VARCHAR;
    v_mi_found       BOOLEAN := FALSE;
 
    -- For standard servers (meterinstallation)
    v_sync_required  BOOLEAN;
    v_sync_date      TIMESTAMP;
 
    -- For DV02/KE01/PU03 (communicationlog)
    v_cl_sync_req    BOOLEAN;
    v_cl_status      VARCHAR;
 
    v_norm_key       VARCHAR;
BEGIN
    v_norm_key := LOWER(REPLACE(REPLACE(p_lookup_key, ' ', ''), '_', ''));
 
    -- ── Step 1: Resolve lookup to consumer_no / mtr_no ──────────────────────
    IF v_norm_key IN ('applicationid', 'appid', 'applicationno') THEN
        SELECT consumerno INTO v_nsc_consumer
        FROM public.newserviceconnection
        WHERE applicationid = p_lookup_value LIMIT 1;
 
        v_nsc_app_id := p_lookup_value;
 
        v_consumer_no := COALESCE(NULLIF(v_nsc_consumer, ''), p_lookup_value);
 
    ELSIF v_norm_key IN ('meterserialno','meternumber','meterno','newmeterserialnumber') THEN
        v_mtr_no := p_lookup_value;
    ELSE
        v_consumer_no := p_lookup_value;
    END IF;
 
    -- ── Step 2: Check meterinstallation (MDM status) ─────────────────────────
    IF v_mtr_no IS NOT NULL THEN
        SELECT consumno INTO v_consumer_no
        FROM meterinstallation WHERE mtrno = v_mtr_no LIMIT 1;
    ELSE
        SELECT mtrno INTO v_mtr_no
        FROM meterinstallation WHERE consumno = v_consumer_no LIMIT 1;
    END IF;
 
    IF v_mtr_no IS NULL AND v_consumer_no IS NULL THEN
        RETURN QUERY SELECT 'Pending'::VARCHAR, 'Pending'::VARCHAR, 'Pending'::VARCHAR, 'Pending'::VARCHAR;
        RETURN;
    END IF;
 
    v_mi_found := TRUE;
 
    -- ── Step 3: Fetch NSC for KNO check ──────────────────────────────────────
    IF v_nsc_app_id IS NULL THEN
        SELECT applicationid, consumerno
        INTO v_nsc_app_id, v_nsc_consumer
        FROM public.newserviceconnection
        WHERE consumerno = v_consumer_no LIMIT 1;
    END IF;
 
    -- ── Step 4: Compute MDM to UBS/RMS and UBS/RMS Status ────────────────────
    IF p_amisp_code IN ('DV02', 'KE01', 'PU03') THEN
        DECLARE v_app_id_for_cl VARCHAR := COALESCE(v_nsc_app_id, p_lookup_value);
        BEGIN
            SELECT syncrequired, status
            INTO v_cl_sync_req, v_cl_status
            FROM communicationlog
            WHERE appid = v_app_id_for_cl
            ORDER BY createdon DESC LIMIT 1;
        END;
 
        RETURN QUERY SELECT
            'On-Boarded'::VARCHAR,
            CASE WHEN v_cl_sync_req IS NULL OR v_cl_sync_req = TRUE THEN 'Pending' ELSE 'Completed' END::VARCHAR,
            CASE WHEN v_cl_status = 'Success' THEN 'Completed' ELSE 'Pending' END::VARCHAR,
            CASE
                WHEN v_nsc_app_id IS NULL OR v_nsc_consumer IS NULL THEN 'Pending'
                WHEN v_nsc_app_id = v_nsc_consumer THEN 'Pending'
                ELSE 'Completed'
            END::VARCHAR;
    ELSE
 
        SELECT syncrequired, syncdate
        INTO v_sync_required, v_sync_date
        FROM meterinstallation
        WHERE CASE WHEN v_mtr_no IS NOT NULL THEN mtrno = v_mtr_no ELSE consumno = v_consumer_no END
        LIMIT 1;
 
        RETURN QUERY SELECT
            'On-Boarded'::VARCHAR,
            CASE WHEN v_sync_required = TRUE THEN 'Pending' ELSE 'Completed' END::VARCHAR,
            CASE WHEN v_sync_date IS NULL THEN 'Pending' ELSE 'Completed' END::VARCHAR,
            CASE
                WHEN v_nsc_app_id IS NULL OR v_nsc_consumer IS NULL THEN 'Pending'
                WHEN v_nsc_app_id = v_nsc_consumer THEN 'Pending'
                ELSE 'Completed'
            END::VARCHAR;
    END IF;
END;
$BODY$;
 