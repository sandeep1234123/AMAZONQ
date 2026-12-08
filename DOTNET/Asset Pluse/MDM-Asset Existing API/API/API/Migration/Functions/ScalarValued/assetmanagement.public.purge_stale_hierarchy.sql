--Enhanced Log Table
CREATE TABLE IF NOT EXISTS orphan_cleanup_log (
    id BIGSERIAL PRIMARY KEY,
    table_name TEXT,
    record_id INT,
    hierarchy_id INT,
    action_type TEXT, -- PREVIEW / DELETE
    reason TEXT,
    created_at TIMESTAMP DEFAULT now()
);
-----------------------
--Unified Orphan Detection View

--This gives a single report for ALL orphan data

CREATE OR REPLACE VIEW vw_mdm_orphan_report AS

-- HIERARCHY
SELECT 
    'hierarchy' AS table_name,
    h.id AS record_id,
    h.id AS ref_id,
    'No reference in meterinstallation or network_hierarchy' AS reason
FROM hierarchy h
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = h.id
)
AND NOT EXISTS (
    SELECT 1 FROM network_hierarchy nh WHERE nh.ofclhrchy = h.id
)

UNION ALL

-- NETWORK_HIERARCHY
SELECT 
    'network_hierarchy',
    nh.id,
    nh.ofclhrchy,
    'No reference in meterinstallation'
FROM network_hierarchy nh
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.nethrchy = nh.id
)

UNION ALL

-- SUBSTATION
SELECT 
    'substation',
    s.id,
    s.ofclhrchy,
    'No reference in meterinstallation'
FROM substation s
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = s.ofclhrchy
)

UNION ALL

-- FEEDER
SELECT 
    'feedermaster',
    f.id,
    f.ofclhrchy,
    'No reference in meterinstallation'
FROM feedermaster f
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = f.ofclhrchy
)

UNION ALL

-- DTMASTER
SELECT 
    'dtmaster',
    d.id,
    d.ofclhrchy,
    'No reference in meterinstallation'
FROM dtmaster d
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = d.ofclhrchy
);

-----------------------------


--1. Unified Orphan Detection View

--This gives a single report for ALL orphan data


CREATE OR REPLACE VIEW vw_mdm_orphan_report AS

-- HIERARCHY
SELECT 
    'hierarchy' AS table_name,
    h.id AS record_id,
    h.id AS ref_id,
    'No reference in meterinstallation or network_hierarchy' AS reason
FROM hierarchy h
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = h.id
)
AND NOT EXISTS (
    SELECT 1 FROM network_hierarchy nh WHERE nh.ofclhrchy = h.id
)

UNION ALL

-- NETWORK_HIERARCHY
SELECT 
    'network_hierarchy',
    nh.id,
    nh.ofclhrchy,
    'No reference in meterinstallation'
FROM network_hierarchy nh
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.nethrchy = nh.id
)

UNION ALL

-- SUBSTATION
SELECT 
    'substation',
    s.id,
    s.ofclhrchy,
    'No reference in meterinstallation'
FROM substation s
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = s.ofclhrchy
)

UNION ALL

-- FEEDER
SELECT 
    'feedermaster',
    f.id,
    f.ofclhrchy,
    'No reference in meterinstallation'
FROM feedermaster f
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = f.ofclhrchy
)

UNION ALL

-- DTMASTER
SELECT 
    'dtmaster',
    d.id,
    d.ofclhrchy,
    'No reference in meterinstallation'
FROM dtmaster d
WHERE NOT EXISTS (
    SELECT 1 FROM meterinstallation mi WHERE mi.ofclhrchy = d.ofclhrchy
);


SELECT * FROM vw_mdm_orphan_report ORDER BY table_name;

-----------------------------------
--2.MASTER CLEANUP PROCEDURE (Production Ready)

