 
         --case "CONSUMERSWAPPING" 
         --case "METERCHANGE" 
         --case "SINGLECONSUMER" 
 
CREATE OR REPLACE FUNCTION public.process_meter_swap(
	p_operation character varying,
	p_source_mtrno character varying,
	p_target_mtrno character varying,
	p_source_consumer_no character varying,
	p_target_consumer_no character varying,
	p_entityid character varying DEFAULT NULL::character varying,
	p_fullpayload text DEFAULT NULL::text)
    RETURNS TABLE(transactionid character varying, payload text, operationtype character varying, statusremarks text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
DECLARE
    v_source_meter RECORD;
	v_target_meter RECORD;
 
	v_payload jsonb;
	v_source_officehierarchy text;
    v_target_officehierarchy text;
	v_source_nethierarchy text;
    v_target_nethierarchy text;
 
    v_source_officehierarchy_id TEXT;
    v_target_officehierarchy_id TEXT;
    v_source_nethierarchy_id TEXT;
    v_target_nethierarchy_id TEXT;
	swap_target_meter_id int;
	swap_transaction_id int;
	v_new TEXT[];
	v_source_net TEXT[];
	v_target_net TEXT[];
	--swap_payload
	v_source_changes text;
	v_target_changes text;
    --v_hierarchy_rec RECORD;
BEGIN
	v_payload := p_fullpayload::jsonb;
 
	--check if transation already exists
    select id INTO swap_transaction_id
	from public.meter_swap_logs msl
		where entityid = p_entityid and lower(operation) = lower(p_operation)
	and (msl.statusremarks ilike 'Received' or msl.statusremarks ilike 'Success');
 
	IF swap_transaction_id IS not NULL THEN
		RAISE EXCEPTION 'Request already exist for Transaction Id %', p_entityid;
    END IF;
 
    --check if meters exists
    SELECT meterinstallation.* INTO v_source_meter FROM meterinstallation
    WHERE lower(trim(mtrno)) = lower(trim(p_source_mtrno)) and lower(trim(consumno)) = lower(trim(p_source_consumer_no)) limit 1;
 
	SELECT meterinstallation.* INTO v_target_meter FROM meterinstallation
    WHERE lower(trim(mtrno)) = lower(trim(p_target_mtrno)) and lower(trim(consumno)) = lower(trim(p_target_consumer_no))  limit 1;
 
    IF v_source_meter.id IS NULL THEN RAISE EXCEPTION 'Source Meter number % and consumer_no % pair does not exist', p_source_mtrno, p_source_consumer_no;
    END IF;
 
	IF v_target_meter.id IS NULL THEN RAISE EXCEPTION 'Target Meter number % and consumer_no pair % does not exist', p_target_mtrno, p_target_consumer_no;
    END IF;
	--check if hierarchy exist
	v_new := string_to_array(v_payload #>> '{source,consumer,OfficeHierarchy}', '$$');
	v_source_officehierarchy := lower(array_to_string(v_new, '$'));
 
	v_new := string_to_array(v_payload #>> '{target,consumer,OfficeHierarchy}', '$$');
	v_target_officehierarchy := lower(array_to_string(v_new, '$'));
 
	
    SELECT id INTO v_source_officehierarchy_id FROM hierarchy WHERE hash = md5(v_source_officehierarchy) LIMIT 1;
 
	SELECT id INTO v_target_officehierarchy_id FROM hierarchy WHERE hash = md5(v_target_officehierarchy) LIMIT 1;
 
	IF v_source_officehierarchy_id IS NULL THEN RAISE EXCEPTION 'Source Office Hierarchy % does not exist', v_source_officehierarchy;
    END IF;
 
	IF v_target_officehierarchy_id IS NULL THEN RAISE EXCEPTION 'Target Office Hierarchy % does not exist', v_target_officehierarchy;
    END IF;
 
	 v_source_net := string_to_array(v_payload #>> '{source,consumer,NetworkHierarchy}', '$$');
	 v_source_nethierarchy := array_to_string(v_source_net, '|') || '|';
 
	 v_target_net := string_to_array(v_payload #>> '{target,consumer,NetworkHierarchy}', '$$');
	 v_target_nethierarchy := array_to_string(v_target_net, '|') || '|';
 
     SELECT id INTO v_source_nethierarchy_id FROM network_hierarchy WHERE hash = md5(v_source_nethierarchy) LIMIT 1;
 
	 SELECT id INTO v_target_nethierarchy_id FROM network_hierarchy WHERE hash = md5(v_target_nethierarchy) LIMIT 1;
 
	 IF v_source_nethierarchy_id IS NULL THEN RAISE EXCEPTION 'Source Network Hierarchy % does not exist', v_source_nethierarchy;
     END IF;
 
	 IF v_target_nethierarchy_id IS NULL THEN RAISE EXCEPTION 'Target Network Hierarchy % does not exist', v_target_nethierarchy;
     END IF;
 
	--check if swap meter exist in logs 
	-- select id INTO swap_target_meter_id
	-- from public.meter_swap_logs msl
	-- where lower(trim(target_meter_no)) = lower(trim(p_source_mtrno)) 
	-- and lower(trim(target_consumer_no)) = lower(trim(p_source_consumer_no))
	-- and msl.statusremarks ilike 'Received';
 
	-- IF swap_target_meter_id IS NULL THEN
 --        PERFORM upsert_meter_swap_log(
	-- 	p_entityid => p_entityid,
	-- 	p_operation => p_operation,
	-- 	p_source_consumer_no => p_source_consumer_no,
	-- 	p_source_meter_no => p_source_mtrno,
	-- 	p_target_consumer_no => p_target_consumer_no,
	-- 	p_target_meter_no => p_target_mtrno,
	-- 	p_fullpayload => p_fullpayload,
	-- 	p_statusremarks => 'Received',
	-- 	p_log_id => null,
	-- 	p_changes => null
 --    );
 
    -- RETURN QUERY
    -- SELECT p_entityid, p_fullpayload, p_operation, 'Received';
    --         RETURN;
    -- END IF;
 
	v_source_changes :=
'consumerNumber: ' || v_source_meter.consumno || ' -> ' || p_target_consumer_no || E'\n' ||
'consumerName: ' || v_source_meter.consumername || ' -> ' || (v_payload #>> '{target,consumer,consumerName}') || E'\n' ||
'consumerAddress: ' || v_source_meter.instladds || ' -> ' || (v_payload #>> '{target,consumer,consumerAddress}') || E'\n' ||
'ofclhrchy: ' || v_source_meter.ofclhrchy::text || ' -> ' || v_target_officehierarchy_id || E'\n' ||
'nwdvccode: ' || v_source_meter.nwdvccode || ' -> ' || array_to_string(v_target_net, '/') || E'\n' ||
'tariffCode: ' || v_source_meter.trffctgry || ' -> ' || (v_payload #>> '{target,consumer,tariffCode}') || E'\n' ||
--'consumerConnectionType: ' || v_source_meter.instltype || ' -> ' || (v_payload #>> '{target,consumer,consumerConnectionType}') || E'\n' ||
'sanctionedLoadUnit: ' || v_source_meter.snctndloadunit || ' -> ' || (v_payload #>> '{target,consumer,sanctionedLoadUnit}') || E'\n' ||
'sanctionedLoad: ' || v_source_meter.snctndload || ' -> ' || (v_payload #>> '{target,consumer,sanctionedLoad}');
 
v_target_changes :=
'consumerNumber: ' || v_target_meter.consumno || ' -> ' || p_source_consumer_no || E'\n' ||
'consumerName: ' || v_target_meter.consumername || ' -> ' || (v_payload #>> '{source,consumer,consumerName}') || E'\n' ||
'consumerAddress: ' || v_target_meter.instladds || ' -> ' || (v_payload #>> '{source,consumer,consumerAddress}') || E'\n' ||
'ofclhrchy: ' || v_target_meter.ofclhrchy::text || ' -> ' || v_source_officehierarchy_id || E'\n' ||
'nwdvccode: ' || v_target_meter.nwdvccode || ' -> ' || array_to_string(v_source_net, '/') || E'\n' ||
'tariffCode: ' || v_target_meter.trffctgry || ' -> ' || (v_payload #>> '{source,consumer,tariffCode}') || E'\n' ||
--'consumerConnectionType: ' || v_target_meter.instltype || ' -> ' || (v_payload #>> '{source,consumer,consumerConnectionType}') || E'\n' ||
'sanctionedLoadUnit: ' || v_target_meter.snctndloadunit || ' -> ' || (v_payload #>> '{source,consumer,sanctionedLoadUnit}') || E'\n' ||
'sanctionedLoad: ' || v_target_meter.snctndload || ' -> ' || (v_payload #>> '{source,consumer,sanctionedLoad}');
 
	UPDATE meterinstallation
		SET
		consumno = p_target_consumer_no,
		consumername = v_payload #>> '{target,consumer,consumerName}',
		instladds = v_payload #>> '{target,consumer,consumerAddress}',
		ofclhrchy = v_target_officehierarchy_id::int,
		trffctgry = v_payload #>> '{target,consumer,tariffCode}',
		snctndloadunit = v_payload #>> '{target,consumer,sanctionedLoadUnit}',
		snctndload = (v_payload #>> '{target,consumer,sanctionedLoad}')::numeric,
		--instltype = v_payload #>> '{target,consumer,consumerConnectionType}',
		-- nethrchy = v_target_nethierarchy_id,
		nwdvccode = array_to_string(v_target_net, '/')
		WHERE id = v_source_meter.id;
 
	UPDATE meterinstallation
		SET
		consumno = p_source_consumer_no,
		consumername = v_payload #>> '{source,consumer,consumerName}',
		instladds = v_payload #>> '{source,consumer,consumerAddress}',
		ofclhrchy = v_source_officehierarchy_id::int,
		trffctgry = v_payload #>> '{source,consumer,tariffCode}',
		snctndloadunit = v_payload #>> '{source,consumer,sanctionedLoadUnit}',
		snctndload = (v_payload #>> '{source,consumer,sanctionedLoad}')::numeric,
		--instltype = v_payload #>> '{source,consumer,consumerConnectionType}',
		-- nethrchy = v_source_nethierarchy_id,
		nwdvccode = array_to_string(v_source_net, '/')
		WHERE id = v_target_meter.id;
		
	--update public.meter_swap_logs msl set statusremarks = 'Success', changes = v_target_changes, updatedat = now() where id = swap_target_meter_id;
	
    PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => 'Success',
		p_log_id => null,
		p_changes => v_source_changes
    );
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, 'Success';
           --v_payload_next_id::text, p_fullpayload;
            RETURN;

 
-- Log Failed
EXCEPTION WHEN OTHERS THEN
	 PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => LEFT('Failed: ' || SQLERRM, 200),
		p_log_id => null,
		p_changes => null
	);    
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, LEFT('Failed: ' || SQLERRM, 200);
    RETURN;
END;
$BODY$;


CREATE OR REPLACE FUNCTION public.process_meter_change(
	p_operation character varying,
	p_source_mtrno character varying,
	p_target_mtrno character varying,
	p_source_consumer_no character varying,
	p_target_consumer_no character varying,
	p_entityid character varying DEFAULT NULL::character varying,
	p_fullpayload text DEFAULT NULL::text)
    RETURNS TABLE(transactionid character varying, payload text, operationtype character varying, statusremarks text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
DECLARE
    v_source_meter RECORD;
	--v_target_meter_id INT;
	swap_transaction_id int;
	v_changes text;
BEGIN
 
    select id INTO swap_transaction_id
	from public.meter_swap_logs msl
	where entityid = p_entityid and lower(operation) = lower(p_operation)
	and (msl.statusremarks ilike 'Received' or msl.statusremarks ilike 'Success');
 
	IF swap_transaction_id IS not NULL THEN
		RAISE EXCEPTION 'Request already exist for Transaction Id %', p_entityid;
    END IF;
 
    --check if meters exists
    SELECT meterinstallation.* INTO v_source_meter FROM meterinstallation
    WHERE lower(trim(mtrno)) = lower(trim(p_source_mtrno)) and lower(trim(consumno)) = lower(trim(p_source_consumer_no));
 
    IF v_source_meter.id IS NULL THEN RAISE EXCEPTION 'Source Meter number % and consumer_no % pair does not exist', p_source_mtrno, p_source_consumer_no;
    END IF;
 
	v_changes := 'mtrno: ' || v_source_meter.mtrno || ' -> ' || p_target_mtrno ;
 
	UPDATE meterinstallation
		SET
		mtrno = p_target_mtrno
		WHERE id = v_source_meter.id;
    PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => 'Success',
		p_log_id => null,
		p_changes => v_changes
    );
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, 'Success';
            RETURN;
 
EXCEPTION WHEN OTHERS THEN
	 PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => LEFT('Failed: ' || SQLERRM, 200),
		p_log_id => null,
		p_changes => null
	);    
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, LEFT('Failed: ' || SQLERRM, 200);
    RETURN;
 
END;
$BODY$;


CREATE OR REPLACE FUNCTION public.process_single_consumer(
	p_operation character varying,
	p_source_mtrno character varying,
	p_target_mtrno character varying,
	p_source_consumer_no character varying,
	p_target_consumer_no character varying,
	p_entityid character varying DEFAULT NULL::character varying,
	p_fullpayload text DEFAULT NULL::text)
    RETURNS TABLE(transactionid character varying, payload text, operationtype character varying, statusremarks text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1000

AS $BODY$
DECLARE
    v_source_meter RECORD;
	--v_target_meter_id INT;
 
	v_payload jsonb;
	v_source_officehierarchy text;
    v_target_officehierarchy text;
	v_source_nethierarchy text;
    v_target_nethierarchy text;
 
    v_source_officehierarchy_id TEXT;
    v_target_officehierarchy_id TEXT;
    v_source_nethierarchy_id TEXT;
    v_target_nethierarchy_id TEXT;
	swap_target_meter_id int;
	swap_transaction_id int;
	v_new TEXT[];
	v_source_net TEXT[];
	v_target_net TEXT[];
	v_changes text;
BEGIN
 
	v_payload := p_fullpayload::jsonb;
    select id INTO swap_transaction_id
	from public.meter_swap_logs msl
	where entityid = p_entityid and lower(operation) = lower(p_operation)
	and (msl.statusremarks ilike 'Received' or msl.statusremarks ilike 'Success');
 
	IF swap_transaction_id IS not NULL THEN
		RAISE EXCEPTION 'Request already exist for Transaction Id %', p_entityid;
    END IF;
 
    -- check if meters exists
    SELECT meterinstallation.* INTO v_source_meter FROM meterinstallation
    WHERE lower(trim(mtrno)) = lower(trim(p_source_mtrno)) and lower(trim(consumno)) = lower(trim(p_source_consumer_no)) limit 1;
 
    IF v_source_meter.id IS NULL THEN RAISE EXCEPTION 'Source Meter number % and consumer_no % pair does not exist', p_source_mtrno, p_source_consumer_no;
    END IF;
 
	--check if hierarchy exist
	v_new := string_to_array(v_payload #>> '{source,consumer,OfficeHierarchy}', '$$');
	v_source_officehierarchy := lower(array_to_string(v_new, '$'));
 
	v_new := string_to_array(v_payload #>> '{target,consumer,OfficeHierarchy}', '$$');
	v_target_officehierarchy := lower(array_to_string(v_new, '$'));
 
    SELECT id INTO v_source_officehierarchy_id FROM hierarchy WHERE hash = md5(v_source_officehierarchy) LIMIT 1;
 
	SELECT id INTO v_target_officehierarchy_id FROM hierarchy WHERE hash = md5(v_target_officehierarchy) LIMIT 1;
 
	IF v_source_officehierarchy_id IS NULL THEN RAISE EXCEPTION 'Source Office Hierarchy % does not exist', v_source_officehierarchy;
    END IF;
 
	IF v_target_officehierarchy_id IS NULL THEN RAISE EXCEPTION 'Target Office Hierarchy % does not exist', v_target_officehierarchy;
    END IF;
 
	v_source_net := string_to_array(v_payload #>> '{source,consumer,NetworkHierarchy}', '$$');
	 v_source_nethierarchy := array_to_string(v_source_net, '|') || '|';
 
	 v_target_net := string_to_array(v_payload #>> '{target,consumer,NetworkHierarchy}', '$$');
	 v_target_nethierarchy := array_to_string(v_target_net, '|') || '|';

 
    -- Process hierarchy
    SELECT id INTO v_source_nethierarchy_id FROM network_hierarchy WHERE hash = md5(v_source_nethierarchy) LIMIT 1;
 
	SELECT id INTO v_target_nethierarchy_id FROM network_hierarchy WHERE hash = md5(v_target_nethierarchy) LIMIT 1;
 
	IF v_source_nethierarchy_id IS NULL THEN RAISE EXCEPTION 'Source Network Hierarchy % does not exist', v_source_nethierarchy;
    END IF;
 
	IF v_target_nethierarchy_id IS NULL THEN RAISE EXCEPTION 'Target Network Hierarchy % does not exist', v_target_nethierarchy;
    END IF;
 
	v_changes :=
		'consumerNumber: ' || v_source_meter.consumno || ' -> ' || p_target_consumer_no || E'\n' ||
		'consumerName: ' || v_source_meter.consumername || ' -> ' || (v_payload #>> '{target,consumer,consumerName}') || E'\n' ||
		'consumerAddress: ' || v_source_meter.instladds || ' -> ' || (v_payload #>> '{target,consumer,consumerAddress}') || E'\n' ||
		'ofclhrchy: ' || v_source_meter.ofclhrchy::text || ' -> ' || v_target_officehierarchy_id || E'\n' ||
		'nwdvccode: ' || v_source_meter.nwdvccode || ' -> ' || array_to_string(v_target_net, '/') || E'\n' ||
		'nethrchy: ' || v_source_meter.nethrchy || ' -> ' || v_target_nethierarchy_id || E'\n' ||
		'tariffCode: ' || v_source_meter.trffctgry || ' -> ' || (v_payload #>> '{target,consumer,tariffCode}') || E'\n' ||
		--'consumerConnectionType: ' || v_source_meter.instltype || ' -> ' || (v_payload #>> '{target,consumer,consumerConnectionType}') || E'\n' ||
		'sanctionedLoadUnit: ' || v_source_meter.snctndloadunit || ' -> ' || (v_payload #>> '{target,consumer,sanctionedLoadUnit}') || E'\n' ||
		'sanctionedLoad: ' || v_source_meter.snctndload || ' -> ' || (v_payload #>> '{target,consumer,sanctionedLoad}');
 
	UPDATE meterinstallation
		SET
		consumno = p_target_consumer_no,
		consumername = v_payload #>> '{target,consumer,consumerName}',
		instladds = v_payload #>> '{target,consumer,consumerAddress}',
		ofclhrchy = v_target_officehierarchy_id::int,
		trffctgry = v_payload #>> '{target,consumer,tariffCode}',
		snctndloadunit = v_payload #>> '{target,consumer,sanctionedLoadUnit}',
		snctndload = (v_payload #>> '{target,consumer,sanctionedLoad}')::numeric,
		--instltype = v_payload #>> '{target,consumer,consumerConnectionType}',
		 nethrchy = v_target_nethierarchy_id::numeric,
		nwdvccode = array_to_string(v_target_net, '/')
		WHERE id = v_source_meter.id;
    PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => 'Success',
		p_log_id => null,
		p_changes => v_changes
    );
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, 'Success';
           --v_payload_next_id::text, p_fullpayload;
            RETURN;

 
-- Log Failed
EXCEPTION WHEN OTHERS THEN
	 PERFORM upsert_meter_swap_log(
		p_entityid => p_entityid,
		p_operation => p_operation,
		p_source_consumer_no => p_source_consumer_no,
		p_source_meter_no => p_source_mtrno,
		p_target_consumer_no => p_target_consumer_no,
		p_target_meter_no => p_target_mtrno,
		p_fullpayload => p_fullpayload,
		p_statusremarks => LEFT('Failed: ' || SQLERRM, 200),
		p_log_id => null,
		p_changes => null
	);    
 
    RETURN QUERY
    SELECT p_entityid, p_fullpayload, p_operation, LEFT('Failed: ' || SQLERRM, 200);
    RETURN;
END;
$BODY$;