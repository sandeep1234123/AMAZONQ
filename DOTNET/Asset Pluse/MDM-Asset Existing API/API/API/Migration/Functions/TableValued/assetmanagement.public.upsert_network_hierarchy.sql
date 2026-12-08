--SELECT upsert_network_hierarchy(ARRAY['Europe','Germany','Bavaria','Munich']);

--SELECT upsert_network_hierarchy(
--    ARRAY['Europe','Germany','Bavaria','Munich'],
--    ARRAY['Europe','Germany','Bavaria','Munich','Old'] -- ignored in simplified version
--);
--
--
---- Suppose we want to rename 'Munich' → 'Munich City'
--SELECT upsert_network_hierarchy(
--    ARRAY['Europe','Germany','Bavaria','Munich City'],  -- new levels
--    ARRAY['Europe','Germany','Bavaria','Munich']       -- old levels
--);
--
--SELECT upsert_network_hierarchy(ARRAY['Asia','Japan',NULL,NULL]);
--SELECT upsert_network_hierarchy(
--    ARRAY['Asia','China','East China','City'],  -- new levels
--    ARRAY['Asia','China',NULL,NULL]             -- old levels
--);
--select * from network_hierarchy

CREATE OR REPLACE FUNCTION public.upsert_network_hierarchy(

    p_office_hierarchy_id int,

	p_new_levels text[],

	p_old_levels text[] DEFAULT NULL::text[])

    RETURNS integer

    LANGUAGE 'plpgsql'

    COST 100

    VOLATILE PARALLEL UNSAFE

AS $BODY$

DECLARE

    v_new TEXT[]; 

    v_old TEXT[];

    v_new_len INT;

    v_old_len INT;

    v_new_hash TEXT;

    v_ids INT[];

    v_row_count INT;

    v_return_id INT;

BEGIN

    BEGIN

        -- Assign input to local variable

        v_new := p_new_levels;

        IF array_length(v_new,1) IS NULL THEN

            --RAISE EXCEPTION 'New levels array cannot be empty';

        END IF;

        --------------------------------------------------------

        -- 0a. Effective length: count non-null trailing elements

        --------------------------------------------------------

        v_new_len := array_upper(v_new,1);

        WHILE v_new_len > 0 AND v_new[v_new_len] IS NULL LOOP

            v_new_len := v_new_len - 1;

        END LOOP;

        IF p_old_levels IS NOT NULL THEN

            v_old := p_old_levels;

            v_old_len := array_upper(v_old,1);

            WHILE v_old_len > 0 AND v_old[v_old_len] IS NULL LOOP

                v_old_len := v_old_len - 1;

            END LOOP;

            -- Check length equality based on effective length

            IF v_old_len <> v_new_len THEN

                --RAISE EXCEPTION 'Old levels effective length (%) does not match new levels effective length (%)',

                --                v_old_len, v_new_len;

                RETURN -11;

            END IF;

        END IF;

        --------------------------------------------------------

        -- 0b. Hierarchy validation: parent must exist

        --------------------------------------------------------

        IF v_new_len >= 2 AND v_new[2] IS NOT NULL AND v_new[1] IS NULL THEN

            --RAISE EXCEPTION 'Invalid hierarchy: l2 cannot exist without l1';

             RETURN -21;

        END IF;

        IF v_new_len >= 3 AND v_new[3] IS NOT NULL AND v_new[2] IS NULL THEN

            --RAISE EXCEPTION 'Invalid hierarchy: l3 cannot exist without l2';

             RETURN -32;

        END IF;

        IF v_new_len >= 4 AND v_new[4] IS NOT NULL AND v_new[3] IS NULL THEN

            --RAISE EXCEPTION 'Invalid hierarchy: l4 cannot exist without l3';

            RETURN -43;

        END IF;

        --------------------------------------------------------

        -- 1. Compute new hash safely with delimiter

        --------------------------------------------------------

        v_new_hash := MD5(

            COALESCE(v_new[1],'') || '|' || 

            COALESCE(v_new[2],'') || '|' || 

            COALESCE(v_new[3],'') || '|' || 

            COALESCE(v_new[4],'')

        );

        --------------------------------------------------------

        -- 2. Check if hash already exists for greater then feeder level→ return existing id

        --------------------------------------------------------

        IF v_new_len > 2  THEN 

        SELECT id INTO v_return_id

        FROM network_hierarchy

        WHERE hash = v_new_hash and ofclhrchy = p_office_hierarchy_id

        LIMIT 1;

        END IF;

        IF v_return_id IS NOT NULL THEN 
           UPDATE network_hierarchy SET  updated_at=now() where id=v_return_id;
           RETURN v_return_id;
        END IF;

        --------------------------------------------------------

        -- 3. Update old levels if provided

        --------------------------------------------------------

        IF p_old_levels IS NOT NULL AND v_old_len > 0 THEN

            -- Get all matching row IDs

            -- SELECT array_agg(id) INTO v_ids

            -- FROM network_hierarchy

            -- WHERE l1 = v_old[1] AND l2 = v_old[2] AND l3 = v_old[3] AND l4 = v_old[4]; 

			 SELECT id INTO v_return_id

        FROM network_hierarchy

        WHERE hash = v_new_hash and ofclhrchy = p_office_hierarchy_id

        LIMIT 1;

