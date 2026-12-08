CREATE OR REPLACE   FUNCTION upsert_meter_installation(p_data jsonb)
RETURNS jsonb
LANGUAGE plpgsql
AS
$$
DECLARE
    v_id integer;
BEGIN

    ------------------------------------------------
    -- UPDATE EXISTING INSTALLATION
    ------------------------------------------------
    IF COALESCE((p_data->>'isInserted')::int, 0) = 0 THEN

        UPDATE meterinstallation
        SET
            consumno = p_data->>'consumerNumber',
            instltype = p_data->>'installationType',
            instldate = (p_data->>'installationDate')::timestamp,
            instledby = p_data->>'installedBy',
            instladds = p_data->>'installationAddress',
            instlrmk = p_data->>'installationRemark',
            snctndload = NULLIF(p_data->>'sanctionedLoad','')::numeric,
            trffctgry = p_data->>'tariffCategory',
            isprepaid = NULLIF(p_data->>'isPrePaid','')::boolean,
            rechgamt = NULLIF(p_data->>'rechargeAmount','')::numeric,
            latitude = NULLIF(p_data->>'latitude','')::numeric,
            longitude = NULLIF(p_data->>'longitude','')::numeric,
            nwdvccode = p_data->>'networkDeviceCode',
            pole = p_data->>'pole',
            ofclhrchy = NULLIF(p_data->>'ofclHrchy','')::integer,
            nop = p_data->>'natureOfPremises',
            consumername = p_data->>'consumerName',
            mf = NULLIF(p_data->>'mf','')::numeric,
            ctratio = p_data->>'ctRatio',
            ptratio = p_data->>'ptRatio',
            externalctratio = p_data->>'externalCTRatio',
            externalptratio = p_data->>'externalPTRatio',
            extension = p_data->>'extension',
            meteringmode = p_data->>'meteringMode',
            nethrchy = NULLIF(p_data->>'netHrchy','')::integer,
            updated_at = now()
        WHERE mtrno = p_data->>'meterNumber'
        RETURNING id INTO v_id;

        RETURN jsonb_build_object(
            'id', COALESCE(v_id, 0),
            'meterNumber', p_data->>'meterNumber',
            'consumerNumber', p_data->>'consumerNumber',
            'status',
            CASE
                WHEN v_id IS NULL THEN 'NOT_UPDATED'
                ELSE 'UPDATED'
            END
        );

    END IF;

    ------------------------------------------------
    -- INSERT NEW INSTALLATION
    ------------------------------------------------

    INSERT INTO meterinstallation
    (
        consumno,
        mtrno,
        instltype,
        instldate,
        instledby,
        instladds,
        instlrmk,
        snctndload,
        trffctgry,
        isprepaid,
        rechgamt,
        latitude,
        longitude,
        nwdvccode,
        pole,
        ofclhrchy,
        nop,
        createddate,
        createdby,
        consumername,
        mf,
        ctratio,
        ptratio,
        externalctratio,
        externalptratio,
        extension,
        meteringmode,
        nethrchy
    )
    VALUES
    (
        p_data->>'consumerNumber',
        p_data->>'meterNumber',
        p_data->>'installationType',
        (p_data->>'installationDate')::timestamp,
        p_data->>'installedBy',
        p_data->>'installationAddress',
        p_data->>'installationRemark',
        NULLIF(p_data->>'sanctionedLoad','')::numeric,
        p_data->>'tariffCategory',
        NULLIF(p_data->>'isPrePaid','')::boolean,
        NULLIF(p_data->>'rechargeAmount','')::numeric,
        NULLIF(p_data->>'latitude','')::numeric,
        NULLIF(p_data->>'longitude','')::numeric,
        p_data->>'networkDeviceCode',
        p_data->>'pole',
        NULLIF(p_data->>'ofclHrchy','')::integer,
        p_data->>'natureOfPremises',
        now(),
        NULLIF(p_data->>'createdBy','')::integer,
        p_data->>'consumerName',
        NULLIF(p_data->>'mf','')::numeric,
        p_data->>'ctRatio',
        p_data->>'ptRatio',
        p_data->>'externalCTRatio',
        p_data->>'externalPTRatio',
        p_data->>'extension',
        p_data->>'meteringMode',
        NULLIF(p_data->>'netHrchy','')::integer
    )
    RETURNING id INTO v_id;

    RETURN jsonb_build_object(
        'id', v_id,
        'meterNumber', p_data->>'meterNumber',
        'consumerNumber', p_data->>'consumerNumber',
        'status', 'INSERTED'
    );

END;
$$;


