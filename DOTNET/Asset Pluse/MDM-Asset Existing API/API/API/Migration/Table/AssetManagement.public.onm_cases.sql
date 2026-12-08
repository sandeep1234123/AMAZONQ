CREATE TABLE onm_cases (
    id BIGSERIAL PRIMARY KEY,

    meter_id VARCHAR(100) NOT NULL,
    consumer_no VARCHAR(100),

    onm_installation_date TIMESTAMP,

    issue_category VARCHAR(100),
    issue_sub_type VARCHAR(100),
    issue_dependency VARCHAR(255),

    full_payload JSONB,

    status VARCHAR(50) NOT NULL DEFAULT 'Pending',

    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NULL
);