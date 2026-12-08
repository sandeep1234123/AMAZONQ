
CREATE TABLE sync_process_master
(
    process_id SMALLSERIAL PRIMARY KEY,

    process_code VARCHAR(50) UNIQUE NOT NULL,

    process_name VARCHAR(100) NOT NULL,

    source_system VARCHAR(50) NOT NULL,

    target_system VARCHAR(50) NOT NULL,

    cron_expression VARCHAR(50) NOT NULL,

    is_active BOOLEAN DEFAULT TRUE,

    is_running BOOLEAN DEFAULT FALSE,

    last_run_time TIMESTAMP,

    next_run_time TIMESTAMP,

    max_retry_count SMALLINT DEFAULT 5,

    execution_order SMALLINT DEFAULT 1,

    description VARCHAR(500),

    created_at TIMESTAMP    DEFAULT now(),

    updated_at TIMESTAMP    
);


INSERT INTO sync_process_master
(
    process_code,
    process_name,
    source_system,
    target_system,
    cron_expression,
    execution_order,
    description
)
VALUES
(
    'NSC_NEW_CONNECTION',
    'New Service Connection',
    'NSC',
    'MDM',
    '*/5 * * * *',
    1,
    'Import new service connections from NSC'
),
(
    'NSC_PD',
    'Permanent Disconnection',
    'NSC',
    'MDM',
    '*/5 * * * *',
    2,
    'Import permanent disconnection cases'
),
(
    'WFM_INSTALL',
    'Meter Installation',
    'WFM',
    'MDM',
    '*/2 * * * *',
    3,
    'Import meter installation data from WFM'
),
(
    'WFM_REMOVE',
    'Meter Removal',
    'WFM',
    'MDM',
    '*/2 * * * *',
    4,
    'Import meter removal data from WFM'
),
(
    'MDM_BILLING_EXPORT',
    'Billing Determinants Export',
    'MDM',
    'BILLING',
    '0 */1 * * *',
    5,
    'Push billing determinants to Billing System'
),
(
    'MDM_HES_COMMAND',
    'Remote Command Export',
    'MDM',
    'HES',
    '*/1 * * * *',
    6,
    'Send remote connect/disconnect commands to HES'
);