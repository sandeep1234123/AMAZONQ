-- Trigger Function
CREATE OR REPLACE FUNCTION public.update_network_hierarchy_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    -- Skip if only updated_at has changed
    IF to_jsonb(NEW) - 'updated_at'
       IS NOT DISTINCT FROM
       to_jsonb(OLD) - 'updated_at'
    THEN
        RETURN NEW;
    END IF;

    IF TG_TABLE_NAME = 'substation' THEN

        UPDATE public.network_hierarchy
        SET updated_at = CURRENT_TIMESTAMP
        WHERE l1 = NEW.substationcode;

    ELSIF TG_TABLE_NAME = 'feedermaster' THEN

        UPDATE public.network_hierarchy
        SET updated_at = CURRENT_TIMESTAMP
        WHERE l2 = NEW.feedercode;

    ELSIF TG_TABLE_NAME = 'dtmaster' THEN

        UPDATE public.network_hierarchy
        SET updated_at = CURRENT_TIMESTAMP
        WHERE l3 = NEW.dtcode;

    END IF;

    RETURN NEW;
END;
$$;




-- Trigger on Substation
CREATE TRIGGER trg_substation_network_hierarchy
AFTER UPDATE
ON public.substation
FOR EACH ROW
EXECUTE FUNCTION public.update_network_hierarchy_updated_at();


-- Trigger on Feeder Master
CREATE TRIGGER trg_feedermaster_network_hierarchy
AFTER UPDATE
ON public.feedermaster
FOR EACH ROW
EXECUTE FUNCTION public.update_network_hierarchy_updated_at();


-- Trigger on DT Master
CREATE TRIGGER trg_dtmaster_network_hierarchy
AFTER UPDATE
ON public.dtmaster
FOR EACH ROW
EXECUTE FUNCTION public.update_network_hierarchy_updated_at();


DROP TRIGGER IF EXISTS trg_meterinstallation_updated_at
ON public.meterinstallation;

DROP FUNCTION IF EXISTS public.set_updated_at();
--drop FUNCTION public.set_updated_at();
CREATE OR REPLACE FUNCTION public.set_meterinstallation_updated_at()

RETURNS TRIGGER

LANGUAGE plpgsql

AS $$

BEGIN

    -- Update timestamp only if any column except updated_at changed

    IF to_jsonb(NEW) - 'updated_at'

       IS DISTINCT FROM

       to_jsonb(OLD) - 'updated_at'

    THEN

        NEW.updated_at := CURRENT_TIMESTAMP;

    END IF;
 
    RETURN NEW;

END;

$$;
 
CREATE   TRIGGER trg_meterinstallation_updated_at

BEFORE UPDATE

ON public.meterinstallation

FOR EACH ROW

EXECUTE   FUNCTION public.set_meterinstallation_updated_at();
