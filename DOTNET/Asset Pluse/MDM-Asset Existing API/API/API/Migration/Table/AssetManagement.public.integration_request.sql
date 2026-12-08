CREATE TABLE integration_request
(
    request_id BIGSERIAL PRIMARY KEY,

    process_id SMALLINT NOT NULL
        REFERENCES sync_process_master(process_id),

    reference_id VARCHAR(100) NOT NULL,

    consumer_no VARCHAR(50),

    uan VARCHAR(30),

    meter_no VARCHAR(50),

    external_request_id VARCHAR(100),

    idempotency_key VARCHAR(200),

    request_payload JSONB NOT NULL,

    current_status_id SMALLINT NOT NULL
        REFERENCES sync_status_master(id),

    retry_count INT DEFAULT 0,

    max_retry_count SMALLINT DEFAULT 5,

    next_retry_datetime TIMESTAMP,

    last_attempt_datetime TIMESTAMP,

    success_datetime TIMESTAMP,

    source_transaction_id VARCHAR(100),

    remarks VARCHAR(1000),

    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

 CREATE UNIQUE INDEX uq_integration_request_idempotency
ON integration_request(idempotency_key);

CREATE INDEX idx_integration_request_status
ON integration_request(current_status_id);

CREATE INDEX idx_integration_request_process
ON integration_request(process_id);

CREATE INDEX idx_integration_request_retry
ON integration_request(next_retry_datetime);

CREATE INDEX idx_integration_request_reference
ON integration_request(reference_id);