CREATE OR REPLACE FUNCTION public.fn_install_device(
	p_request jsonb)
    RETURNS jsonb
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE

-- request identifiers
v_request_id UUID;
v_timestamp TIMESTAMP;

-- installation data
v_installation_type VARCHAR;
v_installation_datetime TIMESTAMP;
v_latitude NUMERIC;
v_longitude NUMERIC;

-- hierarchy codes
v_zone_code VARCHAR;
v_circle_code VARCHAR;
v_division_code VARCHAR;
v_subdivision_code VARCHAR;

v_substation_code VARCHAR;
v_feeder_code VARCHAR;
v_dt_code VARCHAR;

-- device details
v_consumer VARCHAR;
v_meter_serial VARCHAR;
v_gateway_serial VARCHAR;
v_nic_imei VARCHAR;

-- resolved ids
v_ofc_id INT;
v_net_id INT;
v_device_type_id SMALLINT;
v_installation_type_id SMALLINT;

v_device_id BIGINT;

v_response JSONB;

BEGIN

/* -------------------------
Extract request identifiers
--------------------------*/

v_request_id := (p_request->>'id')::uuid;
v_timestamp := (p_request->>'timestamp')::timestamp;

/* -------------------------
Check duplicate request
--------------------------*/

IF EXISTS (
    SELECT 1
    FROM device_installation_log
    WHERE request_id = v_request_id
)
THEN
    RETURN jsonb_build_object(
        'success', false,
        'message', 'Duplicate request already processed'
    );
END IF;

/* -------------------------
Extract main fields
--------------------------*/

v_installation_type := p_request->>'installationType';
v_installation_datetime := (p_request->>'installationDateTime')::timestamp;
v_latitude := (p_request->>'latitude')::numeric;
v_longitude := (p_request->>'longitude')::numeric;

/* -------------------------
Extract hierarchy
--------------------------*/

v_zone_code := p_request->'location'->>'zoneCode';
v_circle_code := p_request->'location'->>'circleCode';
v_division_code := p_request->'location'->>'divisionCode';
v_subdivision_code := p_request->'location'->>'subDivisionCode';

v_substation_code := p_request->'location'->>'substationCode';
v_feeder_code := p_request->'location'->>'feederCode';
v_dt_code := p_request->'location'->>'dtCode';

/* -------------------------
Extract device
--------------------------*/

v_consumer := p_request->'deviceDetails'->>'consumerNumber';
v_meter_serial := p_request->'deviceDetails'->>'meterSerialNumber';
v_gateway_serial := p_request->'deviceDetails'->>'gatewaySerialNumber';
v_nic_imei := p_request->'deviceDetails'->>'nicCardImei';

/* -------------------------
Resolve hierarchy
--------------------------*/

SELECT id
INTO v_ofc_id
FROM hierarchy
WHERE l1 = v_zone_code
AND l2 = v_circle_code
AND l3 = v_division_code
AND l4 = v_subdivision_code
LIMIT 1;

SELECT id
INTO v_net_id
FROM network_hierarchy
WHERE l1 = v_substation_code
AND l2 = v_feeder_code
AND l3 = v_dt_code
LIMIT 1;

/* -------------------------
Determine device type
--------------------------*/

IF v_installation_type = 'Smart NIC' THEN
    SELECT id INTO v_device_type_id
    FROM device_type_master
    WHERE device_type = 'smart_nic';
ELSE
    SELECT id INTO v_device_type_id
    FROM device_type_master
    WHERE device_type = 'gateway';
END IF;

/* -------------------------
Insert device
--------------------------*/

INSERT INTO device_master
(
device_type_id,
serial_number,
imei,
device_status_id
)
VALUES
(
v_device_type_id,
COALESCE(v_meter_serial, v_gateway_serial),
v_nic_imei,
1
)
RETURNING id INTO v_device_id;

/* -------------------------
Resolve installation type
--------------------------*/

SELECT id
INTO v_installation_type_id
FROM installation_type_master
WHERE installation_type_name = v_installation_type;

/* -------------------------
Insert installation
--------------------------*/

INSERT INTO device_installation
(
device_id,
consumerno,
ofclhrchy,
nethrchy,
installation_datetime,
latitude,
longitude,
installation_type_id,
installation_status_id
)
VALUES
(
v_device_id,
v_consumer,
v_ofc_id,
v_net_id,
v_installation_datetime,
v_latitude,
v_longitude,
v_installation_type_id,
1
);

/* -------------------------
Prepare response
--------------------------*/

v_response :=
jsonb_build_object(
'success', true,
'deviceId', v_device_id,
'requestId', v_request_id
);

/* -------------------------
Log request
--------------------------*/

INSERT INTO device_installation_log
(
request_id,
request_timestamp,
request_payload,
response_payload
)
VALUES
(
v_request_id,
v_timestamp,
p_request,
v_response
);

RETURN v_response;

END;
$BODY$;




-- SELECT fn_install_device(
-- '{
-- "id":"b7d24c90-0e63-4d30-9a22-bbbf53e47d0f",
-- "timestamp":"2026-04-04T15:20:00",
-- 
-- "installationType":"Smart NIC",
-- "installationDateTime":"2026-01-31 10:34:00",
-- "latitude":26.8882183,
-- "longitude":76.57665,
-- 
-- "location":{
-- "zoneCode":"JPR",
-- "circleCode":"2103000",
-- "divisionCode":"2103500",
-- "subDivisionCode":"2103530",
-- "substationCode":"479",
-- "feederCode":"1015039",
-- "dtCode":"1015039146"
-- },
-- 
-- "device":{
-- "consumerNumber":"210353007498",
-- "meterSerialNumber":"22159070",
-- "nicCardImei":"352713373518754"
-- }
-- }'::jsonb
-- );
-- 
-- 
-- 
-- SELECT fn_install_device(
-- '{
-- "id":"3c7d9a14-2c9a-4f9b-9e1c-2e0c5d3c11aa",
-- "timestamp":"2026-04-04T15:25:00",
-- 
-- "installationType":"Gateway",
-- "installationDateTime":"2025-11-10 15:36:00",
-- "latitude":26.9103883,
-- "longitude":75.73491,
-- 
-- "location":{
-- "zoneCode":"JPR",
-- "circleCode":"2104000",
-- "divisionCode":"2104100",
-- "subDivisionCode":"2104140",
-- "substationCode":"594",
-- "feederCode":"1029097",
-- "dtCode":"1029097012"
-- },
-- 
-- "device":{
-- "gatewaySerialNumber":"16179015"
-- }
-- }'::jsonb
-- );