EXECUTE format(

    'SELECT array_agg(id ORDER BY id DESC) FROM network_hierarchy WHERE  id IS DISTINCT FROM %L and %s',

	v_return_id,

    (

        SELECT string_agg(

            format('l%s = %L', i, v_old[i]), ' AND '

        )

        FROM generate_series(1, array_length(v_old,1)) s(i)

    )

)

INTO v_ids;

 
            IF v_ids IS NOT NULL AND array_length(v_ids,1) > 0 THEN

                v_row_count := array_length(v_ids,1);

                -- Update all matching rows

                EXECUTE format(

     'UPDATE network_hierarchy SET %s, updated_at=now()   WHERE id = ANY(%L)',

     (

         SELECT string_agg(

             format(

                 'l%s = %L ',

                 i,

                 COALESCE(v_new[i], v_old[i])

             ),

             ', '

         )

         FROM generate_series(1, array_length(v_old,1)) s(i)

     ),

     v_ids

);

EXECUTE format(
    'UPDATE public.meterinstallation
     SET nwdvccode = %L,
         updated_at = now()
     WHERE nethrchy = ANY(%L)',
    (
        SELECT array_to_string(
            ARRAY(
                SELECT COALESCE(v_new[i], v_old[i])
                FROM generate_series(1, array_length(v_old,1)) s(i)
                ORDER BY i
            ),
            '/'
        )
    ),
    v_ids
);


                IF v_row_count = 1 THEN

                    RETURN v_ids[1];

                ELSE

                    RETURN v_ids[1];--'Multiple rows updated';

                END IF;

            ELSE

                --RETURN -99;--'No matching rows found for update';

            END IF;

        END IF;

        --------------------------------------------------------

        -- 4. Insert new row (handle unique hash violation)

        --------------------------------------------------------

        BEGIN

            INSERT INTO network_hierarchy (l1,l2,l3,l4,ofclhrchy)

            VALUES (v_new[1], v_new[2], v_new[3], v_new[4],p_office_hierarchy_id)

            RETURNING id INTO v_return_id;

        EXCEPTION WHEN unique_violation THEN

            SELECT id INTO v_return_id

            FROM network_hierarchy

            WHERE hash = v_new_hash

            LIMIT 1;

        END;

        RETURN v_return_id;

    --EXCEPTION

      --  WHEN OTHERS THEN

        --    RETURN SQLERRM;

    END;

END;

$BODY$;
 