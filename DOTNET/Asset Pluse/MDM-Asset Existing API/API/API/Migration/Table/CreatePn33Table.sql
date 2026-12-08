CREATE TABLE pn33_new (
    id BIGSERIAL,                      -- Auto-increment
    requestid int,- -- null value for now
    conumsernno VARCHAR(100) PRIMARY KEY,
    json_data JSONB,                   -- JSON with all key-values
    created_on TIMESTAMP WITHOUT TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_on TIMESTAMP WITHOUT TIME ZONE DEFAULT CURRENT_TIMESTAMP
);