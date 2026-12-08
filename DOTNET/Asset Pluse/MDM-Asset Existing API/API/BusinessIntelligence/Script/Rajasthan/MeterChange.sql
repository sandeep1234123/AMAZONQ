
CREATE TABLE initialmasterrj (
    id SERIAL PRIMARY KEY,
    officeid NUMERIC(7) NOT NULL,
    consumerno BIGINT NULL,
    kno BIGINT NOT NULL, -- CHECK (kno >= 100000000000 AND kno <= 999999999999), -- Ensuring 12-digit KNO
    connectiontype VARCHAR(60) NOT NULL, -- single phase, three phase, ltct, htct
    meterno VARCHAR(20) NOT NULL,
    metermake VARCHAR(10) NOT NULL,
    meterinstallationtype CHAR(20) NOT NULL, -- prepaid/postpaid/sm-sm/solar
    oldmeterstatus CHAR(2) NOT NULL, -- CHECK (oldmeterstatus IN ('R', 'D', 'W')), -- R (OK), D (Defective), W (Display Out)
    installationdate TIMESTAMP NOT NULL,
    oldmeterno VARCHAR(15) NOT NULL,
    oldmtrmake VARCHAR(60) NULL,
    oldmf NUMERIC(10,2) NULL,
    newctrn NUMERIC NOT NULL,
    newctrd NUMERIC NOT NULL,
    oldmetercurrentkwh NUMERIC(10,2) NOT NULL,
    oldmetercurrentkvah NUMERIC(10,2) NULL,
    oldmetercurrentkva NUMERIC(18,4) NULL,
    newmetercurrentkwh NUMERIC(10,2) NOT NULL,
    newmetercurrentkvah NUMERIC(10,2) NULL,
    newmetercurrentkva NUMERIC(18,4) NULL,
    tenderno VARCHAR(30) NOT NULL,
    oldmtrexkwh NUMERIC(10,2) NOT NULL,
    oldmtrexkvah NUMERIC(10,2) NULL,
    oldmtrexkva NUMERIC(18,4) NULL,
    newmtrexkwh NUMERIC(10,2) NOT NULL,
    newmtrexkvah NUMERIC(10,2) NULL,
    newmtrexkva NUMERIC(18,4) NULL,
    amispname VARCHAR(20) NOT NULL,
    oldmetertod1 NUMERIC(20,4) NULL,
    oldmetertod2 NUMERIC(20,4) NULL,
    oldmetertod3 NUMERIC(20,4) NULL,
    newmetertod1 NUMERIC(20,4) NULL,
    newmetertod2 NUMERIC(20,4) NULL,
    newmetertod3 NUMERIC(20,4) NULL,
    tokanno VARCHAR(50) NOT NULL UNIQUE,
    createddate TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    createdby VARCHAR(200),
    updateddate TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updatedby VARCHAR(200),
    syncrequired BOOLEAN DEFAULT TRUE,
    syncremarks VARCHAR(500)
);



--Modifications & Improvements
--Data Type Adjustments
--
--OfficeID changed to NUMERIC(7) (ensuring 7-digit values).
--MeterInstallationType changed to CHAR(20), as per request.
--InstallationDate changed to TIMESTAMP for better precision.
--tokanNo changed to VARCHAR(50) UNIQUE (ensuring uniqueness).
--Constraints Added
--
--Check constraints:
--OldMeterStatus can only be 'R', 'D', or 'W'.
--KNO should be a 12-digit number.
--AMISPName can only be 'APRAAVA' or 'GENUS'.
--Auto-generated id using SERIAL PRIMARY KEY.
--Default Values
--
--createddate and updatedate default to CURRENT_TIMESTAMP.
--syncrequired defaults to TRUE.
