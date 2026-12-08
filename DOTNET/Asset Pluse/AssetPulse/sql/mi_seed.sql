-- ============================================================
-- AssetPulse — MI Sync Console Seed Data
-- Generates 500 meter_installation + communication_log rows
-- ============================================================

DO $$
DECLARE
    i               INT;
    v_id            VARCHAR;
    v_cl_id         VARCHAR;
    v_meter_no      VARCHAR;
    v_install_types VARCHAR[] := ARRAY['DT','HTCT','WC','LTCT'];
    v_lifecycles    VARCHAR[] := ARRAY['inventory','installed','replaced'];
    v_sync_statuses VARCHAR[] := ARRAY['synced','pending','failed'];
    v_zones         VARCHAR[] := ARRAY['Jaipur','Jodhpur','Kota','Ajmer','Bikaner'];
    v_circles       VARCHAR[][] := ARRAY[
        ARRAY['JCC-North','JCC-South','JCC-East'],
        ARRAY['JDC-North','JDC-South'],
        ARRAY['KTC-Central','KTC-East'],
        ARRAY['AJC-North','AJC-South'],
        ARRAY['BKC-North','BKC-South']
    ];
    v_divisions     VARCHAR[] := ARRAY['XEN_CD-7_JCC','XEN_CD-8_JCC','XEN_CD-9_JDC','XEN_CD-10_KTC','XEN_CD-11_AJC'];
    v_subdivisions  VARCHAR[] := ARRAY['AEN_G-IV_JHOTWARA','AEN_G-V_MANSAROVAR','AEN_G-VI_VAISHALI','AEN_G-VII_SANGANER','AEN_G-VIII_TONK'];
    v_substations   VARCHAR[] := ARRAY[
        '33/11KV KARDHANI SUBSTATION','33/11KV MANSAROVAR SUBSTATION',
        '33/11KV VAISHALI SUBSTATION','33/11KV SANGANER SUBSTATION',
        '33/11KV TONK ROAD SUBSTATION','33/11KV SITAPURA SUBSTATION',
        '33/11KV MALVIYA NAGAR SUBSTATION','33/11KV JAGATPURA SUBSTATION'
    ];
    v_events        VARCHAR[] := ARRAY['Initial Sync','NSC','MCO','Attribute Change','Internal Update'];
    v_channels      VARCHAR[] := ARRAY['WFM','CIS','SAP','MDM','Manual'];
    v_consumers     VARCHAR[] := ARRAY[
        'TESTSolarmeter1','Rajesh Kumar','Sunita Devi','Mohan Lal','Priya Sharma',
        'Vikram Singh','Anita Gupta','Suresh Yadav','Kavita Joshi','Ramesh Patel',
        'Deepak Verma','Neha Agarwal','Amit Tiwari','Pooja Mishra','Sanjay Dubey'
    ];
    v_targets       VARCHAR[] := ARRAY['Asset','MI','Consumer','SPM'];
    v_operations    VARCHAR[] := ARRAY['InitialSync','NSC','MCO','AttributeChange','InternalUpdate'];
    v_na_map        JSONB := '{
        "Asset":    ["NSC","MCO"],
        "SPM":      ["InitialSync","InternalUpdate"],
        "Consumer": ["InternalUpdate"],
        "MI":       []
    }';
    v_zone_idx      INT;
    v_lifecycle     VARCHAR;
    v_sync_status   VARCHAR;
    v_install_type  VARCHAR;
    v_installed_on  TIMESTAMP;
    v_target        VARCHAR;
    v_operation     VARCHAR;
    v_cl_status     VARCHAR;
    v_na_ops        JSONB;
    v_failed_exists BOOLEAN;
    v_pending_exists BOOLEAN;
