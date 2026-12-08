CREATE OR REPLACE FUNCTION upsert_old_meter_details(p_data jsonb)
RETURNS jsonb
LANGUAGE plpgsql
AS
$$
DECLARE
    v_id integer;
    v_status text;
BEGIN

    INSERT INTO oldmeterdetails
    (
        consumno,
        mtrno,
        newmtrno,
        newmtrinstldate,
        lastrdngdate,
        rfc,
        remark,
        oldmetermake,
        oldmeterstatus,
        createddate,
        createdby
    )
    VALUES
    (
        p_data->>'consumerNumber',
        p_data->>'oldMeterNumber',
        p_data->>'meterNumber',
        (p_data->>'installationDate')::timestamp,
        NULLIF(p_data->>'lastReadingDate','')::timestamp,
        p_data->>'reasonForChange',
        p_data->>'oldMeterRemarks',
        p_data->>'oldMeterMake',
        p_data->>'oldMeterStatus',
        now(),
        NULLIF(p_data->>'createdBy','')::integer
    )

    ON CONFLICT
    (
        mtrno,
        consumno,
        newmtrno
    )
    DO UPDATE
    SET
        lastrdngdate = EXCLUDED.lastrdngdate,
        rfc = EXCLUDED.rfc,
        remark = EXCLUDED.remark,
        oldmetermake = EXCLUDED.oldmetermake,
        oldmeterstatus = EXCLUDED.oldmeterstatus,
        updated_at = now()

    RETURNING id
    INTO v_id;

    v_status :=
        CASE
            WHEN EXISTS
            (
                SELECT 1
                FROM oldmeterdetails
                WHERE id = v_id
                  AND createddate >= now() - interval '1 second'
            )
            THEN 'INSERTED'
            ELSE 'UPDATED'
        END;

    RETURN jsonb_build_object(
        'id', v_id,
        'oldMeterNumber', p_data->>'oldMeterNumber',
        'newMeterNumber', p_data->>'meterNumber',
        'status', v_status
    );

END;
$$;


ALTER TABLE oldmeterdetails
ADD CONSTRAINT uq_oldmeterdetails
UNIQUE
(
    mtrno,
    consumno,
    newmtrno,
    newmtrinstldate
);