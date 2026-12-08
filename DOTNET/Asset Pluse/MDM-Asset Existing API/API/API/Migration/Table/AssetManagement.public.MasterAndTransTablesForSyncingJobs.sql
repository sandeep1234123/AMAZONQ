CREATE TABLE      sync_status_master (
    id SMALLINT PRIMARY KEY,
    status_code VARCHAR(10) UNIQUE NOT NULL,   -- e.g., SUCCESS, FAILED
    status_name VARCHAR(30) NOT NULL,          -- Human-readable name
    description TEXT,                          -- Detailed meaning of status
    is_active BOOLEAN DEFAULT TRUE,            -- For soft deprecation
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP
);
INSERT INTO sync_status_master (id, status_code, status_name, description)
VALUES
(1, 'PENDING', 'Pending', 'Meter status received but not yet processed'), 
(2, 'SUCCESS', 'Success', 'Meter status successfully processed and synced'),
(3, 'FAILED', 'Failed', 'Meter status processing failed due to validation or system error'),
(4, 'RETRY', 'Retry', 'Meter status Retry'),
(5, 'SKIPPED', 'Skipped', 'Meter status ignored due to duplicate or business rule');



--------------------------------------------transaction tables
CREATE   TABLE meter_status_sync_log (
    id BIGSERIAL PRIMARY KEY,
    request_id UUID,
    meter_serial_number VARCHAR(50) NOT NULL,
    
    meter_status VARCHAR(20), -- OK, FAULTY (incoming payload status)

    sync_status_id SMALLINT NOT NULL, -- FK to sync_status_master
    
    error_message TEXT,
    transaction_timestamp TIMESTAMP,
    
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_sync_status
        FOREIGN KEY (sync_status_id)
        REFERENCES sync_status_master(id)
);