-- FUNCTION: public.upsert_hierarchy(text[], text[], integer, text[])

-- DROP FUNCTION IF EXISTS public.upsert_hierarchy(text[], text[], integer, text[]);

CREATE OR REPLACE FUNCTION public.upsert_hierarchy(
	p_new_levels text[],
	p_new_level_names text[],
	p_definitionid integer DEFAULT 1,
	p_old_levels text[] DEFAULT NULL::text[])
    RETURNS integer
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
    v_new TEXT[];
    v_new_names TEXT[];
    v_old TEXT[];

    v_new_hash TEXT;
    v_len INT;

    v_ids INT[];          -- list of rows to update (NEW)
    v_row_count INT;
    v_return_id INT;      -- return first id or 0 for multiple
BEGIN
    --------------------------------------------------------
    -- 1. REMOVE FIRST ELEMENT (company)
    --------------------------------------------------------
    v_new := p_new_levels[2:array_length(p_new_levels,1)];
    v_new_names := p_new_level_names[2:array_length(p_new_level_names,1)];

    v_len := COALESCE(array_length(v_new,1),0);
    IF v_len = 0 THEN
        RETURN -1;
    END IF;

    --------------------------------------------------------
    -- 2. NEW HASH
    --------------------------------------------------------
    v_new_hash := lower(array_to_string(v_new, '$'));

    --------------------------------------------------------
    -- 3. NEW HASH EXISTS? → UPDATE NAMES ONLY
    --------------------------------------------------------
    SELECT id INTO v_return_id
    FROM hierarchy
    WHERE hash = md5(v_new_hash)  
    order by id desc
    LIMIT 1;

    IF v_return_id IS NOT NULL THEN
    UPDATE hierarchy
SET
    l1_name = v_new_names[1],
    l2_name = v_new_names[2],
    l3_name = v_new_names[3],
    l4_name = v_new_names[4],
    l5_name = v_new_names[5],
    l6_name = v_new_names[6],
    l7_name = v_new_names[7],
    l8_name = v_new_names[8],
    updated_at = now()
WHERE id = v_return_id
  AND (l1_name, l2_name, l3_name, l4_name,
       l5_name, l6_name, l7_name, l8_name)
      IS DISTINCT FROM
      (v_new_names[1], v_new_names[2], v_new_names[3], v_new_names[4],
       v_new_names[5], v_new_names[6], v_new_names[7], v_new_names[8]);


        --UPDATE hierarchy
        --SET 
        --    l1_name = v_new_names[1], l2_name = v_new_names[2],
        --    l3_name = v_new_names[3], l4_name = v_new_names[4],
        --    l5_name = v_new_names[5], l6_name = v_new_names[6],
        --    l7_name = v_new_names[7], l8_name = v_new_names[8],
        --    updated_at=now()
        --WHERE id = v_return_id;

        RETURN v_return_id;
    END IF;

    --------------------------------------------------------
    -- 4. OLD LEVELS UPDATE BLOCK
    --------------------------------------------------------
    IF p_old_levels IS NOT NULL AND array_length(p_old_levels,1) > 1 THEN
        
        v_old := p_old_levels[2:array_length(p_old_levels,1)];

        -- lengths must match
        IF array_length(v_old,1) != array_length(v_new,1)
           OR array_length(v_old,1) != array_length(v_new_names,1)
        THEN
            RETURN -1;
        END IF;

        --------------------------------------------------------
        -- 4A. Get ALL matching IDs BEFORE UPDATE (IMPORTANT)
        --------------------------------------------------------
        EXECUTE format(
            'SELECT array_agg(id ORDER BY id DESC) FROM hierarchy WHERE %s',
            (
                SELECT string_agg(
                    format('l%s = %L', i, v_old[i]), ' AND '
                )
                FROM generate_series(1, array_length(v_old,1)) s(i)
            )
        )
        INTO v_ids;

        IF v_ids IS NULL OR array_length(v_ids,1) = 0 THEN
            --RAISE NOTICE 'No matching hierarchy rows found for old levels';
            --RETURN -1;
        END IF;

        v_row_count := array_length(v_ids,1);