--select * from public.process_meter_installation_details
--('{"ConsumerUAN":null,"MeterRole":1,"MeterRoleId":1,"ServiceConnectionId":null,"IsInserted":0,"ConsumerNumber":"210413008191","MeterNumber":"25672394","InstallationType":"WC Meter","NatureOfPremises":"Residential","InstallationDate":"2026-04-08T17:19:11.523+05:30","InstalledBy":"RADHEYSHYAM YADAV","InstallationAddress":"D-451 JAGDAMBA NAGARJAIPUR","InstallationRemark":null,"SanctionedLoad":6,"TariffCategory":null,"IsPrePaid":false,"RechargeAmount":0,"Readingdate":"2026-04-08T17:19:11.523+05:30","Source":"WFM","Latitude":26.879975,"Longitude":75.718575,"Pole":null,"NetworkDeviceCode":"592/2266202/2266202009","OfficeHierarchy":"JPR/2104000/2104100/2104130","MeterInitialReadings":[{"ReadingType":"readingkW","ReadingValue":0,"ReadingUnit":null},{"ReadingType":"readingkWh","ReadingValue":0,"ReadingUnit":null},{"ReadingType":"readingkVAh","ReadingValue":0,"ReadingUnit":null},{"ReadingType":"readingkVA","ReadingValue":0,"ReadingUnit":null}],"MeterSealNumbers":[{"SealType":"Manufacturer","SealName":"BodyRHS","SealValue":"RB5374270"},{"SealType":null,"SealName":null,"SealValue":null},{"SealType":"Manufacturer","SealName":"Box1","SealValue":"rB9090023"},{"SealType":"Manufacturer","SealName":"Box2","SealValue":"rb9090024"},{"SealType":"Manufacturer","SealName":"Nic1","SealValue":"R4052986"},{"SealType":"Manufacturer","SealName":"Terminal1","SealValue":"na"}],"MeterImages":{"meterSerialNumber":{"Photo":"meterSerialNumber","FileName":"mtr_img_wth_serial_n_1775649527102_image_1775649276957_gv1n1b.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"meterPremisePhoto":{"Photo":"meterPremisePhoto","FileName":"new_mtr_premise_img_1775649527116_image_1775649380946_7abm7c.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"newMeterRSSIPhoto":{"Photo":"newMeterRSSIPhoto","FileName":"mtr_rssi_photo_1775649527102_image_1775649358813_rrffy5.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkWhPhoto":{"Photo":"readingkWhPhoto","FileName":"new_act_read_img_imp_1775649527102_image_1775649286201_ov0fbu.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkVAhPhoto":{"Photo":"readingkVAhPhoto","FileName":"new_aprt_red_img_imp_1775649527102_image_1775649293824_od7hmx.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkWPhoto":{"Photo":"readingkWPhoto","FileName":"new_kw_read_img_imp_1775649527102_image_1775649315494_3jyff0.jpeg","FileType":"installationMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false}},"MeterVideo":null,"IsOldMeterDetails":true,"OldMeterNumber":"1204348","ReasonForChange":"LDCG","LastReadingDate":"2026-04-08T17:19:11.523+05:30","OldMeterReadings":[{"ReadingType":"readingkVAh","ReadingValue":32134,"ReadingUnit":null},{"ReadingType":"readingkVA","ReadingValue":1,"ReadingUnit":null},{"ReadingType":"readingkWh","ReadingValue":46743,"ReadingUnit":null},{"ReadingType":"readingkW","ReadingValue":1,"ReadingUnit":null}],"OldMeterSealNumbers":null,"OldMeterImages":{"oldMeterConditionPhoto":{"Photo":"oldMeterConditionPhoto","FileName":"old_meter_status_img_1775649527102_image_1775648914271_ynhvmn.jpeg","FileType":"oldMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04085626/","IsTemporary":false},"meterSerialNumber":{"Photo":"meterSerialNumber","FileName":"old_mtr_img_with_no_1775649527116_image_1775649516661_r2r18s.jpeg","FileType":"oldMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkWhPhoto":{"Photo":"readingkWhPhoto","FileName":"old_act_read_img_imp_1775649527102_image_1775649027108_yyswyp.jpeg","FileType":"oldMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkVAhPhoto":{"Photo":"readingkVAhPhoto","FileName":"old_aprt_red_img_imp_1775649527102_image_1775649081591_29sk13.jpeg","FileType":"oldMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false},"readingkWPhoto":{"Photo":"readingkWPhoto","FileName":"old_kw_read_img_imp_1775649527102_image_1775649117213_bczs0v.jpeg","FileType":"oldMeterImage","FilePath":"https://wfm.jvvnldhundaramisp.in/fc-uploads/WC Consumer Installation/04082026/","IsTemporary":false}},"OldMeterVideo":null,"OldMeterRemarks":null,"ConsumerName":"A. Thomas","IsOLDMeterReadingVisible":true,"OldMeterMake":"17","OldMeterStatus":"OK","MF":1,"CTRatio":null,"PTRatio":null,"ExternalPTRatio":null,"ExternalCTRatio":null,"Extension":"{\r\n      \u0022accountNo\u0022: \u002216440145\u0022,\r\n      \u0022oldMF\u0022: \u00221\u0022,\r\n      \u0022source\u0022: \u0022LEC\u0022,\r\n      \u0022consumerType\u0022: \u0022NON-TOD\u0022,\r\n      \u0022oldMeterReadingRemark\u0022: null,\r\n      \u0022isSMToSM\u0022: \u0022false\u0022,\r\n      \u0022l2ApproverID\u0022: \u0022Sanjay Choudhary\u0022,\r\n      \u0022l2ApproverName\u0022: \u0022Sanjay Choudhary\u0022,\r\n      \u0022mobile\u0022: \u0022\u002B919460386289\u0022,\r\n      \u0022tempcode\u0022: \u0022NA\u0022,\r\n      \u0022newCtrd\u0022: \u00221\u0022,\r\n      \u0022isSolar\u0022: \u0022false\u0022,\r\n      \u0022tenderNo\u0022: \u002295\u0022,\r\n      \u0022newCtrn\u0022: \u00221\u0022,\r\n      \u0022amispName\u0022: \u0022GDSMSPL95\u0022\r\n    }","MeteringMode":"Fwd"}'::jsonb)