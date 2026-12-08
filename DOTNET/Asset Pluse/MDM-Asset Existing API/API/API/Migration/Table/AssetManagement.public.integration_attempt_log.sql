CREATE TABLE integration_attempt_log
(
    attempt_id BIGSERIAL PRIMARY KEY,

    request_id BIGINT NOT NULL
        REFERENCES integration_request(request_id),

    attempt_no INT NOT NULL,

    status_id SMALLINT NOT NULL
        REFERENCES sync_status_master(id),

    request_payload JSONB,

    response_payload JSONB,

    response_code VARCHAR(50),

    response_message VARCHAR(1000),

    error_message TEXT,

    started_at TIMESTAMP NOT NULL,

    completed_at TIMESTAMP,

    duration_ms BIGINT,

    retry_scheduled_at TIMESTAMP,

    executed_by VARCHAR(100),

    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_attempt_request
ON integration_attempt_log(request_id);

CREATE INDEX idx_attempt_status
ON integration_attempt_log(status_id);

CREATE INDEX idx_attempt_started
ON integration_attempt_log(started_at);