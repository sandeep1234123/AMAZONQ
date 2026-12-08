CREATE OR REPLACE FUNCTION public.get_initialmastersync_data(
    p_limit integer DEFAULT 100,
    p_offset integer DEFAULT 0
)
RETURNS TABLE
(
    requestid text,
    accountid text,
    consumername text,
    address1 text,
    address2 text,
    address3 text,
    pincode text,
    mobilenumber text,
    email text,
    meternumber text,
    metermake text,
    metertype text,
    meterinstalldate timestamp,
    connectiondate timestamp,
    load text,
    loadunit text,
    supplytypecode text,
    multiplyingfactor text,
    tariff text,
    divisioncode text,
    subdivisioncode text,
    feedercode text,
    dtrcode text,
    substationcode text,
    latitude text,
    longitude text,
    consumertype text,
    connectiontype text,
    status text,
    source text
)
LANGUAGE plpgsql
AS
$$
BEGIN
    RETURN QUERY
    WITH project_source AS
    (
        SELECT
            CASE
                WHEN LOWER(prjctname) LIKE '%kesco%' THEN 'UPPCL'
                WHEN LOWER(prjctname) LIKE '%dvvnl%' THEN 'UPPCL'
                WHEN LOWER(prjctname) LIKE '%puvvnl%' THEN 'UPCCL'
                ELSE 'UNKNOWN'
            END AS source_name
        FROM project
        LIMIT 1
    ),
    meter_data AS
    (
        SELECT DISTINCT ON (m.consumno)
               m.consumno,
               m.latitude AS mi_latitude,
               m.longitude AS mi_longitude
        FROM meterinstallation m
        ORDER BY m.consumno
    )
    SELECT
        ims.requestid::text,
        ims.accountid::text,
        ims.consumername::text,
        ims.address1::text,
        ims.address2::text,
        ims.address3::text,
        ims.postcode::text AS pincode,
        ims.mobilenumber::text,
        ims.email::text,
        ims.metersrno::text AS meternumber,
        ims.metermake::text,
        ims.metertype::text,
        ims.meterinstalldate,
        ims.customerentrydate AS connectiondate,
        ims.sanctionedload::text AS load,
        ims.loadunit::text,
        ims.supplytypecode::text,
        ims.multiplyingfactor::text,
        ims.rateschedule::text AS tariff,
        ims.divisioncode::text,
        ims.subdivcode::text AS subdivisioncode,
        ims.feedercode::text,
        ims.dtrcode::text,
        ims.substaioncode::text AS substationcode,
        md.mi_latitude::text AS latitude,
        md.mi_longitude::text AS longitude,
        ims.consumertype::text,
        ims.connectionstatus::text AS connectiontype,
        ims.status::text,
        ps.source_name::text AS source
    FROM public.initialmastersync ims
    LEFT JOIN meter_data md
        ON md.consumno = ims.accountid
    CROSS JOIN project_source ps
    WHERE ims.sync1remarks = 'ASSET'
      AND ims.sync1 = 'UPDATED'
      AND ims.sync5 IS NULL
    ORDER BY ims.requestid
    LIMIT p_limit
    OFFSET p_offset;
END;
$$;