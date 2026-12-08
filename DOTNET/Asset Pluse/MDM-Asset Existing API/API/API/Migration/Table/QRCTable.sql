CREATE   TABLE qrc (
    id SERIAL PRIMARY KEY,
	qrc_id VARCHAR(50),     
    qrc_type_id INT NOT NULL REFERENCES qrc_types(id),
    classification_id INT NOT NULL REFERENCES qrc_classifications(id),
    meter_id VARCHAR(20) not null,
    title VARCHAR(255) NOT NULL,
    description TEXT,
    status integer,
    priority integer,
    created_at TIMESTAMP DEFAULT NOW(),
    created_by VARCHAR(50),
    updated_at TIMESTAMP 
);