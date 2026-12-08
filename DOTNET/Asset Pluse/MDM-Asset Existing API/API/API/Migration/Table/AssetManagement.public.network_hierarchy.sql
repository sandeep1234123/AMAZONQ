CREATE TABLE public.network_hierarchy (
    id SERIAL PRIMARY KEY,
    l1 TEXT NOT NULL,
    l2 TEXT,
    l3 TEXT,
    l4 TEXT,
    hash TEXT GENERATED ALWAYS AS (
        MD5(
            COALESCE(l1,'') || '|' ||
            COALESCE(l2,'') || '|' ||
            COALESCE(l3,'') || '|' ||
            COALESCE(l4,'')
        )
    ) STORED,
    created_at TIMESTAMP WITHOUT TIME ZONE DEFAULT now(),
    updated_at TIMESTAMP WITHOUT TIME ZONE DEFAULT now()
);

-- Unique constraint on hash to prevent duplicates
CREATE UNIQUE INDEX network_hierarchy_hash_idx ON public.network_hierarchy(hash);

ALTER TABLE public.network_hierarchy
ADD COLUMN ofclhrchy INT;

ALTER TABLE public.hierarchy
ADD CONSTRAINT hierarchy_pkey PRIMARY KEY (id);

ALTER TABLE public.network_hierarchy
ADD CONSTRAINT fk_network_hierarchy_ofclhrchy
FOREIGN KEY (ofclhrchy)
REFERENCES public.hierarchy(id)
ON DELETE RESTRICT;

CREATE INDEX network_hierarchy_ofclhrchy_idx
ON public.network_hierarchy(ofclhrchy);

CREATE INDEX idx_network_hierarchy_levels
ON public.network_hierarchy(l1, l2, l3, l4);

ALTER TABLE meterinstallation
ADD COLUMN nethrchy INTEGER,
ADD CONSTRAINT fk_meter_network
    FOREIGN KEY (nethrchy)
    REFERENCES network_hierarchy(id);

    CREATE INDEX idx_meter_nethrchy ON meterinstallation(nethrchy);


-----extra indexing-------
CREATE INDEX idx_meter_mtrno
ON public.meterinstallation(mtrno);

CREATE INDEX idx_substation_code
ON public.substation(substationcode);

CREATE INDEX idx_feeder_code
ON public.feedermaster(feedercode);

CREATE INDEX idx_dt_code
ON public.dtmaster(dtcode);

CREATE INDEX idx_networkhierarchy_ofc
ON public.network_hierarchy(ofclhrchy);

CREATE UNIQUE INDEX idx_changelogs_payloadnextid
ON changelogs (payloadnextid);

CREATE INDEX idx_changelogs_entityid
ON changelogs (entityid);