CREATE OR REPLACE PROCEDURE cleanup_mdm_orphan_full(
    p_dry_run BOOLEAN DEFAULT TRUE,
    p_batch_size INT DEFAULT 1000
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_count INT;
BEGIN

    -----------------------------
    -- 1. DTMASTER
    -----------------------------
    LOOP
        WITH cte AS (
            SELECT id FROM dtmaster d
            WHERE NOT EXISTS (
                SELECT 1 FROM meterinstallation mi 
                WHERE mi.ofclhrchy = d.ofclhrchy
            )
            LIMIT p_batch_size
        )
        SELECT COUNT(*) INTO v_count FROM cte;
        EXIT WHEN v_count = 0;

        INSERT INTO orphan_cleanup_log(table_name, record_id, action_type, reason)
        SELECT 'dtmaster', id,
               CASE WHEN p_dry_run THEN 'PREVIEW' ELSE 'DELETE' END,
               'No meter reference'
        FROM cte;

        IF NOT p_dry_run THEN
            DELETE FROM dtmaster WHERE id IN (SELECT id FROM cte);
        END IF;
    END LOOP;

    -----------------------------
    -- 2. FEEDERMASTER
    -----------------------------
    LOOP
        WITH cte AS (
            SELECT id FROM feedermaster f
            WHERE NOT EXISTS (
                SELECT 1 FROM meterinstallation mi 
                WHERE mi.ofclhrchy = f.ofclhrchy
            )
            LIMIT p_batch_size
        )
        SELECT COUNT(*) INTO v_count FROM cte;
        EXIT WHEN v_count = 0;

        INSERT INTO orphan_cleanup_log(table_name, record_id, action_type, reason)
        SELECT 'feedermaster', id,
               CASE WHEN p_dry_run THEN 'PREVIEW' ELSE 'DELETE' END,
               'No meter reference'
        FROM cte;

        IF NOT p_dry_run THEN
            DELETE FROM feedermaster WHERE id IN (SELECT id FROM cte);
        END IF;
    END LOOP;

    -----------------------------
    -- 3. SUBSTATION
    -----------------------------
    LOOP
        WITH cte AS (
            SELECT id FROM substation s
            WHERE NOT EXISTS (
                SELECT 1 FROM meterinstallation mi 
                WHERE mi.ofclhrchy = s.ofclhrchy
            )
            LIMIT p_batch_size
        )
        SELECT COUNT(*) INTO v_count FROM cte;
        EXIT WHEN v_count = 0;

        INSERT INTO orphan_cleanup_log(table_name, record_id, action_type, reason)
        SELECT 'substation', id,
               CASE WHEN p_dry_run THEN 'PREVIEW' ELSE 'DELETE' END,
               'No meter reference'
        FROM cte;

        IF NOT p_dry_run THEN
            DELETE FROM substation WHERE id IN (SELECT id FROM cte);
        END IF;
    END LOOP;

    -----------------------------
    -- 4. NETWORK_HIERARCHY
    -----------------------------
    LOOP
        WITH cte AS (
            SELECT id FROM network_hierarchy nh
            WHERE NOT EXISTS (
                SELECT 1 FROM meterinstallation mi 
                WHERE mi.nethrchy = nh.id
            )
            LIMIT p_batch_size
        )
        SELECT COUNT(*) INTO v_count FROM cte;
        EXIT WHEN v_count = 0;

        INSERT INTO orphan_cleanup_log(table_name, record_id, action_type, reason)
        SELECT 'network_hierarchy', id,
               CASE WHEN p_dry_run THEN 'PREVIEW' ELSE 'DELETE' END,
               'No meter reference'
        FROM cte;

        IF NOT p_dry_run THEN
            DELETE FROM network_hierarchy WHERE id IN (SELECT id FROM cte);
        END IF;
    END LOOP;

    -----------------------------
    -- 5. HIERARCHY (FINAL)
    -----------------------------
    LOOP
        WITH cte AS (
            SELECT id FROM hierarchy h
            WHERE NOT EXISTS (
                SELECT 1 FROM meterinstallation mi 
                WHERE mi.ofclhrchy = h.id
            )
            AND NOT EXISTS (
                SELECT 1 FROM network_hierarchy nh 
                WHERE nh.ofclhrchy = h.id
            )
            LIMIT p_batch_size
        )
        SELECT COUNT(*) INTO v_count FROM cte;
        EXIT WHEN v_count = 0;

        INSERT INTO orphan_cleanup_log(table_name, record_id, action_type, reason)
        SELECT 'hierarchy', id,
               CASE WHEN p_dry_run THEN 'PREVIEW' ELSE 'DELETE' END,
               'No dependency anywhere'
        FROM cte;

        IF NOT p_dry_run THEN
            DELETE FROM hierarchy WHERE id IN (SELECT id FROM cte);
        END IF;
    END LOOP;

END;
$$;

--CALL cleanup_mdm_orphan_full(TRUE, 1000);
--Actual Cleanup
--CALL cleanup_mdm_orphan_full(FALSE, 1);

----------
--Monitoring & Audit
Before
SELECT * FROM vw_mdm_orphan_report;
After
SELECT * FROM orphan_cleanup_log ORDER BY created_at DESC;
--Summary
SELECT table_name, action_type, COUNT(*)
FROM orphan_cleanup_log
GROUP BY table_name, action_type;