ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS IsTOD boolean DEFAULT false;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS snctndloadUnit character varying(10) NULL;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS PrjctAr character varying(100) NULL;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS slrMtrCpcty character varying(100) NULL;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS TrffCtgry character varying(100) NULL;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS Snctndload decimal(18,6) NULL;


ALTER TABLE DtMaster ADD COLUMN IF NOT EXISTS IsTemp Boolean Default false;
ALTER TABLE DtMaster ADD COLUMN IF NOT EXISTS TempDtCode character varying(200);


CREATE TABLE IF NOT EXISTS public.newserviceconnection
(
    applicationid character varying(50) COLLATE pg_catalog."default" NOT NULL,
    applicationdate timestamp without time zone,
    consumername character varying(200) COLLATE pg_catalog."default",
    consumerno character varying(100) COLLATE pg_catalog."default",
    installationaddress character varying(500) COLLATE pg_catalog."default",
    mobileno character varying(20) COLLATE pg_catalog."default",
    emailaddress character varying(50) COLLATE pg_catalog."default",
    latitude character varying(20) COLLATE pg_catalog."default",
    logitude character varying(20) COLLATE pg_catalog."default",
    phase character varying(20) COLLATE pg_catalog."default",
    paymentmode character varying(100) COLLATE pg_catalog."default",
    meteringmode character varying(100) COLLATE pg_catalog."default",
    ofchrchy character varying(50) COLLATE pg_catalog."default",
	istod boolean,
    TrffCtgry character varying(50) COLLATE pg_catalog."default",
    SnctndLoad numeric(18,4),
    requestdatetime timestamp without time zone,
    installtype character varying(100) COLLATE pg_catalog."default",
    rawrequest jsonb,
    CONSTRAINT "NewServiceConnection_pkey" PRIMARY KEY (applicationid)
);




INSERT INTO EXTRACTSCHEDULE (ID,
 CREATEDDATE,
 CREATEDBY,
 ISACTIVE,
 ISDELETED,
 VERSION,
 EXTRACTID,
 STARTDATETIME,
 FREQUENCYTYPE,
 FREQUENCYDATA,
 REMARKS,
 EXTRACTNAME,
 EXTRACTTYPE)
SELECT 10,
	CURRENT_DATE, -1,
	'1',
	'0', 1,
	0,
	'2024-06-01 00:15:00',
	'xMins',
	1440,
	'Incremental DT Master Sync',
	'Incremental DT Master Sync',
	'Master Sync'
WHERE NOT EXISTS
		(SELECT 1
			FROM EXTRACTSCHEDULE
			WHERE ID = 10)
LIMIT 1;