if(v_row_count>0) then
        --------------------------------------------------------
        -- 4B. UPDATE ALL MATCHING ROWS
        --------------------------------------------------------
        EXECUTE format(
            'UPDATE hierarchy SET %s, updated_at=now(), hash = NULL WHERE id = ANY(%L)',
            (
                SELECT string_agg(
                    format(
                        'l%s = %L, l%s_name = %L',
                        i,
                        COALESCE(v_new[i], v_old[i]),
                        i,
                        COALESCE(v_new_names[i], '')
                    ),
                    ', '
                )
                FROM generate_series(1, array_length(v_old,1)) s(i)
            ),
            v_ids
        );

        --------------------------------------------------------
        -- 4C. RECOMPUTE HASH ONLY FOR UPDATED ROWS
        --------------------------------------------------------
        UPDATE hierarchy
        SET hash = md5(
            lower(
                concat_ws('$', l1,l2,l3,l4,l5,l6,l7,l8)
            )
        )
        WHERE id = ANY(v_ids);

        --------------------------------------------------------
        -- RETURN VALUE RULE:
        --  - If only 1 row updated → return id
        --  - If multiple rows updated → return 0
        --------------------------------------------------------
        IF v_row_count = 1 THEN
            RETURN v_ids[1];
        ELSE
            RETURN 0;
        END IF;
END IF;
    END IF;

    --------------------------------------------------------
    -- 5. INSERT NEW ROW
    --------------------------------------------------------
    INSERT INTO hierarchy(
        definitionid,
        l1,l2,l3,l4,l5,l6,l7,l8,
        l1_name,l2_name,l3_name,l4_name,l5_name,l6_name,l7_name,l8_name,
        hash
    )
    VALUES (
        p_definitionid,
        v_new[1],v_new[2],v_new[3],v_new[4],v_new[5],v_new[6],v_new[7],v_new[8],
        v_new_names[1],v_new_names[2],v_new_names[3],
        v_new_names[4],v_new_names[5],v_new_names[6],v_new_names[7],v_new_names[8],
        md5(v_new_hash)
    )
    RETURNING id INTO v_return_id;

    RETURN v_return_id;
END;
$BODY$;

 



-- SELECT upsert_hierarchy(
--     ARRAY['COMP','Z13311114' ],
--     ARRAY['Company','Zj'  ],
--			1,
--		ARRAY['COMP','Z1331111'  ]	
-- );

-- SELECT upsert_hierarchy(
--     ARRAY['COMP','ZZ1','Z13','Z33'],
--     ARRAY['Company','ZZ','Z13','Z13'],
--			1,
--		ARRAY['COMP','Zx','Zy','e']	
-- );

-- select * from hierarchy where id=1160
-- select * from hierarchy where id=1164
-- select * from hierarchy where id=1165
-- select * from hierarchy where id=1168
-- select * delete from hierarchy where id=1167
-- select * from hierarchy where hash='2ddecb9bbd6a900f85de273a371699ee' l1='Z1'  
-- select *      from hierarchy where l1='Z133111' id=1162
-- select md5(lower('Z1jj')	)
 
  
-- SELECT upsert_hierarchy(
--     ARRAY['COMP','Z1333' ],
--     ARRAY['Company','Zj'  ],
--			1,
--		ARRAY['COMP','Z1j'  ]	
-- );

-- SELECT upsert_hierarchy(
--     ARRAY['COMP','ZZ1','Z13','Z33'],
--     ARRAY['Company','ZZ','Z13','Z13'],
--			1,
--		ARRAY['COMP','Zx','Zy','e']	
-- );

-- select * from hierarchy where id=1160
-- select * from hierarchy where id=1164
-- select * from hierarchy where id=1165
-- select * from hierarchy where id=1168
-- select * delete from hierarchy where id=1167
-- select * from hierarchy where hash='2ddecb9bbd6a900f85de273a371699ee' l1='Z1'  
-- select *      from hierarchy where l1='ZZ' id=1162
-- select md5(lower('Z1jj')	)
  

