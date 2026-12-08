CREATE TABLE public.crawler_operation_types
(
    id SMALLSERIAL PRIMARY KEY,

    operation_code VARCHAR(20) UNIQUE NOT NULL,
    operation_name VARCHAR(100) NOT NULL,

    description TEXT,

    is_active BOOLEAN NOT NULL DEFAULT TRUE,

    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);


INSERT INTO public.crawler_operation_types
(
    operation_code,
    operation_name,
    description
)
VALUES
(
    'INSERT',
    'Insert Only',
    'Inserts new records only'
),
(
    'UPDATE',
    'Update Only',
    'Updates existing records only'
),
(
    'DELETE',
    'Delete Only',
    'Deletes records from target'
),
(
    'UPSERT',
    'Insert or Update',
    'Insert if not exists, otherwise update'
),
(
    'FULL_SYNC',
    'Full Synchronization',
    'Complete refresh of target data'
),
(
    'DELTA_SYNC',
    'Delta Synchronization',
    'Sync only changed or incremental data'
);