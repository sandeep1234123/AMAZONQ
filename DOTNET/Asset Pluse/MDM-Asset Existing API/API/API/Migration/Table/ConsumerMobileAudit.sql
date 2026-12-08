CREATE TABLE consumer_mobile_update_audit (
    audit_id           BIGSERIAL PRIMARY KEY,
    consumer_number    VARCHAR(50) NOT NULL,
    old_mobile  VARCHAR(15) NOT NULL,
    new_mobile  VARCHAR(15) NOT NULL,
    reason             VARCHAR(255),
    updated_at         TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);