
ALTER TABLE public.initialmastersync
ADD COLUMN sync5 VARCHAR(50),
ADD COLUMN sync5remarks TEXT;

CREATE TABLE IF NOT EXISTS public.integration_synclog
(
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    appid VARCHAR(100) NOT NULL,
    changetype VARCHAR(50) NOT NULL,
    requestpayload TEXT,
    responsepayload TEXT,
    syncrequired BOOLEAN DEFAULT TRUE,
    syncattempts INTEGER DEFAULT 0,
    lastsyncdate TIMESTAMP,
    status VARCHAR(50),
    remarks TEXT,
    createdon TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updatedon TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
