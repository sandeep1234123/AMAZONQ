-----Create Utility as Vendor
INSERT INTO Vendor (CmpnyName, WrkType, CntctPrsn, CntctDtl, EmailId, Adds, CreatedDate, CreatedBy, IsActive)
SELECT 'CSPDCL', 'Utility', 'Sh. A.K. Amabastha', '9827184218', 'sjain216@gmail.com', 'Chhattisgarh State Power Distribution Company Limited (CSPDCL) , 4th Floor, Vidyut Sewa Bhawan, Dangnia, Raipur, 492013 District : Raipur', now(), 1, true
WHERE NOT EXISTS (SELECT 1 FROM Vendor WHERE cmpnyname = 'CSPDCL');

----Create Project 
INSERT INTO Project(PrjctName, NickName, Nature, CreatedDate, CreatedBy, IsActive)
SELECT 'CSPDCL G1946', 'CSPDCL G1946', 'Turn Key', now(), 1, true
WHERE NOT EXISTS (SELECT 1 FROM Project WHERE PrjctName = 'CSPDCL G1946');

Delete from ProjectMeterTypes where PrjctName='CSPDCL G1946';
INSERT INTO ProjectMeterTypes(PrjctName, MfrName, Phase, Wire, CurrRtgMin, CurrRtgMax, Qty, CTWC, CtRatio, PtRatio, VltgRtg, CreatedDate) 
VALUES 
('CSPDCL G1946', 'Genus Power Infrastructures Ltd.', '1 Phase', '2 Wire', 5, 30, 2501113, 'WC', '1/1', '1/1', '240 V', NOW())
,('CSPDCL G1946', 'Genus Power Infrastructures Ltd.', '3 Phase', '4 Wire', 10, 60, 167704, 'WC', '1/1', '1/1', '240 V', NOW())
,('CSPDCL G1946', 'Genus Power Infrastructures Ltd.', '3 Phase', '4 Wire', 10, 60, 89954 + 7610, 'LTCT', '1/1', '1/1', '240 V', NOW())
,('CSPDCL G1946', 'Genus Power Infrastructures Ltd.', '3 Phase', '4 Wire', 10, 60, 2784 + 162, 'HTCT', '1/1', '1/1', '240 V', NOW())
;


----Create Hierarchy Definition  
Delete from hierarchydefinition where name='Urban';
INSERT INTO public.hierarchydefinition(
	id, name, description)
	VALUES (1, 'Urban', 'Urban Office Hierarchy for CSPDCL - Region | Circle | Division | Zone');
Delete from hierarchydefinition where name='Rural';	
INSERT INTO public.hierarchydefinition(
	id, name, description)
	VALUES (2, 'Rural', 'Rural Office Hierarchy for CSPDCL - Region | Circle | Division | DC');
	

------create table hierarchydetails with null def id (if needed)------------
-- Table: public.hierarchydetails

DROP TABLE IF EXISTS public.hierarchydetails;

CREATE TABLE IF NOT EXISTS public.hierarchydetails
(
    definitionid integer NOT NULL,
    level integer NOT NULL,
    name character varying(100) COLLATE pg_catalog."default" NOT NULL,
    icon character varying(100) COLLATE pg_catalog."default",
    predefinedtype character varying(100) COLLATE pg_catalog."default",
    mandatory boolean
)

TABLESPACE pg_default;

ALTER TABLE IF EXISTS public.hierarchydetails


----Create Hierarchy Details
Delete from hierarchydetails where id in (Select ID from hierarchydefinition where name='Urban' or name='Rural');
INSERT INTO public.hierarchydetails(
	definitionid, level, name, icon, predefinedtype, mandatory)
	VALUES (1, 1, 'Region', null, null, null),
	 (1, 2, 'Circle', null, null, null),
	 (1, 3, 'Division', null, null, null),
	 (1, 4, 'Zone', null, null, null),	
	 (2, 1, 'Region', null, null, null),
	 (2, 2, 'Circle', null, null, null),
	 (2, 3, 'Division', null, null, null),
	 (2, 4, 'DC', null, null, null);


ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS CONNLOAD decimal(18, 6) NULL;
ALTER TABLE METERINSTALLATION ADD COLUMN IF NOT EXISTS LOADCODE character varying(10) NULL;
	 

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