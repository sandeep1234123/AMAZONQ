CREATE OR REPLACE FUNCTION sync_meteringmode_to_meter()
RETURNS TRIGGER AS
$$
BEGIN
    -- Update meter table when meteringmode is inserted or updated
    UPDATE meter
    SET mtrngmode = NEW.meteringmode
    WHERE mrtno = NEW.mrtno;
 
    RETURN NEW;
END;
$$
LANGUAGE plpgsql;




CREATE TRIGGER trg_sync_meteringmode
AFTER INSERT OR UPDATE OF meteringmode
ON meterinstallation
FOR EACH ROW
WHEN (NEW.meteringmode IS NOT NULL)
EXECUTE FUNCTION sync_meteringmode_to_meter();