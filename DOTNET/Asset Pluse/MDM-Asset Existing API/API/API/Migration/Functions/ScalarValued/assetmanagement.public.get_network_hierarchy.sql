CREATE OR REPLACE FUNCTION public.get_network_hierarchy(
    p_nethierarchy_levels text DEFAULT NULL,
    p_nethierarchy_separator text DEFAULT NULL,
    p_office_hierarchy_id integer DEFAULT NULL)
RETURNS integer
LANGUAGE sql
AS $BODY$
    SELECT id
    FROM network_hierarchy
    WHERE hash = MD5(
              COALESCE(split_part(p_nethierarchy_levels, p_nethierarchy_separator, 1),'') || '|' ||
              COALESCE(split_part(p_nethierarchy_levels, p_nethierarchy_separator, 2),'') || '|' ||
              COALESCE(split_part(p_nethierarchy_levels, p_nethierarchy_separator, 3),'') || '|' ||
              COALESCE(split_part(p_nethierarchy_levels, p_nethierarchy_separator, 4),'')
          )
      AND ofclhrchy = p_office_hierarchy_id
    LIMIT 1;
$BODY$;