BEGIN
    FOR i IN 1..500 LOOP
        v_id           := 'mi_' || LPAD(i::VARCHAR, 6, '0');
        v_meter_no     := (10000000 + i * 7 + (i % 13) * 100)::VARCHAR;
        v_install_type := v_install_types[1 + (i % 4)];
        v_zone_idx     := 1 + (i % 5);
        v_lifecycle    := v_lifecycles[1 + (i % 3)];
        v_installed_on := NOW() - ((i % 180) || ' days')::INTERVAL - ((i % 24) || ' hours')::INTERVAL;

        INSERT INTO assetpulse.meter_installation (
            id, meter_no, install_type, consumer_name, consumer_no,
            dt_code, dt_name, zone, circle, division, sub_division, substation,
            installed_on, lifecycle_stage, overall_sync_status, last_event,
            created_by, approved_by, source_channel, created_on, last_modified_on
        ) VALUES (
            v_id,
            v_meter_no,
            v_install_type,
            v_consumers[1 + (i % array_length(v_consumers,1))],
            CASE WHEN i % 5 = 0 THEN '' ELSE 'KNO' || LPAD((100000 + i)::VARCHAR, 8, '0') END,
            (1000000000 + i * 3)::VARCHAR,
            'DT-' || LPAD(i::VARCHAR, 5, '0'),
            v_zones[v_zone_idx],
            v_circles[v_zone_idx][1 + (i % array_length(v_circles[v_zone_idx],1))],
            v_divisions[1 + (i % 5)],
            v_subdivisions[1 + (i % 5)],
            v_substations[1 + (i % 8)],
            v_installed_on,
            v_lifecycle,
            'pending',  -- will be updated after communication_log insert
            v_events[1 + (i % 5)],
            CASE WHEN i % 3 = 0 THEN 'admin' WHEN i % 3 = 1 THEN 'user1' ELSE 'user2' END,
            CASE WHEN i % 2 = 0 THEN 'approver1' ELSE NULL END,
            v_channels[1 + (i % 5)],
            v_installed_on,
            CASE WHEN i % 4 = 0 THEN v_installed_on + INTERVAL '1 hour' ELSE NULL END
        ) ON CONFLICT (id) DO NOTHING;

        -- Insert communication_log rows for each target x operation
        v_failed_exists  := FALSE;
        v_pending_exists := FALSE;

        FOREACH v_target IN ARRAY v_targets LOOP
            v_na_ops := v_na_map -> v_target;
            FOREACH v_operation IN ARRAY v_operations LOOP
                v_cl_id := 'cl_' || v_id || '_' || LOWER(v_target) || '_' || LOWER(v_operation);

                IF v_na_ops @> to_jsonb(v_operation) THEN
                    v_cl_status := 'not_applicable';
                ELSE
                    -- Distribute statuses realistically
                    v_cl_status := CASE
                        WHEN (i + hashtext(v_target || v_operation)) % 10 < 6 THEN 'synced'
                        WHEN (i + hashtext(v_target || v_operation)) % 10 < 8 THEN 'pending'
                        ELSE 'failed'
                    END;
                END IF;

                IF v_cl_status = 'failed'  THEN v_failed_exists  := TRUE; END IF;
                IF v_cl_status = 'pending' THEN v_pending_exists := TRUE; END IF;

                INSERT INTO assetpulse.communication_log (
                    id, meter_installation_id, target_system, operation, status,
                    failure_reason, retry_count, retry_limit,
                    request_payload, response_payload, http_status, latency_ms, last_attempt, created_on
                ) VALUES (
                    v_cl_id, v_id, v_target, v_operation, v_cl_status,
                    CASE WHEN v_cl_status = 'failed' THEN
                        CASE (i % 4)
                            WHEN 0 THEN 'CIS gateway timeout'
                            WHEN 1 THEN 'Circle Code missing for row 1'
                            WHEN 2 THEN 'Duplicate meter number'
                            ELSE 'SPM endpoint unreachable'
                        END
                    ELSE NULL END,
                    CASE WHEN v_cl_status = 'failed' THEN (i % 3) ELSE 0 END,
                    3,
                    CASE WHEN v_cl_status != 'not_applicable' THEN
                        '{"data":{"type":"mi_sync","attributes":{"meterNo":"' || v_meter_no || '","targetSystem":"' || v_target || '","operation":"' || v_operation || '"}}}'
                    ELSE NULL END,
                    CASE WHEN v_cl_status = 'synced' THEN
                        '{"status":200,"accepted_rows":1,"rejected_rows":0,"timestamp":"' || v_installed_on::VARCHAR || '"}'
                    WHEN v_cl_status = 'failed' THEN
                        '{"status":500,"accepted_rows":0,"rejected_rows":1,"error":"Sync failed","timestamp":"' || v_installed_on::VARCHAR || '"}'
                    WHEN v_cl_status = 'pending' THEN
                        '{"status":202,"message":"Queued for processing"}'
                    ELSE NULL END,
                    CASE v_cl_status WHEN 'synced' THEN 200 WHEN 'failed' THEN 500 WHEN 'pending' THEN 202 ELSE NULL END,
                    CASE WHEN v_cl_status != 'not_applicable' THEN (50 + (i % 500))::DOUBLE PRECISION ELSE NULL END,
                    CASE WHEN v_cl_status != 'not_applicable' THEN v_installed_on + INTERVAL '5 minutes' ELSE NULL END,
                    v_installed_on
                ) ON CONFLICT (meter_installation_id, target_system, operation) DO NOTHING;
            END LOOP;
        END LOOP;

        -- Update overall_sync_status based on communication_log
        v_sync_status := CASE
            WHEN v_failed_exists  THEN 'failed'
            WHEN v_pending_exists THEN 'pending'
            ELSE 'synced'
        END;

        UPDATE assetpulse.meter_installation
        SET overall_sync_status = v_sync_status
        WHERE id = v_id;

    END LOOP;
END;
$$;
