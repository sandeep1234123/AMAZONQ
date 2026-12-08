-- $1 is a comma-separated consumer-number string passed as a bound parameter.
-- Returns every meterinstallation row for each consumer, including selected extension fields.

WITH input_consumers AS (
    SELECT DISTINCT trim(value) AS consumno
    FROM unnest(string_to_array($1, ',')) AS value
    WHERE trim(value) <> ''
)
SELECT
    mi.id,
    mi.mtrno,
    mi.consumno,
    mi.createddate,
    mi.instltype,
    mi.extension::jsonb ->> 'consumerNameKyc'      AS consumer_name_kyc,
    mi.extension::jsonb ->> 'source'               AS source,
    mi.extension::jsonb ->> 'TownName'             AS town_name,
    mi.extension::jsonb ->> 'District'             AS district,
    mi.extension::jsonb ->> 'VillageName'          AS village_name,
    mi.extension::jsonb ->> 'HabitationCode'       AS habitation_code,
    mi.extension::jsonb ->> 'SealingCertificateNo' AS sealing_certificate_no,
    mi.extension::jsonb ->> 'consumerType'         AS consumer_type,
    mi.extension::jsonb ->> 'isSMToSM'             AS is_sm_to_sm,
    mi.extension::jsonb ->> 'isSolar'              AS is_solar,
    mi.extension::jsonb ->> 'mobileNumberKyc'      AS mobile_number_kyc,
    mi.extension::jsonb ->> 'idTypeCdKyc'           AS id_type_cd_kyc,
    mi.extension::jsonb ->> 'perIdNbrKyc'           AS per_id_nbr_kyc,
    mi.extension::jsonb ->> 'applicationId'         AS application_id,
    CASE
        WHEN COALESCE(mi.extension::jsonb, '{}'::jsonb) ? 'source'
            THEN 'AVAILABLE'
        ELSE 'MISSING'
    END AS source_status,
    mi.extension
FROM meterinstallation mi
JOIN input_consumers ic
  ON mi.consumno::text = ic.consumno
ORDER BY mi.consumno, mi.createddate DESC NULLS LAST, mi.mtrno;
