-- FUNCTION: public.patch_nethrchy_meterinstallation()
 
-- DROP FUNCTION IF EXISTS public.patch_nethrchy_meterinstallation();
 
CREATE OR REPLACE FUNCTION public.patch_nethrchy_meterinstallation(

	)

    RETURNS void

    LANGUAGE 'plpgsql'

    COST 100

    VOLATILE PARALLEL UNSAFE

AS $BODY$
 
BEGIN
 
WITH parsed AS (

  SELECT

      id,

		ofclhrchy,

      string_to_array(nwdvccode, '/') AS arr

  FROM meterinstallation

  WHERE nwdvccode IS NOT NULL

  AND nethrchy is null

  order by id desc limit 10000

  ),

hierarchy_map AS (

  SELECT

      id,

      upsert_network_hierarchy(

		ofclhrchy,

          CASE

              WHEN arr[1] = '33' AND array_length(arr,1) >= 2 THEN

                  ARRAY[

                      arr[1] || '/' || arr[2],

                      arr[3],

                      arr[4],

                      arr[5]

                  ]

              ELSE

                  ARRAY[

                      arr[1],

                      arr[2],

                      arr[3],

                      arr[4]

                  ]

          END,

          NULL

      ) AS hierarchy_id

  FROM parsed

  ) 

UPDATE meterinstallation m

SET nethrchy = h.hierarchy_id::INT

FROM hierarchy_map h

WHERE m.id = h.id AND nethrchy is null

AND h.hierarchy_id::text ~ '^[0-9]+$';
 
END;
 
$BODY$;
 
 

 